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
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using JetBrains.Annotations;
using Microsoft.Extensions.Options;

namespace Constellation.Core.Shared.Configuration;

/// <summary>
///     Configures the inputs, encoding, output and automation of a video feed.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class FeedSettings : IValidatableObject
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Converters =
        {
            new JsonStringEnumConverter(),
        },
    };

    private static readonly FeedSettingsValidator Validator = new();

    /// <summary>
    ///     The value passed to the FFmpeg <c>-loglevel</c> option.
    /// </summary>
    [Required]
    public string FfmpegLogLevel { get; set; } = "warning";

    /// <summary>
    ///     The time to wait before restarting FFmpeg after it exits or fails.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00", "01:00:00")]
    public TimeSpan RestartDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     The time FFmpeg may go without completing a chunk before it is killed.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan StallTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     The number of 188-byte transport stream packets in each chunk sent to receivers.
    /// </summary>
    [Range(1, 1024)]
    public int PacketsPerChunk { get; set; } = 7;

    /// <summary>
    ///     The number of chunks queued per receiver before the oldest are dropped.
    /// </summary>
    [Range(1, 65536)]
    public int ReceiverBufferChunks { get; set; } = 8192;

    /// <summary>
    ///     The settings for releasing output on the stream clock.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public PacingOptions Pacing { get; set; } = new();

    /// <summary>
    ///     The video source, which must have a URL.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public InputOptions VideoInput { get; set; } = new();

    /// <summary>
    ///     The separate audio source. Audio comes from <see cref="VideoInput" /> when its URL is blank.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public InputOptions AudioInput { get; set; } = new();

    /// <summary>
    ///     The video scaling and encoding settings.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public VideoEncodingOptions Video { get; set; } = new();

    /// <summary>
    ///     The audio encoding settings.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public AudioEncodingOptions Audio { get; set; } = new();

    /// <summary>
    ///     The MPEG transport stream multiplexing settings.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public TransportStreamOptions TransportStream { get; set; } = new();

    /// <summary>
    ///     The settings for detecting cues in the video input.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public CueDetectionOptions CueDetection { get; set; } = new();

    /// <summary>
    ///     The time a receiver has to report an exec result, in addition to any wait for the cue.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "1.00:00:00")]
    public TimeSpan ExecTimeout { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    ///     The webhook URL that sent commands are posted to, or <see langword="null" /> to post none.
    /// </summary>
    [Url]
    public string? DiscordWebhook { get; set; }

    /// <summary>
    ///     Validates these settings and their nested options.
    /// </summary>
    /// <returns>The combined failure messages, or <see langword="null" /> when the settings are valid.</returns>
    public string? Error() => Validator.Validate(null, this) is { Failed: true } result
        ? string.Join(" ", result.Failures)
        : null;

    /// <summary>
    ///     Serializes these settings to JSON with enums written as names.
    /// </summary>
    /// <returns>The JSON text.</returns>
    public string ToJson() => JsonSerializer.Serialize(this, Json);

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (new object?[]
            {
                this.Pacing, this.VideoInput, this.Video, this.Audio, this.TransportStream,
            }.Contains(null))
            yield break;

        if (string.IsNullOrWhiteSpace(this.VideoInput.Url))
            yield return new ValidationResult("The video input has no URL.", [nameof(this.VideoInput)]);

        if (this.TransportStream.VideoPid == this.TransportStream.AudioPid)
            yield return new ValidationResult("The video and audio PIDs must differ.", [nameof(this.TransportStream)]);

        int rateKbps = this.TransportStream.MuxRateKbps ?? this.Video.MaxBitrateKbps + this.Audio.BitrateKbps;
        long bufferBits = (long)this.Pacing.BufferChunks * this.PacketsPerChunk * Shared.TransportStream.PacketSize * 8;
        if (this.Pacing.Enabled && bufferBits < rateKbps * 1000d * this.Pacing.Delay.TotalSeconds)
            yield return new ValidationResult(
                $"Pacing.BufferChunks cannot hold {this.Pacing.Delay} of output at {rateKbps} kbps, raise it or PacketsPerChunk.",
                [nameof(this.Pacing)]);
    }

    /// <summary>
    ///     Deserializes settings without validating them.
    /// </summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The settings, or the defaults when the JSON is a <c>null</c> literal.</returns>
    public static FeedSettings FromJson
        (string json) => JsonSerializer.Deserialize<FeedSettings>(json, Json) ?? new FeedSettings();
}

