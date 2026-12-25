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

using Constellation.Core.Weather.Records;

namespace Constellation.Server.Moon.Alerts;

/// <summary>
///     Maps alert types to headline vocal codes and audio clips.
/// </summary>
public static class AlertVocals
{
    private static readonly Dictionary<string, string> Codes = new()
    {
        ["HU_W"]  = "HE001",
        ["TY_W"]  = "HE002",
        ["HI_W"]  = "HE003",
        ["TO_A"]  = "HE004",
        ["SV_A"]  = "HE005",
        ["HU_A"]  = "HE006",
        ["TY_A"]  = "HE007",
        ["TR_W"]  = "HE008",
        ["TR_A"]  = "HE009",
        ["TI_W"]  = "HE010",
        ["HI_A"]  = "HE011",
        ["TI_A"]  = "HE012",
        ["BZ_W"]  = "HE013",
        ["IS_W"]  = "HE014",
        ["WS_W"]  = "HE015",
        ["HW_W"]  = "HE016",
        ["LE_W"]  = "HE017",
        ["ZR_Y"]  = "HE018",
        ["CF_W"]  = "HE019",
        ["LS_W"]  = "HE020",
        ["WW_Y"]  = "HE021",
        ["LB_Y"]  = "HE022",
        ["LE_Y"]  = "HE023",
        ["BZ_A"]  = "HE024",
        ["WS_A"]  = "HE025",
        ["FF_A"]  = "HE026",
        ["FA_A"]  = "HE027",
        ["FA_Y"]  = "HE028",
        ["HW_A"]  = "HE029",
        ["LE_A"]  = "HE030",
        ["SU_W"]  = "HE031",
        ["LS_Y"]  = "HE032",
        ["CF_A"]  = "HE033",
        ["ZF_Y"]  = "HE034",
        ["FG_Y"]  = "HE035",
        ["SM_Y"]  = "HE036",
        ["EC_W"]  = "HE037",
        ["EH_W"]  = "HE038",
        ["HZ_W"]  = "HE039",
        ["FZ_W"]  = "HE040",
        ["HT_Y"]  = "HE041",
        ["WC_Y"]  = "HE042",
        ["FR_Y"]  = "HE043",
        ["EC_A"]  = "HE044",
        ["EH_A"]  = "HE045",
        ["HZ_A"]  = "HE046",
        ["DS_W"]  = "HE047",
        ["WI_Y"]  = "HE048",
        ["SU_Y"]  = "HE049",
        ["AS_Y"]  = "HE050",
        ["WC_W"]  = "HE051",
        ["FZ_A"]  = "HE052",
        ["WC_A"]  = "HE053",
        ["AF_W"]  = "HE054",
        ["AF_Y"]  = "HE055",
        ["DU_Y"]  = "HE056",
        ["LW_Y"]  = "HE057",
        ["LS_A"]  = "HE058",
        ["HF_W"]  = "HE059",
        ["SR_W"]  = "HE060",
        ["GL_W"]  = "HE061",
        ["HF_A"]  = "HE062",
        ["UP_W"]  = "HE063",
        ["SE_W"]  = "HE064",
        ["SR_A"]  = "HE065",
        ["GL_A"]  = "HE066",
        ["MF_Y"]  = "HE067",
        ["MS_Y"]  = "HE068",
        ["SC_Y"]  = "HE069",
        ["UP_Y"]  = "HE070",
        ["LO_Y"]  = "HE071",
        ["AF_V"]  = "HE075",
        ["UP_A"]  = "HE076",
        ["TAV_W"] = "HE077",
        ["TAV_A"] = "HE078",
        ["TO_W"]  = "HE0110",
    };

    /// <summary>
    ///     Creates the audio sequence that announces an alert type.
    /// </summary>
    /// <param name="phenomena">The phenomena code.</param>
    /// <param name="significance">The significance code.</param>
    /// <returns>A sequence with the audio clip of the alert type.</returns>
    public static HeadlineVocalSequence CreateSequence(string phenomena, string significance) => new()
    {
        AudioSeq = new HeadlineAudioSequence
        {
            Code = "HE",
            AudioClip = new HeadlineAudioClip
            {
                Path = $@"domestic/vocalLocal/Cantore/Headline_Event_Phrases\{phenomena}_{significance}.wav",
            },
        },
    };

    /// <summary>
    ///     Finds the vocal code of an alert type.
    /// </summary>
    /// <param name="phenomena">The phenomena code.</param>
    /// <param name="significance">The significance code.</param>
    /// <returns>The vocal code, or <see langword="null" /> when the alert type has none.</returns>
    public static string? FindCode(string phenomena, string significance) =>
        Codes.GetValueOrDefault($"{phenomena}_{significance}");
}
