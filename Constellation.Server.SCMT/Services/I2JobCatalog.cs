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

using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Constellation.Server.SCMT.Models;

namespace Constellation.Server.SCMT.Services;

/// <summary>
///     The embedded catalog of I2 jobs.
/// </summary>
public static class I2JobCatalog
{
    /// <summary>
    ///     The name of the parameter that holds the job's file.
    /// </summary>
    public const string FileParam = "File";

    private static readonly SearchValues<char> QuotedChars = SearchValues.Create(",={}/ \t");

    /// <summary>
    ///     All jobs, with the General category first, then by category and name.
    /// </summary>
    public static IReadOnlyList<I2Job> Jobs { get; } = Load();

    /// <summary>
    ///     Builds the command text of a work request.
    /// </summary>
    /// <param name="workRequest">The work request to run.</param>
    /// <param name="values">The parameter values by name. Blank values are omitted.</param>
    /// <returns>The command text.</returns>
    /// <remarks>
    ///     The file parameter is always written, with <c>{0}</c> as the placeholder when it has no value.
    /// </remarks>
    public static string BuildCommand(I2WorkRequest workRequest, IReadOnlyDictionary<string, string?> values)
    {
        StringBuilder command = new StringBuilder(workRequest.Name).Append("(File=")
            .Append(values.GetValueOrDefault(FileParam) is { Length: > 0 } file
                ? Quote(file)
                : "{0}");
        foreach ((string name, string? value) in values)
            if (name != FileParam && !string.IsNullOrEmpty(value))
                command.Append(',').Append(name).Append('=').Append(Quote(value));
        return command.Append(')').ToString();
    }

    /// <summary>
    ///     Builds the command text of a job's default work request.
    /// </summary>
    /// <param name="jobName">The job name.</param>
    /// <param name="values">The parameter values by name. Blank values are omitted.</param>
    /// <returns>The command text.</returns>
    /// <exception cref="KeyNotFoundException">No job has that name.</exception>
    public static string Command(string jobName, IReadOnlyDictionary<string, string?> values) =>
        BuildCommand(Job(jobName).WorkRequests[0], values);

    /// <summary>
    ///     Gets a job by name.
    /// </summary>
    /// <param name="name">The case-sensitive job name.</param>
    /// <returns>The job.</returns>
    /// <exception cref="KeyNotFoundException">No job has that name.</exception>
    public static I2Job Job(string name) =>
        Jobs.FirstOrDefault(j => j.Name == name) ?? throw new KeyNotFoundException($"No I2 job named {name}.");

    /// <summary>
    ///     Validates a job parameter value against its type.
    /// </summary>
    /// <param name="param">The parameter.</param>
    /// <param name="value">The value to validate. Blank values are valid.</param>
    /// <returns>The error message, or <see langword="null" /> when the value is valid.</returns>
    public static string? Validate(I2JobParam param, string? value) => string.IsNullOrEmpty(value)
        ? null
        : value.IndexOfAny(['"', '(', ')', '\r', '\n']) >= 0
            ? "Can't contain quotes, parentheses or line breaks."
            : param.Type switch
            {
                "Int32" when !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _) =>
                    "Must be a whole number.",
                "UInt64" when !ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _) =>
                    "Must be a positive whole number.",
                "Double" when !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _) =>
                    "Must be a number.",
                "Boolean" when value is not ("true" or "false") => "Must be true or false.",
                _ => null,
            };

    private static IReadOnlyList<I2Job> Load()
    {
        using Stream stream =
            typeof(I2JobCatalog).Assembly.GetManifestResourceStream("Constellation.Server.SCMT.Data.I2Jobs.json") ??
            throw new InvalidOperationException("The embedded I2 job catalog is missing.");
        return
        [
            .. JsonSerializer.Deserialize<List<I2Job>>(stream, JsonSerializerOptions.Web)!
                .OrderBy(j => j.Category == "General"
                    ? ""
                    : j.Category, StringComparer.OrdinalIgnoreCase)
                .ThenBy(j => j.Name, StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static string Quote(string value) => value.AsSpan().ContainsAny(QuotedChars)
        ? $"\"{value}\""
        : value;
}
