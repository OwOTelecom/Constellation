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

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Serilog;

namespace Constellation.Core.Shared;

/// <summary>
///     Batches commands into messages and posts them to one webhook with retries.
/// </summary>
/// <param name="http">The client used to post messages.</param>
/// <param name="url">The webhook URL.</param>
internal sealed class DiscordWebhookQueue(HttpClient http, string url)
{
    private const int MaxMessageLength = 2000;

    private static readonly ILogger Log = Serilog.Log.ForContext<DiscordWebhookQueue>();

    private static readonly TimeSpan MaxRetryDelay = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MessageInterval = TimeSpan.FromSeconds(2);

    private readonly Queue<(string Label, string Command)> commands = new();
    private readonly Lock gate = new();

    private int dropped;
    private Task worker = Task.CompletedTask;
    private bool working;

    /// <summary>
    ///     Queues a command and starts the worker when it is idle.
    /// </summary>
    /// <param name="label">The heading that commands are grouped under.</param>
    /// <param name="command">The command text, truncated when it does not fit in one message.</param>
    /// <remarks>
    ///     The oldest command is dropped when the queue is full. A later message reports the number dropped.
    /// </remarks>
    public void Add(string label, string command)
    {
        lock (this.gate)
        {
            if (this.commands.Count >= 5000)
            {
                this.commands.Dequeue();
                this.dropped++;
            }

            this.commands.Enqueue((label, Fit(label, command.Replace("```", "`\u200b`\u200b`"))));
            if (this.working) return;

            this.working = true;
            this.worker  = Task.Run(this.RunAsync);
        }
    }

    /// <summary>
    ///     Gets the current worker task.
    /// </summary>
    /// <returns>A task that completes when the queue is empty.</returns>
    public Task FlushAsync()
    {
        lock (this.gate)
        {
            return this.worker;
        }
    }

    private async Task<(bool Finished, TimeSpan Delay)> PostAsync(string message, TimeSpan retryDelay)
    {
        try
        {
            using HttpResponseMessage response = await http.PostAsJsonAsync(url, new
            {
                content = message,
            });
            return HandleResponse(response, retryDelay);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            Log.Warning(exception, "Could not post to the Discord webhook, retrying in {Delay}", retryDelay);
            return (false, retryDelay);
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Could not post to the Discord webhook, skipping the message");
            return (true, MessageInterval);
        }
    }

    private async Task RunAsync()
    {
        while (this.TakeMessage() is { } message)
        {
            TimeSpan retryDelay = MessageInterval;
            bool finished = false;
            while (!finished)
            {
                (finished, TimeSpan delay) = await this.PostAsync(message, retryDelay);
                await Task.Delay(delay);
                retryDelay = retryDelay * 2 < MaxRetryDelay
                    ? retryDelay * 2
                    : MaxRetryDelay;
            }
        }
    }

    private string? TakeMessage()
    {
        lock (this.gate)
        {
            if (this.commands.Count == 0)
            {
                this.working = false;
                return null;
            }

            if (this.dropped > 0)
            {
                string notice = $"Commands not posted because the queue was full: {this.dropped}";
                this.dropped = 0;
                return notice;
            }

            int length = 0;
            List<(string Label, List<string> Commands)> blocks = [];
            while (this.commands.TryPeek(out (string Label, string Command) next))
            {
                List<string>? block = blocks.Find(b => b.Label == next.Label).Commands;
                length += block is null
                    ? Format(next.Label, next.Command).Length + 1
                    : next.Command.Length + 1;
                if (blocks.Count > 0 && length > MaxMessageLength) break;

                this.commands.Dequeue();
                if (block is null) blocks.Add((next.Label, [next.Command]));
                else block.Add(next.Command);
            }

            return string.Join('\n', blocks.Select(block => Format(block.Label, string.Join('\n', block.Commands))));
        }
    }

    private static string Fit(string label, string command) =>
        command[..Math.Min(command.Length, Math.Max(0, MaxMessageLength - Format(label, "").Length))];

    private static string Format(string label, string commands) => $"{label}\n```\n{commands}\n```";

    private static TimeSpan? GetHeader(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out IEnumerable<string>? values) &&
        double.TryParse(values.First(), NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds) &&
        seconds is >= 0 and <= 86400
            ? TimeSpan.FromSeconds(seconds)
            : null;

    private static TimeSpan GetInterval(HttpResponseMessage response) =>
        response.Headers.TryGetValues("X-RateLimit-Remaining", out IEnumerable<string>? remaining) &&
        remaining.First() == "0" &&
        GetHeader(response, "X-RateLimit-Reset-After") is { } reset &&
        reset > MessageInterval
            ? reset
            : MessageInterval;

    private static TimeSpan? GetRetryDelay(HttpResponseMessage response) =>
        GetHeader(response, "Retry-After") ?? GetHeader(response, "X-RateLimit-Reset-After");

    private static (bool Finished, TimeSpan Delay) HandleResponse(HttpResponseMessage response, TimeSpan retryDelay)
    {
        switch (response.StatusCode)
        {
            case HttpStatusCode.TooManyRequests:
                TimeSpan delay = GetRetryDelay(response) ?? retryDelay;
                Log.Information("The Discord webhook is rate limited, retrying in {Delay}", delay);
                return (false, delay);
            case >= HttpStatusCode.InternalServerError:
                Log.Warning("The Discord webhook returned {StatusCode}, retrying in {Delay}", (int)response.StatusCode,
                    retryDelay);
                return (false, retryDelay);
            case >= HttpStatusCode.BadRequest:
                Log.Warning("The Discord webhook rejected a message with {StatusCode}, skipping it", (int)response.StatusCode);
                return (true, MessageInterval);
            default:
                return (true, GetInterval(response));
        }
    }
}
