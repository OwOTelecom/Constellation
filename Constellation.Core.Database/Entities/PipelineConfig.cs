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

using System.Collections.Frozen;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Constellation.Core.Database.Entities;

/// <summary>
///     Builds and validates pipeline config files for Stars.
/// </summary>
public static partial class PipelineConfig
{
    /// <summary>
    ///     Validation message for an invalid IPv4 address.
    /// </summary>
    public const string IpError = "Must be an IPv4 address.";
    /// <summary>
    ///     Regular expression for an IPv4 address.
    /// </summary>
    public const string IpPattern = $@"^({Octet}\.){{3}}{Octet}\z";

    /// <summary>
    ///     Regular expression for a number from 0 to 255.
    /// </summary>
    internal const string Octet = "(25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])";

    private static readonly FrozenSet<string> Options =
        """
            uniquepids videofmt hdsdopts hdsdsafeleft hdsdsaferight usegfx simviz bcstin bcstinif bcstinsrc bcstpgm bcstinvidpid
            bcstinaudpid bcstdecopts aspect audio emaudio emaudgain emaudgainHd emaudsilence emaudlang emaudbsmod dolbycert
            bcstaudio bcstaudmixdn gfxaudio gfxaudmixdn localaudio encaudio ciraudio videobox videoout filmmode traceflags
            healthmask summins summask fakemixer localmonitor encoutopt encoutdmddelay encout encoutif encoutttl encouttotbps
            encoutvidbps encoutvidbpshd encoutvidhdpct encoutpmtpid encoutvidpid encoutvidpidhd encoutaudpid encoutaudpidhd
            encoutemaudpid encoutemaudpidhd encoutpgm encoutpgmhd encoutjoin encoutaudgain encoutaudgaindnmix encoutaudgainhd
            cirrus cirrusaudgain h264 nielsensupport nielsenmodedef nielsensiddef nielsensidhd nielsensidanf latency telnet gdb
            exceptopt pri ostick vizoffset logprefix logopts logrpd dpiin dpigpi dpiopts dpidur propsfile pc gvedit gveditopt
            simvitc bcstoverlay helperproc1 helperproc2 bcstpgm1 bcstpgm2 bcstpgm3 bcstpgm4 tsmaudburst tsmvidburst tsmfixedoh
            tsmvaroh twcdatapid ts1indatapids ts1indatapidsxtra ts1datafilter0 ts1datafilter1 ts1datafilter2 ts1datafilter3
            ts1datafilter4 ts1datafilter5 ts1datafilter6 ts1datafilter7 ts2in ts2inif ts2insrc ts2indatapids ts2indatapidsxtra
            ts2datafilter0 ts2datafilter1 ts2datafilter2 ts2datafilter3 ts2datafilter4 ts2datafilter5 ts2datafilter6
            ts2datafilter7
            """.Split((char[])[' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Builds the XML of a pipeline config.
    /// </summary>
    /// <param name="root">The name of the root element.</param>
    /// <param name="options">The options to write. Those with a <see langword="null" /> value are omitted.</param>
    /// <param name="extra">Additional options in the form <c>--name=value</c>. Malformed lines are omitted.</param>
    /// <returns>The config XML.</returns>
    public static string Build(string root, IEnumerable<(string Key, object? Value)> options, string[] extra) => new XElement(
        root,
        options.Where(option => option.Value is not null)
            .Select(option => (option.Key, Value: FormattableString.Invariant($"{option.Value}")))
            .Concat(extra.Select(line => Option().Match(line))
                .Where(match => match.Success)
                .Select(match => (Key: match.Groups[1].Value, match.Groups[2].Value)))
            .Select(option => new XElement("key", new XAttribute("name", option.Key), option.Value))).ToString();

    /// <summary>
    ///     Encodes a config as ASCII.
    /// </summary>
    /// <param name="config">The config XML.</param>
    /// <returns>The encoded bytes.</returns>
    public static byte[] Encode(string config) => Encoding.ASCII.GetBytes(config);

    /// <summary>
    ///     Converts an empty string to <see langword="null" />.
    /// </summary>
    /// <param name="value">The string to convert.</param>
    /// <returns>The string, or <see langword="null" /> when it is empty.</returns>
    public static string? NullIfEmpty(string value) => value.Length == 0
        ? null
        : value;

    /// <summary>
    ///     Validates additional pipeline options.
    /// </summary>
    /// <param name="extra">The additional options in the form <c>--name=value</c>.</param>
    /// <param name="options">The options already set by dedicated properties.</param>
    /// <param name="member">The name of the member that holds the additional options.</param>
    /// <returns>An error for each malformed, unknown, conflicting or repeated option.</returns>
    public static IEnumerable<ValidationResult> Validate
        (string[] extra, IEnumerable<(string Key, object? Value)> options, string member)
    {
        HashSet<string> typed = options.Where(o => o.Value is not null)
            .Select(o => o.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        foreach (string line in extra)
            if (Option().Match(line) is not { Success: true } match || !Options.Contains(match.Groups[1].Value))
                yield return new ValidationResult($"'{line}' isn't a pipeline option, use --name=value.", [member]);
            else if (typed.Contains(match.Groups[1].Value))
                yield return new ValidationResult($"--{match.Groups[1].Value} is already set by the fields above.", [member]);
            else if (!seen.Add(match.Groups[1].Value))
                yield return new ValidationResult($"--{match.Groups[1].Value} is set more than once.", [member]);
    }

    [GeneratedRegex(@"^--([A-Za-z0-9]+)=([\x20-\x7E]+)\z")]
    private static partial Regex Option();
}
