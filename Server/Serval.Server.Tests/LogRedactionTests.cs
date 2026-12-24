using Microsoft.Extensions.Logging;
using Serval.Server.Ingest;

namespace Serval.Server.Tests;

/// <summary>ffmpeg quotes a camera's whole URL when it cannot open it; the log must not.</summary>
public class LogRedactionTests
{
    [Theory]
    [InlineData(
        "Error opening input file rtsp://admin:hunter2@192.0.2.10:554/h264Preview_01_sub.",
        "Error opening input file rtsp://***@192.0.2.10:554/h264Preview_01_sub.")]
    // Unescaped delimiters in the password: against the RFC, common in the wild.
    [InlineData("rtsp://admin:hunter2@x@192.0.2.10/main", "rtsp://***@192.0.2.10/main")]
    [InlineData("rtsp://admin:a/hunter2?#@192.0.2.10/main", "rtsp://***@192.0.2.10/main")]
    [InlineData(
        "from rtsp://a:hunter2@192.0.2.1/x to rtsp://b:hunter2@192.0.2.2/y",
        "from rtsp://***@192.0.2.1/x to rtsp://***@192.0.2.2/y")]
    [InlineData(
        "http://192.0.2.10/flv?app=bcs&user=admin&password=hunter2&stream=0: 404",
        "http://192.0.2.10/flv?app=bcs&user=admin&password=***&stream=0: 404")]
    [InlineData("http://192.0.2.10/flv?Password=x@hunter2", "http://192.0.2.10/flv?Password=***")]
    public void Credentials_are_hidden(string line, string expected) =>
        Assert.Equal(expected, LogRedaction.HideCredentials(line));

    [Theory]
    [InlineData("[tcp @ 0x5d1f6c0] Connection to tcp://192.0.2.10:554?timeout=5 failed: No route to host")]
    [InlineData("Error opening input file rtsp://192.0.2.10:554/main.")]
    [InlineData("[mp4 @ 0x564b15980600] pts has no value")]
    [InlineData("")]
    public void Everything_else_is_left_alone(string line) =>
        Assert.Equal(line, LogRedaction.HideCredentials(line));

    /// <summary>A shell stands in for ffmpeg: what matters is the path from stderr to the log.</summary>
    [Fact]
    public async Task A_running_ffmpeg_cannot_log_a_password()
    {
        var logger = new CapturingLogger();

        await FfmpegRunner.RunAsync(
            "/bin/sh",
            ["-c", "echo 'Error opening input file rtsp://admin:hunter2@192.0.2.10/main.' >&2; sleep 0.5"],
            Path.GetTempPath(), "front", "test", logger, [], TestContext.Current.CancellationToken);

        Assert.Contains(logger.Lines, l => l.Contains("rtsp://***@192.0.2.10/main", StringComparison.Ordinal));
        Assert.DoesNotContain(logger.Lines, l => l.Contains("hunter2", StringComparison.Ordinal));
    }

    private sealed class CapturingLogger : ILogger
    {
        private readonly List<string> _lines = [];

        public IReadOnlyList<string> Lines
        {
            get { lock (_lines) { return [.. _lines]; } }
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (_lines)
            {
                _lines.Add(formatter(state, exception));
            }
        }
    }
}
