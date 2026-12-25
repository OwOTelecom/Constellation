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

using System.Collections.Concurrent;

namespace Constellation.Core.Shared;

/// <summary>
///     Posts commands to Discord webhooks through one background queue per URL.
/// </summary>
public static class DiscordWebhook
{
    private static readonly HttpClient Http = new(new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
    })
    {
        Timeout = TimeSpan.FromSeconds(30),
    };

    private static readonly ConcurrentDictionary<string, DiscordWebhookQueue> Queues = new();

    /// <summary>
    ///     Waits for the queued commands of every webhook to be processed.
    /// </summary>
    /// <returns>A task that completes when every queue is empty.</returns>
    public static Task FlushAsync() => Task.WhenAll(Queues.Values.Select(queue => queue.FlushAsync()));

    /// <summary>
    ///     Queues a command for posting. Nothing is queued when the URL is missing.
    /// </summary>
    /// <param name="url">The webhook URL, or <see langword="null" /> to skip posting.</param>
    /// <param name="label">The heading that commands are grouped under.</param>
    /// <param name="command">The command text.</param>
    public static void Post(string? url, string label, string command)
    {
        if (url is { Length: > 0 }) Queues.GetOrAdd(url, u => new DiscordWebhookQueue(Http, u)).Add(label, command);
    }
}
