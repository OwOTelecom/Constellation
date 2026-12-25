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

namespace Constellation.Server.Moon.Alerts;

/// <summary>
///     Maps phenomena and significance codes to alert styles.
/// </summary>
public static class AlertStyles
{
    private static readonly Dictionary<char, AlertStyle> SignificanceStyles = new()
    {
        ['E'] = new AlertStyle(460, 0),
        ['W'] = new AlertStyle(450, 0),
        ['A'] = new AlertStyle(150, 2),
        ['S'] = new AlertStyle(150, 2),
        ['R'] = new AlertStyle(45, 2),
        ['L'] = new AlertStyle(25, 1),
        ['O'] = new AlertStyle(25, 1),
        ['M'] = new AlertStyle(20, 1),
    };

    private static readonly Dictionary<(string Phenomena, string Significance), AlertStyle> Styles = new()
    {
        [("TO", "W")]   = new AlertStyle(470, 0, 23),
        [("SV", "W")]   = new AlertStyle(465, 0, 24),
        [("TSA", "W")]  = new AlertStyle(464, 0, 1),
        [("TEM", "TB")] = new AlertStyle(460, 0),
        [("TRH", "W")]  = new AlertStyle(459, 1),
        [("SS", "W")]   = new AlertStyle(456, 0),
        [("HU", "W")]   = new AlertStyle(455, 0),
        [("FF", "W")]   = new AlertStyle(450, 0, 25),
        [("EW", "W")]   = new AlertStyle(445, 0, 1),
        [("TEV", "L")]  = new AlertStyle(435, 0),
        [("TO", "A")]   = new AlertStyle(425, 0),
        [("SV", "A")]   = new AlertStyle(420, 2),
        [("BZ", "W")]   = new AlertStyle(415, 0),
        [("IS", "W")]   = new AlertStyle(410, 0),
        [("WS", "W")]   = new AlertStyle(405, 0),
        [("SQ", "W")]   = new AlertStyle(404, 0),
        [("TY", "W")]   = new AlertStyle(400, 0),
        [("SS", "A")]   = new AlertStyle(396, 1),
        [("TY", "A")]   = new AlertStyle(395, 1),
        [("TR", "W")]   = new AlertStyle(390, 1),
        [("HU", "A")]   = new AlertStyle(380, 1),
        [("TR", "A")]   = new AlertStyle(370, 1),
        [("FA", "W")]   = new AlertStyle(360, 0),
        [("TS", "W")]   = new AlertStyle(355, 0),
        [("HW", "W")]   = new AlertStyle(345, 0),
        [("FL", "W")]   = new AlertStyle(340, 1),
        [("CF", "W")]   = new AlertStyle(335, 1),
        [("WW", "Y")]   = new AlertStyle(330, 1),
        [("TS", "B")]   = new AlertStyle(326, 1),
        [("TS", "Y")]   = new AlertStyle(325, 1),
        [("TS", "A")]   = new AlertStyle(320, 1),
        [("TVO", "W")]  = new AlertStyle(315, 1),
        [("TSP", "W")]  = new AlertStyle(310, 0),
        [("LE", "W")]   = new AlertStyle(305, 0),
        [("THM", "W")]  = new AlertStyle(301, 1),
        [("LS", "W")]   = new AlertStyle(300, 1),
        [("TFI", "W")]  = new AlertStyle(285, 0),
        [("TEQ", "W")]  = new AlertStyle(280, 0),
        [("WS", "A")]   = new AlertStyle(275, 1),
        [("TTW", "TB")] = new AlertStyle(270, 1),
        [("TTP", "S")]  = new AlertStyle(265, 1),
        [("HU", "S")]   = new AlertStyle(264, 1),
        [("TSL", "S")]  = new AlertStyle(261, 0),
        [("WW", "B")]   = new AlertStyle(255, 2),
        [("TAV", "W")]  = new AlertStyle(250, 1),
        [("EC", "W")]   = new AlertStyle(245, 1),
        [("XH", "W")]   = new AlertStyle(241, 0),
        [("EH", "W")]   = new AlertStyle(240, 1),
        [("XH", "A")]   = new AlertStyle(231, 0),
        [("EH", "A")]   = new AlertStyle(230, 2),
        [("EC", "A")]   = new AlertStyle(225, 2),
        [("WC", "W")]   = new AlertStyle(220, 1),
        [("WC", "Y")]   = new AlertStyle(215, 2),
        [("CW", "Y")]   = new AlertStyle(214, 2),
        [("WC", "A")]   = new AlertStyle(210, 2),
        [("HZ", "W")]   = new AlertStyle(205, 1),
        [("HZ", "A")]   = new AlertStyle(200, 2),
        [("HW", "A")]   = new AlertStyle(195, 2),
        [("WI", "Y")]   = new AlertStyle(192, 2),
        [("SU", "W")]   = new AlertStyle(190, 1),
        [("HT", "Y")]   = new AlertStyle(180, 2),
        [("LS", "A")]   = new AlertStyle(175, 2),
        [("LS", "S")]   = new AlertStyle(170, 2),
        [("LS", "Y")]   = new AlertStyle(165, 2),
        [("FA", "B")]   = new AlertStyle(161, 1),
        [("FF", "A")]   = new AlertStyle(160, 1),
        [("FF", "S")]   = new AlertStyle(156, 0),
        [("FA", "Y")]   = new AlertStyle(155, 1),
        [("FA", "A")]   = new AlertStyle(150, 1),
        [("FG", "Y")]   = new AlertStyle(145, 2),
        [("SM", "Y")]   = new AlertStyle(140, 2),
        [("CF", "Y")]   = new AlertStyle(135, 1),
        [("CF", "S")]   = new AlertStyle(130, 1),
        [("TCL", "B")]  = new AlertStyle(126, 1),
        [("CF", "A")]   = new AlertStyle(125, 2),
        [("FZ", "W")]   = new AlertStyle(120, 1),
        [("FZ", "A")]   = new AlertStyle(115, 2),
        [("ZF", "Y")]   = new AlertStyle(110, 2),
        [("FR", "Y")]   = new AlertStyle(105, 2),
        [("DU", "W")]   = new AlertStyle(102, 1),
        [("DS", "W")]   = new AlertStyle(100, 1),
        [("TWX", "B")]  = new AlertStyle(95, 2),
        [("FL", "A")]   = new AlertStyle(90, 2),
        [("FL", "Y")]   = new AlertStyle(85, 2),
        [("TOZ", "W")]  = new AlertStyle(78, 1, HeadlinePriority: 101),
        [("TAQ", "W")]  = new AlertStyle(77, 1, HeadlinePriority: 99),
        [("TAQ", "L")]  = new AlertStyle(76, 1, HeadlinePriority: 97),
        [("AS", "Y")]   = new AlertStyle(75, 2),
        [("TAQ", "A")]  = new AlertStyle(74, 2, HeadlinePriority: 93),
        [("TOZ", "L")]  = new AlertStyle(73, 1, HeadlinePriority: 96),
        [("TOZ", "A")]  = new AlertStyle(72, 1, HeadlinePriority: 94),
        [("TCD", "W")]  = new AlertStyle(65, 0),
        [("LW", "Y")]   = new AlertStyle(60, 2),
        [("TAP", "W")]  = new AlertStyle(59, 1, HeadlinePriority: 98),
        [("TAQ", "Y")]  = new AlertStyle(58, 2, HeadlinePriority: 92),
        [("TAP", "A")]  = new AlertStyle(57, 2, HeadlinePriority: 91),
        [("FW", "B")]   = new AlertStyle(54, 1),
        [("TCE", "M")]  = new AlertStyle(50, 1),
        [("TAV", "A")]  = new AlertStyle(45, 2),
        [("TAV", "M")]  = new AlertStyle(43, 1),
        [("FW", "A")]   = new AlertStyle(35, 2),
        [("DS", "Y")]   = new AlertStyle(31, 2),
        [("DU", "Y")]   = new AlertStyle(30, 2),
        [("TWX", "R")]  = new AlertStyle(25, 2),
        [("TLC", "L")]  = new AlertStyle(20, 0),
        [("RP", "S")]   = new AlertStyle(18, 2),
        [("SU", "Y")]   = new AlertStyle(15, 2),
        [("BH", "S")]   = new AlertStyle(12, 0),
        [("AF", "W")]   = new AlertStyle(6, 0),
        [("BW", "Y")]   = new AlertStyle(5, 2),
        [("AF", "Y")]   = new AlertStyle(4, 2),
    };
    private static readonly AlertStyle Unknown = new(50, 2);

    /// <summary>
    ///     Finds the style of an alert type.
    /// </summary>
    /// <param name="phenomena">The phenomena code.</param>
    /// <param name="significance">The significance code.</param>
    /// <returns>The matched style and the significance code it was found under.</returns>
    /// <remarks>
    ///     Without an exact match, only the first letter of the significance is used. Unknown types get a default
    ///     style.
    /// </remarks>
    public static (string Significance, AlertStyle Style) Find(string phenomena, string significance)
    {
        if (Styles.TryGetValue((phenomena, significance), out AlertStyle? exact)) return (significance, exact);
        if (significance.Length == 0) return (significance, Unknown);

        string letter = significance[..1];
        return (letter, Styles.GetValueOrDefault((phenomena, letter)) ??
                        SignificanceStyles.GetValueOrDefault(letter[0], Unknown));
    }
}