/// <summary>
///     Configures how a feed releases output according to its program clock reference (PCR).
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class PacingOptions
{
    /// <summary>
    ///     Whether output is paced. Chunks are published as FFmpeg produces them otherwise.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    ///     The number of chunks held while waiting for release.
    /// </summary>
    /// <remarks>Validation requires room for <see cref="Delay" /> of output at the mux rate.</remarks>
    [Range(1, 1_000_000)]
    public int BufferChunks { get; set; } = 32768;

    /// <summary>
    ///     The largest deviation from the schedule allowed before pacing resynchronizes.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "00:01:00")]
    public TimeSpan MaxDrift { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     The time output is held back at the start and after the buffer runs empty.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00", "00:01:00")]
    public TimeSpan Delay { get; set; }
}

/// <summary>
///     Configures an FFmpeg input.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class InputOptions
{
    /// <summary>
    ///     The input URL passed to FFmpeg.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    ///     The forced input format, or <see langword="null" /> to let FFmpeg detect it.
    /// </summary>
    public string? Format { get; set; }

    /// <summary>
    ///     Whether the input is read at its native rate with <c>-re</c>.
    /// </summary>
    public bool RealTime { get; set; }

    /// <summary>
    ///     Whether the input repeats indefinitely.
    /// </summary>
    public bool Loop { get; set; }

    /// <summary>
    ///     The program to select streams from, or <see langword="null" /> to search the whole input.
    /// </summary>
    [Range(0, int.MaxValue)]
    public int? Program { get; set; }

    /// <summary>
    ///     The additional FFmpeg arguments placed before the input.
    /// </summary>
    public string[] ExtraArguments { get; set; } = [];
}

/// <summary>
///     Configures video scaling, composition and encoding.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class VideoEncodingOptions : IValidatableObject
{
    private static readonly Dictionary<string, double> NamedFrameRates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ntsc"]      = 30000 / 1001d,
        ["qntsc"]     = 30000 / 1001d,
        ["sntsc"]     = 30000 / 1001d,
        ["pal"]       = 25,
        ["qpal"]      = 25,
        ["spal"]      = 25,
        ["film"]      = 24,
        ["ntsc-film"] = 24000 / 1001d,
    };

    /// <summary>
    ///     The output width in pixels.
    /// </summary>
    [Range(16, 8192)]
    public int Width { get; set; } = 720;

    /// <summary>
    ///     The output height in pixels.
    /// </summary>
    [Range(16, 8192)]
    public int Height { get; set; } = 480;

    /// <summary>
    ///     The output frame rate as a number, a ratio or an FFmpeg name such as <c>ntsc</c>.
    /// </summary>
    [Required]
    public string FrameRate { get; set; } = "30000/1001";

    /// <summary>
    ///     The display aspect ratio, such as <c>4:3</c>.
    /// </summary>
    [Required]
    public string AspectRatio { get; set; } = "4:3";

    /// <summary>
    ///     The way video is fitted to the output when no overlays are composited.
    /// </summary>
    public ScaleMode ScaleMode { get; set; } = ScaleMode.Letterbox;

    /// <summary>
    ///     The default overlay settings.
    /// </summary>
    [Required]
    [ValidateObjectMembers]
    public OverlayOptions Overlay { get; set; } = new();

    /// <summary>
    ///     The FFmpeg scaler flags, such as <c>lanczos</c>.
    /// </summary>
    [Required]
    public string ScalingAlgorithm { get; set; } = "lanczos";

    /// <summary>
    ///     Whether video is encoded as interlaced.
    /// </summary>
    public bool Interlaced { get; set; } = true;

    /// <summary>
    ///     Whether the top field comes first. This applies only to interlaced output.
    /// </summary>
    public bool TopFieldFirst { get; set; } = true;

    /// <summary>
    ///     The FFmpeg video encoder name.
    /// </summary>
    [Required]
    public string Codec { get; set; } = "libx264";

    /// <summary>
    ///     The encoder profile, or <see langword="null" /> to use the encoder default.
    /// </summary>
    public string? Profile { get; set; } = "main";

    /// <summary>
    ///     The encoder level, or <see langword="null" /> to use the encoder default.
    /// </summary>
    public string? Level { get; set; } = "3.1";

    /// <summary>
    ///     The encoder preset, or <see langword="null" /> to use the encoder default.
    /// </summary>
    public string? Preset { get; set; } = "fast";

    /// <summary>
    ///     The FFmpeg output pixel format.
    /// </summary>
    [Required]
    public string PixelFormat { get; set; } = "yuv420p";

    /// <summary>
    ///     The target bitrate in kilobits per second.
    /// </summary>
    [Range(1, 1_000_000)]
    public int BitrateKbps { get; set; } = 4500;

    /// <summary>
    ///     The maximum bitrate in kilobits per second.
    /// </summary>
    [Range(1, 1_000_000)]
    public int MaxBitrateKbps { get; set; } = 4500;

    /// <summary>
    ///     The rate control buffer size in kilobits.
    /// </summary>
    [Range(1, 1_000_000)]
    public int BufferSizeKbits { get; set; } = 2250;

    /// <summary>
    ///     The keyframe interval in frames.
    /// </summary>
    [Range(1, 10_000)]
    public int GopSize { get; set; } = 60;

    /// <summary>
    ///     Whether constant bitrate signalling is enabled. This applies only to <c>libx264</c>.
    /// </summary>
    public bool ConstantBitrate { get; set; } = true;

    /// <summary>
    ///     The additional filters applied at the end of the video chain. Blank entries are ignored.
    /// </summary>
    public string[] ExtraFilters { get; set; } = [];

    /// <summary>
    ///     The additional FFmpeg arguments placed after the video encoding options.
    /// </summary>
    public string[] ExtraArguments { get; set; } = [];

    /// <summary>
    ///     Parses <see cref="FrameRate" /> into frames per second.
    /// </summary>
    /// <param name="rate">The parsed rate. It is only meaningful when the method succeeds.</param>
    /// <returns><see langword="true" /> when the frame rate is a finite positive number.</returns>
    public bool TryGetFrameRate(out double rate)
    {
        ReadOnlySpan<char> value = this.FrameRate.AsSpan().Trim();
        if (NamedFrameRates.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(value, out rate)) return true;

        int separator = value.IndexOfAny('/', ':');
        double denominator = 1;
        bool parsed = separator < 0
            ? double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out rate)
            : double.TryParse(value[..separator], NumberStyles.Float, CultureInfo.InvariantCulture, out rate) &&
              double.TryParse(value[(separator + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out denominator);
        rate /= denominator;

        return parsed && double.IsFinite(rate) && rate > 0;
    }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!this.TryGetFrameRate(out _))
            yield return new ValidationResult($"FrameRate '{this.FrameRate}' is not a valid frame rate.",
                [nameof(this.FrameRate)]);
    }
}

