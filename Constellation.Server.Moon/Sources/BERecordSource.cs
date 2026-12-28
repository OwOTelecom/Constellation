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
using Constellation.Core.Weather.Records;
using Constellation.Core.Weather.WeatherCompany;
using Constellation.Server.Moon.Alerts;

// ReSharper disable InconsistentNaming

namespace Constellation.Server.Moon.Sources;

/// <summary>
///     Collects the active and cancelled local alerts.
/// </summary>
/// <param name="feed">The feed that provides the alerts.</param>
/// <remarks>A Star creates its headlines and bulletin crawls from these records.</remarks>
public sealed class BERecordSource(AlertFeed feed) : IRecordSource
{
    private static readonly ILogger Log = Serilog.Log.ForContext<BERecordSource>();

    /// <inheritdoc />
    public TimeSpan Interval => AlertFeed.Interval;

    /// <inheritdoc />
    /// <remarks>A Star restarts its bulletin crawl whenever it stores these records.</remarks>
    public bool OnlyWhenChanged => true;

    /// <inheritdoc />
    public bool Priority => true;

    /// <inheritdoc />
    public Type RecordType => typeof(BERecord);

    /// <inheritdoc />
    public async Task<IReadOnlyList<I2Record>> CollectAsync(StarLocations interests, CancellationToken cancellationToken)
    {
        if (await feed.GetEventsAsync(interests.Local, interests.Areas, cancellationToken) is not { } events) return [];

        List<BERecord> records = [];
        foreach (AlertEvent alertEvent in events)
        {
            if (await feed.GetTextAsync(alertEvent.Alert, cancellationToken) is { } text)
                records.Add(CreateRecord(alertEvent, text));
            else
                Log.Warning("Skipping alert {DetailKey} because it has no text", alertEvent.Alert.DetailKey);
        }

        return records;
    }

    private static BERecordEvent CreateEvent(AlertEvent alertEvent)
    {
        (AlertHeadline alert, AlertEventKey key) = (alertEvent.Alert, alertEvent.Key);
        return new BERecordEvent
        {
            ActionCd = new BERecordAction
            {
                ActionPriority = alert.MessageTypeCode?.ToString(CultureInfo.InvariantCulture),
                Value          = GetActionCode(alertEvent),
            },
            OfficeId = new BERecordOffice
            {
                OfficeNm = alert.OfficeName,
                Value    = key.Office,
            },
            Phenom   = key.Phenomena,
            Sgnfcnc  = key.Significance,
            Etn      = key.TrackingNumber,
            Desc     = AlertFormat.SingleLine(alert.EventDescription) ?? "",
            EndTmUtc = AlertFormat.MinuteTime(AlertFormat.FromUnix(alert.EndTimeUtc) ?? alertEvent.Expiration),
            Svrty    = alert.SeverityCode?.ToString(CultureInfo.InvariantCulture),
            ExpTmUtc = AlertFormat.MinuteTime(alertEvent.Expiration),
        };
    }

    private static BERecordLocation CreateLocation(AlertHeadline alert) => new()
    {
        LocCd = new BERecordArea
        {
            Loc    = alert.AreaName ?? "",
            LocTyp = alert.AreaTypeCode,
            Value  = alert.AreaId,
        },
        StCd = new BERecordState
        {
            St    = alert.AdminDistrict,
            Value = alert.AdminDistrictCode,
        },
    };

    private static BERecord CreateRecord(AlertEvent alertEvent, string text)
    {
        (AlertHeadline alert, AlertEventKey key) = (alertEvent.Alert, alertEvent.Key);
        string recordKey =
            $"{alertEvent.Areas[0].AreaId}_{key.Phenomena}_{key.Significance}_{key.TrackingNumber}_{key.Office}";
        DateTimeOffset processed = AlertFormat.FromUnix(alert.ProcessTimeUtc) ?? alertEvent.Expiration;
        return new BERecord
        {
            LocationKey = recordKey,
            ClientKey   = recordKey,
            Header = new BERecordHeader
            {
                Pil         = alert.ProductIdentifier,
                Event       = CreateEvent(alertEvent),
                Locations   = [.. alertEvent.Areas.Select(CreateLocation)],
                SgmntChksum = alert.Identifier ?? alert.DetailKey ?? recordKey,
                ProcTm      = AlertFormat.Time(processed),
            },
            Data = new BERecordData
            {
                IssueTmUtc = AlertFormat.MinuteTime(ParseIssueTime(alert) ?? processed),
                Hdln = new BERecordHeadline
                {
                    HdlnTxt   = AlertFeed.GetHeadline(alert) ?? "",
                    VocHdlnCd = AlertVocals.FindCode(key.Phenomena, key.Significance) ?? "",
                },
                NarrTxt = new BERecordNarrative
                {
                    Ln = [text],
                },
            },
        };
    }

    private static string GetActionCode(AlertEvent alertEvent)
    {
        if (alertEvent.Cancelled) return "REM";

        return alertEvent.Alert.MessageTypeCode == 2 ||
               string.Equals(alertEvent.Alert.MessageType, "Update", StringComparison.OrdinalIgnoreCase)
            ? "CON"
            : "NEW";
    }

    private static DateTimeOffset? ParseIssueTime(AlertHeadline alert) => DateTimeOffset.TryParse(alert.IssueTimeLocal,
        CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset issued)
        ? issued
        : null;
}
