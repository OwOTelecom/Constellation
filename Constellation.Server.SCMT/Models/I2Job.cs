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

namespace Constellation.Server.SCMT.Models;

/// <summary>
///     A job that an IntelliStar 2 can run.
/// </summary>
/// <param name="Name">The unique job name.</param>
/// <param name="Category">The category used to group jobs.</param>
/// <param name="Summary">A short description of the job.</param>
/// <param name="WorkRequests">The work requests that can run the job, default first.</param>
/// <param name="Params">The parameters the job accepts.</param>
public sealed record I2Job
(
    string Name,
    string Category,
    string Summary,
    IReadOnlyList<I2WorkRequest> WorkRequests,
    IReadOnlyList<I2JobParam> Params
);

/// <summary>
///     A work request that runs a job.
/// </summary>
/// <param name="Name">The command name.</param>
/// <param name="Queue">The name of the queue that handles the request.</param>
public sealed record I2WorkRequest(string Name, string Queue);

/// <summary>
///     A parameter of an I2 job.
/// </summary>
/// <param name="Name">The parameter name.</param>
/// <param name="Type">The type name used for validation, such as <c>Int32</c>.</param>
/// <param name="Description">A description of the parameter.</param>
/// <param name="Default">The default value, or <see langword="null" /> when there is none.</param>
/// <param name="Options">The selectable values, or <see langword="null" /> when there are none.</param>
public sealed record I2JobParam
    (string Name, string Type, string Description, string? Default = null, IReadOnlyList<I2JobOption>? Options = null);

/// <summary>
///     A selectable value of a job parameter.
/// </summary>
/// <param name="Text">The display text.</param>
/// <param name="Value">The value sent with the command.</param>
public sealed record I2JobOption(string Text, string Value);