/// <summary>
///     Specifies how video is fitted to an output with a different aspect ratio.
/// </summary>
public enum ScaleMode
{
    /// <summary>
    ///     Preserves the aspect ratio and fills the remaining area with black.
    /// </summary>
    Letterbox,
    /// <summary>
    ///     Fills the output without preserving the aspect ratio.
    /// </summary>
    Stretch,
    /// <summary>
    ///     Preserves the aspect ratio, fills the output and crops the excess.
    /// </summary>
    Crop,
}

/// <summary>
///     Configures the default overlay and the video window within overlay images.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class OverlayOptions
{
    /// <summary>
    ///     The file name of the default overlay, or <see langword="null" /> for none.
    /// </summary>
    public string? Image { get; set; }

    /// <summary>
    ///     The area that shows video, or <see langword="null" /> to detect it from transparent pixels.
    /// </summary>
    [ValidateObjectMembers]
    public OverlayWindow? Window { get; set; }
}

/// <summary>
///     Defines the video area of an overlay in source image pixels.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class OverlayWindow
{
    /// <summary>
    ///     The distance from the left edge of the image.
    /// </summary>
    [Range(0, 65535)]
    public int X { get; set; }

    /// <summary>
    ///     The distance from the top edge of the image.
    /// </summary>
    [Range(0, 65535)]
    public int Y { get; set; }

    /// <summary>
    ///     The width of the window.
    /// </summary>
    [Range(1, 65535)]
    public int Width { get; set; }

    /// <summary>
    ///     The height of the window.
    /// </summary>
    [Range(1, 65535)]
    public int Height { get; set; }
}

/// <summary>
///     Configures audio filtering and encoding.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class AudioEncodingOptions
{
    /// <summary>
    ///     The FFmpeg audio encoder name.
    /// </summary>
    [Required]
    public string Codec { get; set; } = "ac3";

    /// <summary>
    ///     The bitrate in kilobits per second.
    /// </summary>
    [Range(1, 10_000)]
    public int BitrateKbps { get; set; } = 256;

    /// <summary>
    ///     The sample rate in hertz.
    /// </summary>
    [Range(8000, 192_000)]
    public int SampleRate { get; set; } = 48000;

    /// <summary>
    ///     The number of output channels.
    /// </summary>
    [Range(1, 8)]
    public int Channels { get; set; } = 2;

    /// <summary>
    ///     The FFmpeg filters applied to the audio. Blank entries are ignored.
    /// </summary>
    public string[] ExtraFilters { get; set; } = [];

    /// <summary>
    ///     The additional FFmpeg arguments placed after the audio encoding options.
    /// </summary>
    public string[] ExtraArguments { get; set; } = [];
}

