using System.Net;
using Serval.Server.Ingest;

namespace Serval.Server.Tests;

/// <summary>
/// Telling go2rtc's two kinds of 400 apart. Started from an inline config it has no file to save
/// to, so it applies a change and then answers 400 for the failed save.
/// </summary>
public class Go2RtcClientTests
{
    private static Go2RtcClient Answering(HttpStatusCode status, string body) =>
        new(new HttpClient(new StubHandler(status, body)) { BaseAddress = new Uri("http://go2rtc.test/") });

    [Fact]
    public async Task A_change_that_only_failed_to_save_counts_as_made()
    {
        // http.Error in Go ends the body with a newline.
        Go2RtcClient client = Answering(HttpStatusCode.BadRequest, "config file disabled\n");

        await client.PutStreamAsync("front", ["rtsp://cam/front"], CancellationToken.None);
        await client.DeleteStreamAsync("front", CancellationToken.None);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "streams: unsupported scheme: nope://cam\n")]
    [InlineData(HttpStatusCode.BadRequest, "")]
    [InlineData(HttpStatusCode.InternalServerError, "config file disabled\n")]
    public async Task Any_other_failure_is_still_one(HttpStatusCode status, string body)
    {
        Go2RtcClient client = Answering(status, body);

        var put = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.PutStreamAsync("front", ["nope://cam"], CancellationToken.None));
        await Assert.ThrowsAsync<HttpRequestException>(
            () => client.DeleteStreamAsync("front", CancellationToken.None));

        Assert.Equal(status, put.StatusCode);
    }

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
    }
}
