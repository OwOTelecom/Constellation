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

using System.ComponentModel.DataAnnotations;
using System.Net;
using JetBrains.Annotations;
using Microsoft.Extensions.Options;

namespace Constellation.Core.Shared.Configuration;

/// <summary>
///     Configures the receiver that runs on a Star.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class ReceiverOptions : IValidatableObject
{
    /// <summary>
    ///     The identifier of this Star. It is required when a connection is enabled.
    /// </summary>
    public Guid StarId { get; set; }

    /// <summary>
    ///     The secret shared with the servers for signing. It is required when a connection is enabled.
    /// </summary>
    /// <remarks>The minimum length is <see cref="HubAuth.MinKeyLength" /> characters.</remarks>
    public string Key { get; set; } = "";

    /// <summary>
    ///     The time between connection attempts. Values below one second are raised to one second.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00", "1.00:00:00")]
    public TimeSpan ReconnectDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     The settings for running commands.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public ExecOptions Exec { get; set; } = new();

    /// <summary>
    ///     The Video server connection settings.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public VideoOptions Video { get; set; } = new();

    /// <summary>
    ///     The SCMT connection settings.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public ScmtOptions Scmt { get; set; } = new();

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (this.Video is not { Enabled: true } && this.Scmt is not { Enabled: true }) yield break;

        if (this.StarId == Guid.Empty)
            yield return new ValidationResult("StarId is required.", [nameof(this.StarId)]);
        if (this.Key is not { Length: >= HubAuth.MinKeyLength })
            yield return new ValidationResult($"Key must be at least {HubAuth.MinKeyLength} characters.", [nameof(this.Key)]);
    }
}

/// <summary>
///     Configures the Video server connection and the local stream output.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class VideoOptions
{
    /// <summary>
    ///     Whether the receiver connects to the Video server.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     The URL of the Video server hub.
    /// </summary>
    [Required]
    [Url]
    public string HubUrl { get; set; } = "http://localhost:5280" + VideoHubMethods.Path;

    /// <summary>
    ///     The UDP output settings.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public UdpOutputOptions Output { get; set; } = new();

    /// <summary>
    ///     The settings for smoothing the received stream.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public PlayoutOptions Playout { get; set; } = new();
}

/// <summary>
///     Configures the SCMT connection, file transfers and status reports.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class ScmtOptions
{
    /// <summary>
    ///     The process names reported when <see cref="Processes" /> is empty.
    /// </summary>
    public static readonly string[] DefaultProcesses =
    [
        "viz", "I2jPipeline", "TWC.RenderController", "TWC.DataPump", "TWC.Executioner", "TWC.RemoteManagement",
        "TWC.MsgProcessor", "TWC.MsgIngester", "Constellation.Star.Receiver",
    ];

    /// <summary>
    ///     Whether the receiver connects to SCMT.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    ///     The URL of the SCMT hub.
    /// </summary>
    [Required]
    [Url]
    public string HubUrl { get; set; } = "http://localhost:5290" + StarHubMethods.Path;

    /// <summary>
    ///     The directory that stores files sent by SCMT.
    /// </summary>
    [Required]
    public string UploadDirectory { get; set; } = @"C:\Program Files (x86)\TWC\i2";

    /// <summary>
    ///     The time between status reports.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public TimeSpan StatusInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     The process names to report, or empty to use <see cref="DefaultProcesses" />.
    /// </summary>
    public string[] Processes { get; set; } = [];
}

/// <summary>
///     Configures how received chunks are buffered and released on the stream clock.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class PlayoutOptions
{
    /// <summary>
    ///     Whether playout is smoothed. Chunks are emitted on arrival otherwise.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     The buffering delay used to absorb network jitter.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00.010", "00:00:10")]
    public TimeSpan Delay { get; set; } = TimeSpan.FromMilliseconds(1500);

    /// <summary>
    ///     The largest gradual clock correction in parts per million.
    /// </summary>
    [Range(0, 10_000)]
    public double MaxSlewPpm { get; set; } = 100;

    /// <summary>
    ///     The number of chunks queued before receiving waits for playout.
    /// </summary>
    [Range(16, 1_000_000)]
    public int BufferChunks { get; set; } = 16384;
}

