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
using JetBrains.Annotations;

namespace Constellation.Core.Database.Entities;

/// <summary>
///     Video formats the pipeline encoder can output.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.Members)]
public enum EncoderFormat
{
    // ReSharper disable InconsistentNaming
    /// <summary>
    ///     Standard definition only.
    /// </summary>
    SD,
    /// <summary>
    ///     High definition only.
    /// </summary>
    HD,
    /// <summary>
    ///     Both high and standard definition.
    /// </summary>
    HDSD,
    // ReSharper restore InconsistentNaming
}

/// <summary>
///     Pipeline encoder settings of a <see cref="Star" />.
/// </summary>
public sealed record EncoderSettings : IValidatableObject
{
    /// <summary>
    ///     UDP address the encoder sends its transport stream to.
    /// </summary>
    [Required]
    [RegularExpression(DecoderSettings.UdpPattern, ErrorMessage = DecoderSettings.UdpError)]
    public string UdpOutput { get; set; } = "udp:224.1.1.102:1234";

    /// <summary>
    ///     IPv4 address of the output network interface. Omitted from the config when empty.
    /// </summary>
    [RegularExpression(PipelineConfig.IpPattern, ErrorMessage = PipelineConfig.IpError)]
    public string Interface { get; set; } = "";

    /// <summary>
    ///     Multicast time to live of the output.
    /// </summary>
    [Range(1, 255)]
    public int Ttl { get; set; } = 16;

    /// <summary>
    ///     Total output bitrate in bits per second.
    /// </summary>
    [Range(3_000_000, 9_000_000)]
    public int TotalBitrate { get; set; } = 4_500_000;

    /// <summary>
    ///     Video format of the output.
    /// </summary>
    public EncoderFormat Format { get; set; }

    /// <summary>
    ///     PID of the program map table.
    /// </summary>
    [Range(0, 8191)]
    public int PmtPid { get; set; } = 31;

    /// <summary>
    ///     Program number of the SD output.
    /// </summary>
    [Range(1, 65535)]
    public int SdProgramNumber { get; set; } = 1;

    /// <summary>
    ///     PID of the SD video stream.
    /// </summary>
    [Range(0, 8191)]
    public int SdVideoPid { get; set; } = 32;

    /// <summary>
    ///     PID of the SD audio stream.
    /// </summary>
    [Range(0, 8191)]
    public int SdAudioPid { get; set; } = 33;

    /// <summary>
    ///     SD video bitrate in bits per second.
    /// </summary>
    [Range(100_000, 50_000_000)]
    public int SdBitrate { get; set; } = 3_500_000;

    /// <summary>
    ///     Program number of the HD output.
    /// </summary>
    [Range(1, 65535)]
    public int HdProgramNumber { get; set; } = 2;

    /// <summary>
    ///     PID of the HD video stream.
    /// </summary>
    [Range(0, 8191)]
    public int HdVideoPid { get; set; } = 48;

    /// <summary>
    ///     PID of the HD audio stream.
    /// </summary>
    [Range(0, 8191)]
    public int HdAudioPid { get; set; } = 49;

    /// <summary>
    ///     HD video bitrate in bits per second.
    /// </summary>
    [Range(100_000, 50_000_000)]
    public int HdBitrate { get; set; } = 12_000_000;

    /// <summary>
    ///     Additional pipeline options in the form <c>--name=value</c>.
    /// </summary>
    public string[] ExtraOptions { get; set; } = [];

    /// <summary>
    ///     Builds the encoder config XML. Only options that apply to <see cref="Format" /> are included.
    /// </summary>
    /// <returns>The XML of the <c>EncoderConfig</c> element.</returns>
    public string ToConfig() => PipelineConfig.Build("EncoderConfig", this.Options(), this.ExtraOptions);

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
        PipelineConfig.Validate(this.ExtraOptions, this.Options(), nameof(this.ExtraOptions));

    private IEnumerable<(string, object?)> Options()
    {
        return
        [
            ("videofmt", this.Format switch
            {
                EncoderFormat.HD => "hd",
                EncoderFormat.HDSD => "hd+sd",
                _ => null,
            }),
            ("encoutpmtpid", this.PmtPid),
            ("encoutvidpid", Sd(this.SdVideoPid)),
            ("encoutaudpid", Sd(this.SdAudioPid)),
            ("encouttotbps", this.TotalBitrate),
            ("encoutttl", this.Ttl),
            ("encout", this.UdpOutput),
            ("encoutif", PipelineConfig.NullIfEmpty(this.Interface)),
            ("encoutvidbps", Sd(this.SdBitrate)),
            ("encoutpgm", Sd(this.SdProgramNumber)),
            ("encoutvidbpshd", Hd(this.HdBitrate)),
            ("encoutvidpidhd", Hd(this.HdVideoPid)),
            ("encoutaudpidhd", Hd(this.HdAudioPid)),
            ("encoutpgmhd", Hd(this.HdProgramNumber)),
        ];

        object? Sd(int value) => this.Format != EncoderFormat.HD
            ? value
            : null;

        object? Hd(int value) => this.Format != EncoderFormat.SD
            ? value
            : null;
    }
}
