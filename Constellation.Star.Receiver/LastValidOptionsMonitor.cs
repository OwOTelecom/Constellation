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
using Microsoft.Extensions.Options;

namespace Constellation.Star.Receiver;

/// <summary>
///     Monitors options and keeps the last valid value when a reload fails validation or binding.
/// </summary>
/// <typeparam name="T">The options type.</typeparam>
/// <param name="factory">Creates and validates option values.</param>
/// <param name="sources">The sources of change notifications.</param>
/// <param name="cache">The cache of created option values.</param>
/// <remarks>An invalid value still throws when no valid value was read before it.</remarks>
public sealed class LastValidOptionsMonitor<T>
(
    IOptionsFactory<T> factory,
    IEnumerable<IOptionsChangeTokenSource<T>> sources,
    IOptionsMonitorCache<T> cache
) : IOptionsMonitor<T>, IDisposable where T : class
{
    private static readonly ILogger Log = Serilog.Log.ForContext<LastValidOptionsMonitor<T>>();

    private readonly OptionsMonitor<T> inner = new(factory, sources, cache);
    private readonly ConcurrentDictionary<string, T> valid = [];

    private int invalid;

    /// <inheritdoc />
    public T CurrentValue => this.Get(Options.DefaultName);

    /// <inheritdoc />
    public void Dispose() => this.inner.Dispose();

    /// <inheritdoc />
    public T Get(string? name)
    {
        name ??= Options.DefaultName;

        try
        {
            T value = this.inner.Get(name);
            Volatile.Write(ref this.invalid, 0);
            return this.valid[name] = value;
        }
        catch (Exception exception) when (exception is OptionsValidationException or InvalidOperationException &&
                                          this.valid.TryGetValue(name, out T? last))
        {
            if (Interlocked.Exchange(ref this.invalid, 1) == 0)
                Log.Error(exception, "Ignoring invalid configuration, keeping the last valid settings:");
            return last;
        }
    }

    /// <inheritdoc />
    public IDisposable OnChange(Action<T, string?> listener) => this.inner.OnChange(listener);
}
