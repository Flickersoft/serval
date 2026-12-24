using Microsoft.Extensions.Logging;
using Serval.Server.Ingest;

namespace Serval.Server.Tests;

/// <summary>
/// Which ffmpeg stderr lines are routine. The quieted lines are verbatim from record sessions,
/// where they arrive once per camera per segment.
/// </summary>
public class FfmpegStderrLevelTests
{
    [Theory]
    [InlineData("[mp4 @ 0x55d3ce36e440] Packet duration: -681 / dts: 365506513 is out of range")]
    [InlineData("[mp4 @ 0x564b15980600] Packet duration: -62 / dts: 350334496 is out of range")]
    [InlineData("[mp4 @ 0x564b15980600] pts has no value")]
    public void MuxerTimestampRepairIsDebug(string line) =>
        Assert.Equal(LogLevel.Debug, FfmpegRunner.StderrLevel(line));

    [Theory]
    [InlineData("[rtsp @ 0x5d1f6c0] CSeq 5 expected, 4 received.")]
    [InlineData("[vist#0:0/h264 @ 0x7f2c] corrupt decoded frame")]
    [InlineData("Error opening input files: No route to host")]
    // A forward jump past INT_MAX is a real discontinuity, not boundary jitter.
    [InlineData("[mp4 @ 0x55d3ce36e440] Packet duration: 2147483648 / dts: 365506513 is out of range")]
    // The same text from another muxer has not been seen to be harmless.
    [InlineData("[matroska @ 0x55d3ce36e440] Packet duration: -681 / dts: 365506513 is out of range")]
    public void EverythingElseStaysAWarning(string line) =>
        Assert.Equal(LogLevel.Warning, FfmpegRunner.StderrLevel(line));
}