/// <summary>
///     Configures how signed commands are run on a Star.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class ExecOptions
{
    /// <summary>
    ///     Whether commands are accepted. Requests are rejected otherwise.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     The path of the program that runs commands.
    /// </summary>
    [Required]
    public string ExecutablePath { get; set; } = @"C:\Program Files (x86)\TWC\i2\exec.exe";

    /// <summary>
    ///     The arguments placed before the command.
    /// </summary>
    public string[] Arguments { get; set; } = [];

    /// <summary>
    ///     The time a command may run before it is killed.
    /// </summary>
    /// <remarks>This is also the extra time allowed for a cue point to be reached in playout.</remarks>
    [Range(typeof(TimeSpan), "00:00:00.001", "1.00:00:00")]
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     The time before the cue point to run a command. Negative values run it later.
    /// </summary>
    [Range(typeof(TimeSpan), "-00:00:10", "00:00:10")]
    public TimeSpan CueLead { get; set; }

    /// <summary>
    ///     The date format for the <c>{StartTime}</c> token. The frame number is appended to it.
    /// </summary>
    [Required]
    public string StartTimeFormat { get; set; } = "MM/dd/yyyy HH:mm:ss";

    /// <summary>
    ///     The frame rate used to calculate the <c>{StartTime}</c> frame number.
    /// </summary>
    [Range(1, 120)]
    public double StartTimeFrameRate { get; set; } = 30;

    /// <summary>
    ///     The date format for the <c>{Now}</c> token.
    /// </summary>
    [Required]
    public string NowFormat { get; set; } = "MM/dd/yyyy HH:mm:ss.fff";
}

/// <summary>
///     Configures the UDP destination of the transport stream.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class UdpOutputOptions : IValidatableObject
{
    /// <summary>
    ///     The unicast or multicast destination IP address.
    /// </summary>
    [Required]
    public string Address { get; set; } = "224.1.1.101";

    /// <summary>
    ///     The destination port.
    /// </summary>
    [Range(1, 65535)]
    public int Port { get; set; } = 1234;

    /// <summary>
    ///     The local IP address to send from, or <see langword="null" /> to let the system choose.
    /// </summary>
    public string? LocalAddress { get; set; }

    /// <summary>
    ///     The datagram payload size in bytes, which must be a multiple of 188.
    /// </summary>
    [Range(188, 65424)]
    public int PacketSize { get; set; } = 1316;

    /// <summary>
    ///     The time to live of sent datagrams. Unicast output uses at least 1.
    /// </summary>
    [Range(0, 255)]
    public int TimeToLive { get; set; } = 1;

    /// <summary>
    ///     Whether multicast output is also delivered to this machine.
    /// </summary>
    public bool MulticastLoopback { get; set; } = true;

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!IPAddress.TryParse(this.Address, out IPAddress? address))
            yield return new ValidationResult($"Address '{this.Address}' is not a valid IP address.",
                [nameof(this.Address)]);

        IPAddress? local = null;
        if (!string.IsNullOrWhiteSpace(this.LocalAddress) && !IPAddress.TryParse(this.LocalAddress, out local))
            yield return new ValidationResult($"LocalAddress '{this.LocalAddress}' is not a valid IP address.",
                [nameof(this.LocalAddress)]);

        if (local is not null && address is not null && local.AddressFamily != address.AddressFamily)
            yield return new ValidationResult("LocalAddress must be the same address family as Address.",
                [nameof(this.LocalAddress)]);

        if (this.PacketSize % TransportStream.PacketSize != 0)
            yield return new ValidationResult($"PacketSize must be a multiple of {TransportStream.PacketSize} bytes.",
                [nameof(this.PacketSize)]);
    }
}

/// <summary>
///     Validates <see cref="ReceiverOptions" /> with source-generated code.
/// </summary>
[OptionsValidator]
public sealed partial class ReceiverOptionsValidator : IValidateOptions<ReceiverOptions>;
