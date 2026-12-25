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
using Constellation.Core.Shared.Configuration;

namespace Constellation.Server.Video.Pipeline;

/// <summary>
///     Builds the FFmpeg command line of a feed.
/// </summary>
public static class FfmpegArgumentBuilder
{
    /// <summary>
    ///     Builds the arguments that write the transport stream to standard output.
    /// </summary>
    /// <param name="options">The settings of the feed.</param>
    /// <param name="cueUrl">The URL for cue detection frames, or <see langword="null" /> to leave them out.</param>
    /// <param name="compositor">
    ///     The compositor that provides the graphics layer, or <see langword="null" /> for none.
    /// </param>
    /// <returns>The arguments in order.</returns>
    public static IReadOnlyList<string> Build(FeedSettings options, string? cueUrl, Compositor? compositor)
    {
        bool separateAudio = !string.IsNullOrWhiteSpace(options.AudioInput.Url);
        TransportStreamOptions ts = options.TransportStream;
        VideoEncodingOptions video = options.Video;

        string[] console = compositor is null
            ? ["-nostdin"]
            : ["-nostats", "-stats_period", "0.05"];
        List<string> args = ["-hide_banner", "-loglevel", options.FfmpegLogLevel, .. console];

        AddInput(args, options.VideoInput);
        if (separateAudio) AddInput(args, options.AudioInput);
        if (compositor is not null)
            args.AddRange(
            [
                "-f", "rawvideo", "-pix_fmt", "bgra", "-video_size", Invariant($"{video.Width}x{video.Height}"),
                "-framerate", video.FrameRate, "-i", compositor.Url,
            ]);

        args.AddRange(
        [
            "-filter_complex", BuildFilterGraph(options, separateAudio, compositor, cueUrl is not null),
            "-map", "[outv]", "-map", "[aud]",
            "-streamid", Invariant($"0:{ts.VideoPid}"), "-streamid", Invariant($"1:{ts.AudioPid}"),
        ]);

        AddVideoEncoding(args, video);
        AddAudioEncoding(args, options.Audio);
        AddMuxer(args, ts);

        args.Add("pipe:1");

        if (cueUrl is not null)
            args.AddRange(["-map", "[cue]", "-fps_mode", "passthrough", "-c:v", "rawvideo", "-f", "rawvideo", cueUrl]);

        return args;
    }

    private static void AddAudioEncoding(List<string> args, AudioEncodingOptions audio)
    {
        args.AddRange(
        [
            "-c:a", audio.Codec,
            "-b:a", Invariant($"{audio.BitrateKbps}k"),
            "-ar", Invariant(audio.SampleRate),
            "-ac", Invariant(audio.Channels),
        ]);
        args.AddRange(audio.ExtraArguments);
    }

    private static void AddInput(List<string> args, InputOptions input)
    {
        if (input.RealTime) args.Add("-re");
        if (input.Loop) args.AddRange(["-stream_loop", "-1"]);
        args.AddRange(input.ExtraArguments);
        AddOptional(args, "-f", input.Format);
        args.AddRange(["-i", input.Url!]);
    }

    private static void AddMuxer(List<string> args, TransportStreamOptions ts)
    {
        args.AddRange(
        [
            "-f", "mpegts",
            "-pcr_period", Invariant(ts.PcrPeriodMilliseconds),
            "-pat_period", Invariant(ts.PatPeriodSeconds),
            "-sdt_period", Invariant(ts.SdtPeriodSeconds),
            "-flush_packets", "1",
            "-mpegts_flags", "+pat_pmt_at_frames",
        ]);
        if (ts.MuxRateKbps is { } muxRate) args.AddRange(["-muxrate", Invariant($"{muxRate}k")]);
        AddOptional(args, "-metadata", ts.ServiceProvider, "service_provider=");
        AddOptional(args, "-metadata", ts.ServiceName, "service_name=");
        AddOptional(args, "-metadata", ts.Title, "title=");
        AddOptional(args, "-metadata:s:a:0", ts.AudioLanguage, "language=");
        args.AddRange(ts.ExtraArguments);
    }

    private static void AddOptional(List<string> args, string name, string? value, string prefix = "")
    {
        if (!string.IsNullOrWhiteSpace(value)) args.AddRange([name, prefix + value]);
    }

    private static void AddVideoEncoding(List<string> args, VideoEncodingOptions video)
    {
        args.AddRange(["-c:v", video.Codec]);
        AddOptional(args, "-profile:v", video.Profile);
        AddOptional(args, "-level", video.Level);
        AddOptional(args, "-preset", video.Preset);
        args.AddRange(["-pix_fmt", video.PixelFormat, "-aspect", video.AspectRatio]);
        if (video.Interlaced) args.AddRange(["-flags", "+ilme+ildct"]);
        args.AddRange(
        [
            "-b:v", Invariant($"{video.BitrateKbps}k"),
            "-maxrate", Invariant($"{video.MaxBitrateKbps}k"),
            "-bufsize", Invariant($"{video.BufferSizeKbits}k"),
            "-g", Invariant(video.GopSize),
        ]);
        if (video.Codec == "libx264")
        {
            string x264 = Invariant($"keyint={video.GopSize}:min-keyint={video.GopSize}:no-scenecut=1");
            if (video.ConstantBitrate) x264 = "nal-hrd=cbr:force-cfr=1:" + x264;
            args.AddRange(["-x264-params", x264]);
        }

        args.AddRange(video.ExtraArguments);
    }

