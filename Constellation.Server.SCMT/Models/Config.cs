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
///     An editable headend config.
/// </summary>
public sealed class Config
{
    /// <summary>
    ///     The six-digit headend ID.
    /// </summary>
    public string Id { get; init; } = "";

    /// <summary>
    ///     The profile used while the Star is in service.
    /// </summary>
    public ConfigProfile Main { get; init; } = new();

    /// <summary>
    ///     The Remove from Service profile, or <see langword="null" /> when there is none.
    /// </summary>
    public ConfigProfile? R { get; set; }

    /// <summary>
    ///     The AffiliateAds XML, or <see langword="null" /> when there is none.
    /// </summary>
    public string? AffiliateAds { get; set; }

    /// <summary>
    ///     The BackChannelConfig XML, or <see langword="null" /> when there is none.
    /// </summary>
    public string? BackChannel { get; set; }

    /// <summary>
    ///     The product config XML, keyed by product path.
    /// </summary>
    public SortedDictionary<string, string> Products { get; init; } = new(StringComparer.Ordinal);

    /// <summary>
    ///     When the config was last stored.
    /// </summary>
    public DateTimeOffset Updated { get; init; }

    /// <summary>
    ///     The <c>HeadendName</c> of the main profile, or an empty string.
    /// </summary>
    public string Name => this.Main.Get("HeadendName") ?? "";
}

/// <summary>
///     The MachineProductCfg items and StarFlags of a headend.
/// </summary>
public sealed class ConfigProfile
{
    /// <summary>
    ///     The MachineProductCfg items, or <see langword="null" /> when there is no file.
    /// </summary>
    public List<ConfigItem>? Items { get; set; }

    /// <summary>
    ///     Whether the MachineProductCfg file uses CRLF line endings.
    /// </summary>
    public bool ItemsCrLf { get; init; }

    /// <summary>
    ///     The StarFlags, or <see langword="null" /> when there is no file.
    /// </summary>
    public List<string>? StarFlags { get; set; }

    /// <summary>
    ///     Whether the StarFlags file uses CRLF line endings.
    /// </summary>
    public bool StarFlagsCrLf { get; init; }

    /// <summary>
    ///     Gets the value of the first item with a key.
    /// </summary>
    /// <param name="key">The case-sensitive key.</param>
    /// <returns>The value, or <see langword="null" /> when the key is missing.</returns>
    public string? Get(string key) => this.Items?.Find(i => i.Key == key)?.Value;

    /// <summary>
    ///     Sets the value of a key, adding the item when it is missing.
    /// </summary>
    /// <param name="key">The case-sensitive key.</param>
    /// <param name="value">The new value.</param>
    public void Set(string key, string value)
    {
        this.Items ??= [];
        if (this.Items.Find(i => i.Key == key) is { } item) item.Value = value;
        else
            this.Items.Add(new ConfigItem
            {
                Key   = key,
                Value = value,
            });
    }
}

/// <summary>
///     A MachineProductCfg key and value.
/// </summary>
public sealed class ConfigItem
{
    /// <summary>
    ///     The item key.
    /// </summary>
    public string Key { get; init; } = "";

    /// <summary>
    ///     The item value.
    /// </summary>
    public string Value { get; set; } = "";
}

/// <summary>
///     An overview of a headend config.
/// </summary>
/// <param name="Id">The six-digit headend ID.</param>
/// <param name="Name">The headend name, or an empty string.</param>
/// <param name="City">The city name, or an empty string.</param>
/// <param name="State">The state code, or an empty string.</param>
/// <param name="Platform">The platform from the StarFlags, or <see langword="null" /> when none is flagged.</param>
/// <param name="HasR">Whether a Remove from Service MachineProductCfg exists.</param>
/// <param name="HasAffiliateAds">Whether an AffiliateAds file exists.</param>
/// <param name="ProductCount">The number of product configs.</param>
public sealed record ConfigSummary
(
    string Id,
    string Name,
    string City,
    string State,
    string? Platform,
    bool HasR,
    bool HasAffiliateAds,
    int ProductCount
)
{
    /// <inheritdoc />
    public override string ToString() => this.Name.Length == 0
        ? this.Id
        : $"{this.Id} {this.Name}";
}

/// <summary>
///     A page of config search results.
/// </summary>
/// <param name="Items">The configs on this page.</param>
/// <param name="Total">The number of matches across all pages.</param>
public sealed record ConfigPage(IReadOnlyList<ConfigSummary> Items, int Total);

/// <summary>
///     The result of importing a config archive.
/// </summary>
/// <param name="Headends">The number of headends with imported files.</param>
/// <param name="Files">The number of files imported.</param>
/// <param name="Skipped">The entries skipped as unrecognised or too large.</param>
public sealed record ConfigImportResult(int Headends, int Files, IReadOnlyList<string> Skipped);
