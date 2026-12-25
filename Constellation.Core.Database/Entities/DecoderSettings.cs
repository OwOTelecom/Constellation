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

namespace Constellation.Core.Database.Entities;

/// <summary>
///     Pipeline decoder settings of a <see cref="Star" />.
/// </summary>
public sealed record DecoderSettings : IValidatableObject
{
    /// <summary>
    ///     Validation message for an invalid UDP address.
    /// </summary>
    public const string UdpError = "Must be in the form udp:address:port, with an IPv4 address and a port from 1 to 65535.";
    /// <summary>
    ///     Regular expression for an address in the form <c>udp:address:port</c>.
    /// </summary>
    public const string UdpPattern = $@"^udp:({PipelineConfig.Octet}\.){{3}}{PipelineConfig.Octet}:" +
                                     @"(6553[0-5]|655[0-2][0-9]|65[0-4][0-9]{2}|6[0-4][0-9]{3}|[1-5][0-9]{4}|[1-9][0-9]{0,3})\z";

    /// <summary>
    ///     UDP address the decoder receives its transport stream from.
    /// </summary>
    [Required]
    [RegularExpression(UdpPattern, ErrorMessage = UdpError)]
    public string UdpInput { get; set; } = "udp:224.1.1.101:1234";

    /// <summary>
    ///     IPv4 address of the input network interface. Omitted from the config when empty.
    /// </summary>
    [RegularExpression(PipelineConfig.IpPattern, ErrorMessage = PipelineConfig.IpError)]
    public string Interface { get; set; } = "";

    /// <summary>
    ///     IPv4 address of the input source. Omitted from the config when empty.
    /// </summary>
    [RegularExpression(PipelineConfig.IpPattern, ErrorMessage = PipelineConfig.IpError)]
    public string SourceAddress { get; set; } = "";

    /// <summary>
    ///     Program number to decode from the input.
    /// </summary>
    [Range(1, 65535)]
    public int ProgramNumber { get; set; } = 1;

    /// <summary>
    ///     PID of the input video stream.
    /// </summary>
    [Range(0, 8191)]
    public int VideoPid { get; set; } = 7680;

    /// <summary>
    ///     PID of the input audio stream.
    /// </summary>
    [Range(0, 8191)]
    public int AudioPid { get; set; } = 4128;

    /// <summary>
    ///     PID written as the <c>twcdatapid</c> option.
    /// </summary>
    [Range(0, 8191)]
    public int DataPid { get; set; } = 418;

    /// <summary>
    ///     Whether the input video is H.264.
    /// </summary>
    public bool H264Input { get; set; }

    /// <summary>
    ///     Whether the Cirrus card is enabled. Only applies to <see cref="EncoderFormat.SD" />.
    /// </summary>
    public bool CirrusCard { get; set; } = true;

    /// <summary>
    ///     Whether Nielsen support is enabled.
    /// </summary>
    public bool NielsenSupport { get; set; }

    /// <summary>
    ///     Nielsen mode written as the <c>nielsenmodedef</c> option.
    /// </summary>
    [Range(0, 9)]
    public int NielsenMode { get; set; } = 3;

    /// <summary>
    ///     Nielsen SID in a form such as <c>FD,350,FX</c>. Omitted from the config when empty.
    /// </summary>
    [StringLength(32)]
    [RegularExpression(@"^[A-Za-z0-9]+,[0-9]+,[A-Za-z0-9]+\z", ErrorMessage = "Must be in the form FD,350,FX.")]
    public string NielsenSid { get; set; } = "";

    /// <summary>
    ///     Up to eight DPI PIDs separated by commas.
    /// </summary>
    [RegularExpression(@"^[0-9]{1,4}(,[0-9]{1,4}){0,7}\z", ErrorMessage = "Must be up to 8 PIDs separated by commas.")]
    public string DpiPids { get; set; } = "220";

    /// <summary>
    ///     PID written as the <c>dpigpi</c> option.
    /// </summary>
    [Range(0, 8191)]
    public int DpiGpiPid { get; set; } = 220;

    /// <summary>
    ///     Additional pipeline options in the form <c>--name=value</c>.
    /// </summary>
    public string[] ExtraOptions { get; set; } = [];

    /// <summary>
    ///     Builds the decoder config XML.
    /// </summary>
    /// <param name="format">The output format of the Star's encoder.</param>
    /// <returns>The XML of the <c>DecoderConfig</c> element.</returns>
    public string ToConfig
        (EncoderFormat format) => PipelineConfig.Build("DecoderConfig", this.Options(format), this.ExtraOptions);

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        PipelineConfig.Validate(this.ExtraOptions, this.Options(EncoderFormat.SD), nameof(this.ExtraOptions));

    private IEnumerable<(string, object?)> Options(EncoderFormat format) =>
    [
        ("bcstpgm", this.ProgramNumber),
        ("bcstinvidpid", this.VideoPid),
        ("bcstinaudpid", this.AudioPid),
        ("twcdatapid", this.DataPid),
        ("nielsensupport", Convert.ToInt32(this.NielsenSupport)),
        ("nielsenmodedef", this.NielsenMode),
        ("nielsensiddef", PipelineConfig.NullIfEmpty(this.NielsenSid)),
        ("dpiin", PipelineConfig.NullIfEmpty(this.DpiPids)),
        ("cirrus", Convert.ToInt32(this.CirrusCard && format == EncoderFormat.SD)),
        ("dpigpi", this.DpiGpiPid),
        ("bcstin", this.UdpInput),
        ("bcstinif", PipelineConfig.NullIfEmpty(this.Interface)),
        ("bcstinsrc", PipelineConfig.NullIfEmpty(this.SourceAddress)),
        ("h264", this.H264Input
            ? 1
            : null),
    ];
}