    private static string BuildFilterGraph(FeedSettings options, bool separateAudio, Compositor? compositor, bool cue)
    {
        VideoEncodingOptions video = options.Video;
        string videoStream = StreamSpecifier(0, options.VideoInput, 'v');
        string audioStream = separateAudio
            ? StreamSpecifier(1, options.AudioInput, 'a')
            : StreamSpecifier(0, options.VideoInput, 'a');
        int width = video.Width;
        int height = video.Height;
        string flags = video.ScalingAlgorithm;
        string fps = compositor is null
            ? $"fps={video.FrameRate}"
            : $"fps={video.FrameRate}:start_time=0";
        string aspect = video.AspectRatio.Replace(':', '/');
        List<string> videoFilters = [];
        string composition = "";
        string cueChain = "";
        string graphics = "";

        if (cue)
        {
            cueChain = $"[{videoStream}]split[vmain][vcue];[vcue]{fps}," +
                       Invariant($"scale={options.CueDetection.Width}:{options.CueDetection.Height}") +
                       ":flags=area,format=rgb24[cue];";
            videoStream = "vmain";
        }

        if (compositor is not null)
        {
            Compositor.Geometry box = compositor.Initial;
            composition = $"[{videoStream}]{fps},split[va][vb];" +
                          Invariant($"[vb]scale={width}:{height}:flags=neighbor,drawbox=w=iw:h=ih:color=black:t=fill[bg];") +
                          $"[va]{Compositor.Scaler}=w='{box.Width}':h='{box.Height}':eval=frame:flags={flags}[vid];" +
                          $"[bg][vid]{Compositor.Position}=x='{box.X}':y='{box.Y}':eval=frame[comp];";
            (videoStream, graphics) = ("comp", Invariant($"[{(separateAudio ? 2 : 1)}:v:0]"));
            videoFilters.Add("overlay=eof_action=repeat");
        }
        else
        {
            videoFilters.AddRange(Fit(video.ScaleMode, width, height, $"({aspect})", flags));
        }

        string order = video.TopFieldFirst
            ? "tff"
            : "bff";
        videoFilters.Add($"setdar={aspect}");
        if (compositor is null) videoFilters.Add(fps);
        videoFilters.AddRange(video.Interlaced
            ? [$"setfield={order}", $"fieldorder={order}"]
            : ["setfield=prog"]);
        videoFilters.AddRange(NonBlank(video.ExtraFilters));

        string audioFilters = string.Join(',', NonBlank(options.Audio.ExtraFilters));

        return $"[{audioStream}]{(audioFilters.Length == 0 ? "anull" : audioFilters)}[aud];" +
               cueChain +
               composition +
               $"[{videoStream}]{graphics}{string.Join(',', videoFilters)}[outv]";
    }

    private static string[] Fit(ScaleMode mode, int boxWidth, int boxHeight, string boxAspect, string flags) => mode switch
    {
        ScaleMode.Letterbox =>
        [
            Invariant($"scale=w='trunc({boxWidth}*min(1,dar/{boxAspect})/2)*2'") +
            Invariant($":h='trunc({boxHeight}*min(1,{boxAspect}/dar)/2)*2':flags={flags}"),
            Invariant($"pad={boxWidth}:{boxHeight}:(ow-iw)/2:(oh-ih)/2:black"),
        ],
        ScaleMode.Stretch => [Invariant($"scale={boxWidth}:{boxHeight}:flags={flags}")],
        ScaleMode.Crop =>
        [
            Invariant($"scale=w='ceil({boxWidth}*max(1,dar/{boxAspect})/2)*2'") +
            Invariant($":h='ceil({boxHeight}*max(1,{boxAspect}/dar)/2)*2':flags={flags}"),
            Invariant($"crop={boxWidth}:{boxHeight}"),
        ],
        _ => throw new InvalidOperationException($"Unsupported scale mode {mode}."),
    };

    private static string Invariant(IFormattable value) => value.ToString(null, CultureInfo.InvariantCulture);

    private static IEnumerable<string> NonBlank(IEnumerable<string> values) =>
        values.Where(value => !string.IsNullOrWhiteSpace(value));

    private static string StreamSpecifier(int inputIndex, InputOptions input, char type) => input.Program is { } program
        ? Invariant($"{inputIndex}:p:{program}:{type}:0")
        : Invariant($"{inputIndex}:{type}:0");
}
