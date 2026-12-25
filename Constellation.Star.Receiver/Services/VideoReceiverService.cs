// Constellation - IntelliStar data aggregation and affiliate management system
// Copyright (C) 2026 sudokoko/nekosrc. Licensed under AGPL-3.0.
// 
// Brought to you by the OwO Telecom Crew™. OGs of the TWC in the IND/BLI.
// 
// First came Azmo. Then there was Brick, and lo, it was Biatch. And now... Aria. The
// old texts spoke of a fourth, one whose name would fall soft as a hymn, and I spent
// years bracing for her. Nobody warned me she would be the one worth staying for.
// 
// inquiries@theweather.company

using Constellation.Core.Shared;
using Constellation.Core.Shared.Configuration;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;

namespace Constellation.Star.Receiver.Services;

/// <summary>
///     Receives the stream from the Video server, emits it over UDP and runs cued commands.
/// </summary>
/// <param name="options">The receiver options.</param>
/// <param name="execRunner">Runs the received commands.</param>
public sealed class VideoReceiverService
(
    IOptionsMonitor<ReceiverOptions> options,
    ExecRunner execRunner
) : HubReceiverService(options)
{
    /// <inheritdoc />
    protected override string Peer => "the Video server";

    /// <inheritdoc />
    protected override void Configure(IHubConnectionBuilder builder) => builder.AddMessagePackProtocol();

    /// <inheritdoc />
    protected override string? HubUrl(ReceiverOptions receiver) => receiver.Video.Enabled
        ? receiver.Video.HubUrl
        : null;

    /// <inheritdoc />
    protected override async Task RunAsync(HubConnection connection, ReceiverOptions receiver, CancellationToken token)
    {
        VideoOptions current = receiver.Video;
        using TransportStreamEmitter emitter = new(current.Output);
        CueClock clock = new();

        connection.On<ExecRequest, ExecResult>(VideoHubMethods.Exec,
            request => execRunner.RunAsync(request, receiver.Key, clock, token));

        await connection.StartAsync(token);
        this.Log.Information("Connected to the Video server at {HubUrl}, emitting to udp://{Address}:{Port}",
            current.HubUrl, current.Output.Address, current.Output.Port);

        using TransportStreamPlayout? playout = current.Playout.Enabled
            ? new TransportStreamPlayout(current.Playout, emitter, clock)
            : null;

        await foreach (byte[] chunk in connection.StreamAsync<byte[]>(VideoHubMethods.Subscribe, token))
            if (playout is not null)
            {
                await playout.EnqueueAsync(chunk, token);
            }
            else
            {
                emitter.Write(chunk);
                clock.Observe(chunk);
            }

        this.Log.Warning("The Video server ended the stream");
    }
}
