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
using System.ComponentModel.DataAnnotations.Schema;

namespace Constellation.Core.Database.Entities;

/// <summary>
///     IntelliStar hardware generations.
/// </summary>
public enum StarModel
{
    /// <summary>
    ///     IntelliStar 1. Remote management is not available.
    /// </summary>
    I1,
    /// <summary>
    ///     IntelliStar 2.
    /// </summary>
    I2,
}

/// <summary>
///     An IntelliStar managed by Constellation.
/// </summary>
public sealed record Star
{
    /// <summary>
    ///     Unique identifier of the Star.
    /// </summary>
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>
    ///     Display name of the Star.
    /// </summary>
    [Required]
    [StringLength(64)]
    public string Name { get; set; } = "";

    /// <summary>
    ///     Hardware generation of the Star.
    /// </summary>
    public StarModel Model { get; init; } = StarModel.I2;

    /// <summary>
    ///     Headend name from the assigned config. Empty when the config has none.
    /// </summary>
    [StringLength(128)]
    public string HeadendName { get; set; } = "";

    /// <summary>
    ///     Secret key that authenticates messages between the servers and the Star's receiver.
    /// </summary>
    [Required]
    [StringLength(128)]
    public string Key { get; set; } = "";

    /// <summary>
    ///     Assigned headend and crawl configs.
    /// </summary>
    public StarSettings Settings { get; set; } = new();

    /// <summary>
    ///     Pipeline decoder settings.
    /// </summary>
    public DecoderSettings Decoder { get; set; } = new();

    /// <summary>
    ///     Pipeline encoder settings.
    /// </summary>
    public EncoderSettings Encoder { get; set; } = new();

    /// <summary>
    ///     When the Star last connected or reported status, or <see langword="null" /> if never.
    /// </summary>
    public DateTimeOffset? LastUpdate { get; set; }

    /// <summary>
    ///     Whether the Star runs the Remove from Service (R) config.
    /// </summary>
    public bool RemovedFromService { get; set; }

    /// <summary>
    ///     Whether a config is queued for delivery when the Star connects.
    /// </summary>
    public bool ConfigPending { get; set; }

    /// <summary>
    ///     Whether weather data is delivered to the Star.
    /// </summary>
    public bool DataDelivery { get; set; }

    /// <summary>
    ///     Identifier of the assigned feed, or <see langword="null" /> when none is assigned.
    /// </summary>
    public Guid? FeedId { get; set; }

    /// <summary>
    ///     Whether the Star's receiver is connected to SCMT. Not stored.
    /// </summary>
    [NotMapped]
    public bool Connected { get; set; }

    /// <summary>
    ///     Processes last reported by the connected Star. Not stored.
    /// </summary>
    [NotMapped]
    public IReadOnlyList<StarProcess> Processes { get; set; } = [];

    /// <summary>
    ///     Markdown label that identifies the Star in Discord webhook messages.
    /// </summary>
    public string WebhookLabel =>
        $"`{this.Settings.ConfigId}` `{(this.HeadendName.Length > 0 ? this.HeadendName : this.Name).Replace("`", "'")}`";
}

/// <summary>
///     A process reported by a <see cref="Star" />.
/// </summary>
/// <param name="Name">The name of the process.</param>
/// <param name="Uptime">
///     How long the process has been running, or <see langword="null" /> when it is not running.
/// </param>
public sealed record StarProcess(string Name, TimeSpan? Uptime);
