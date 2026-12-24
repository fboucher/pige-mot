using System.Net;
using PigeMot.Web;
using PigeMot.Web.Data;

namespace PigeMot.Tests;

public class StartupDataTests
{
    private class Handler(HttpStatusCode status, string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(content) });
    }

    private static DataApiClient Create(HttpStatusCode status, string content) =>
        new(new HttpClient(new Handler(status, content)) { BaseAddress = new Uri("http://data:5000/api/") });

    [Fact]
    public async Task An_empty_database_has_no_admin() =>
        Assert.False(await StartupData.AdminExistsAsync(Create(HttpStatusCode.OK, """{"value":[]}""")));

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "")]
    [InlineData(HttpStatusCode.BadRequest, "")]
    [InlineData(HttpStatusCode.OK, "<html></html>")]
    public async Task Another_service_at_the_address_is_not_an_empty_database(HttpStatusCode status, string content)
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => StartupData.AdminExistsAsync(Create(status, content)));

        Assert.Contains("http://data:5000/api/", error.Message);
    }
}