/// <summary>
///     Configures the FFmpeg MPEG transport stream muxer.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class TransportStreamOptions
{
    /// <summary>
    ///     The packet identifier of the video stream, which must differ from <see cref="AudioPid" />.
    /// </summary>
    [Range(0x10, 0x1FFE)]
    public int VideoPid { get; set; } = 7680;

    /// <summary>
    ///     The packet identifier of the audio stream, which must differ from <see cref="VideoPid" />.
    /// </summary>
    [Range(0x10, 0x1FFE)]
    public int AudioPid { get; set; } = 4128;

    /// <summary>
    ///     The program clock reference interval in milliseconds.
    /// </summary>
    [Range(1, 1000)]
    public int PcrPeriodMilliseconds { get; set; } = 20;

    /// <summary>
    ///     The program association table interval in seconds.
    /// </summary>
    [Range(0.01, 60)]
    public double PatPeriodSeconds { get; set; } = 0.10;

    /// <summary>
    ///     The service description table interval in seconds.
    /// </summary>
    [Range(0.01, 60)]
    public double SdtPeriodSeconds { get; set; } = 0.25;

    /// <summary>
    ///     The mux rate in kilobits per second, or <see langword="null" /> to leave it unset.
    /// </summary>
    [Range(1, 1_000_000)]
    public int? MuxRateKbps { get; set; } = 5300;

    /// <summary>
    ///     The service provider metadata, or <see langword="null" /> to leave it unset.
    /// </summary>
    public string? ServiceProvider { get; set; }

    /// <summary>
    ///     The service name metadata, or <see langword="null" /> to leave it unset.
    /// </summary>
    public string? ServiceName { get; set; }

    /// <summary>
    ///     The title metadata, or <see langword="null" /> to leave it unset.
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    ///     The audio language code, or <see langword="null" /> to leave it unset.
    /// </summary>
    public string? AudioLanguage { get; set; } = "eng";

    /// <summary>
    ///     The additional FFmpeg arguments placed after the muxer options.
    /// </summary>
    public string[] ExtraArguments { get; set; } = [];
}

/// <summary>
///     Configures cue detection by comparing input frames with a reference image.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed class CueDetectionOptions : IValidatableObject
{
    /// <summary>
    ///     Whether cue detection runs. The other settings are not cross-checked when disabled.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    ///     The local path of the reference image, set at runtime and never serialized.
    /// </summary>
    [JsonIgnore]
    public string? Reference { get; set; }

    /// <summary>
    ///     The width in pixels that frames are scaled to for comparison.
    /// </summary>
    [Range(8, 512)]
    public int Width { get; set; } = 96;

    /// <summary>
    ///     The height in pixels that frames are scaled to for comparison.
    /// </summary>
    [Range(8, 512)]
    public int Height { get; set; } = 54;

    /// <summary>
    ///     The regions that must match the reference throughout the cue.
    /// </summary>
    public FrameRegion[] Hold { get; set; } = [];

    /// <summary>
    ///     The regions that must match and then stop matching to trigger the cue.
    /// </summary>
    /// <remarks>When empty, the cue triggers as soon as the <see cref="Hold" /> regions match for long enough.</remarks>
    public FrameRegion[] Leave { get; set; } = [];

    /// <summary>
    ///     The highest mean color difference per channel that counts as a match, from 0 to 255.
    /// </summary>
    [Range(0, 255)]
    public double Threshold { get; set; } = 4;

    /// <summary>
    ///     The number of consecutive frames needed to confirm a detection.
    /// </summary>
    [Range(1, 300)]
    public int Frames { get; set; } = 5;

    /// <summary>
    ///     The local time of day that anchors the detection windows.
    /// </summary>
    public TimeSpan At { get; set; } = new(0, 17, 30);

    /// <summary>
    ///     The interval between detection windows.
    /// </summary>
    public TimeSpan Every { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    ///     The duration of each window, which cannot exceed <see cref="Every" />.
    /// </summary>
    public TimeSpan Length { get; set; } = TimeSpan.FromMinutes(4);

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!this.Enabled) yield break;

        if (this.Hold.Length == 0 || this.Hold.Concat(this.Leave).Any(region => !region.IsValid))
            yield return new ValidationResult(
                "Cue detection needs 'Hold' regions, and all regions must lie within the frame (0-1).",
                [nameof(this.Hold), nameof(this.Leave)]);

        if (this.At < TimeSpan.Zero || this.At >= TimeSpan.FromDays(1))
            yield return new ValidationResult("Cue detection must have an 'At' time within a day.", [nameof(this.At)]);

        if (this.Every <= TimeSpan.Zero || this.Every > TimeSpan.FromDays(1))
            yield return new ValidationResult("Cue detection must repeat 'Every' more than zero and at most a day.",
                [nameof(this.Every)]);

        if (this.Length <= TimeSpan.Zero || this.Length > this.Every)
            yield return new ValidationResult("Cue detection 'Length' must be more than zero and at most 'Every'.",
                [nameof(this.Length)]);
    }
}

/// <summary>
///     Validates <see cref="FeedSettings" /> with source-generated code.
/// </summary>
[OptionsValidator]
public sealed partial class FeedSettingsValidator : IValidateOptions<FeedSettings>;
