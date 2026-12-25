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

using System.Text.Json;
using System.Text.RegularExpressions;
using JetBrains.Annotations;

namespace Constellation.Core.Database.Entities;

/// <summary>
///     Runtime state of a <see cref="Feed" />, kept across restarts of the Video server.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed partial class FeedState
{
    /// <summary>
    ///     Reserved variable name that resolves to the current presentation ID.
    /// </summary>
    public const string PresentationId = "PresentationId";

    /// <summary>
    ///     Name of the overlay set by a workflow, or <see langword="null" /> for the feed default.
    /// </summary>
    public string? Overlay { get; set; }

    /// <summary>
    ///     Variable values set by workflows. They override the defaults.
    /// </summary>
    public Dictionary<string, string> Values { get; set; } = [];

    /// <summary>
    ///     Variable values that take effect when the next cue window opens.
    /// </summary>
    public Dictionary<string, string> NextCue { get; set; } = [];

    /// <summary>
    ///     Variable values for the current cue window. They override <see cref="Values" />.
    /// </summary>
    public Dictionary<string, string> Cue { get; set; } = [];

    /// <summary>
    ///     Replaces <c>{Name}</c> tokens in a command with variable values. Unknown tokens are kept.
    /// </summary>
    /// <param name="command">The command to resolve.</param>
    /// <param name="defaults">The default variable values by name.</param>
    /// <param name="presentationId">The value for <see cref="PresentationId" /> tokens.</param>
    /// <returns>The resolved command.</returns>
    public string Resolve(string command, IReadOnlyDictionary<string, string> defaults, string presentationId) => Token()
        .Replace(
            command,
            match => match.Groups[1].Value switch
            {
                { } name when name.Equals(PresentationId, StringComparison.OrdinalIgnoreCase) => presentationId,
                { } name => this.Value(name, defaults) ?? match.Value,
            });

    /// <summary>
    ///     Serializes the state to JSON.
    /// </summary>
    /// <returns>The JSON representation of the state.</returns>
    public string ToJson() => JsonSerializer.Serialize(this);

    /// <summary>
    ///     Gets the effective value of a variable.
    /// </summary>
    /// <param name="name">The name of the variable.</param>
    /// <param name="defaults">The default variable values by name.</param>
    /// <returns>The cue value, set value or default, in that order. <see langword="null" /> when none exists.</returns>
    public string? Value(string name, IReadOnlyDictionary<string, string> defaults) =>
        this.Cue.GetValueOrDefault(name) ?? this.Values.GetValueOrDefault(name) ?? defaults.GetValueOrDefault(name);

    /// <summary>
    ///     Deserializes state from JSON.
    /// </summary>
    /// <param name="json">The JSON to read.</param>
    /// <returns>The state, or an empty state when the JSON is invalid.</returns>
    public static FeedState FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<FeedState>(json) ?? new FeedState();
        }
        catch (JsonException)
        {
            return new FeedState();
        }
    }

    /// <summary>
    ///     Determines whether a name is valid for a variable.
    /// </summary>
    /// <param name="name">The name to check.</param>
    /// <returns>
    ///     <see langword="true" /> when the name starts with a letter, uses only letters, digits and underscores, and is
    ///     not too long.
    /// </returns>
    public static bool IsVariableName(string name) => name.Length <= FeedVariable.MaxNameLength && Name().IsMatch(name);

    /// <summary>
    ///     Checks a variable value for problems.
    /// </summary>
    /// <param name="value">The value to check.</param>
    /// <returns>The error message, or <see langword="null" /> when the value is valid.</returns>
    public static string? ValueError(string value) => value.AsSpan().IndexOfAny('(', ')') >= 0
        ? "Values can't contain parentheses, exec ends a command at the first \")\"."
        : value.Length > FeedVariable.MaxValueLength
            ? $"Values can be at most {FeedVariable.MaxValueLength} characters."
            : null;

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]*\z")]
    private static partial Regex Name();

    [GeneratedRegex(@"\{([A-Za-z][A-Za-z0-9_]*)\}")]
    private static partial Regex Token();
}
