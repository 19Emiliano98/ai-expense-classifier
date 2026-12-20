using System.Net;
using System.Text;

namespace ExpenseClassifier.Web.Tests.Api;

internal sealed class StubHttpMessageHandler(HttpStatusCode statusCode, string content, string mediaType = "application/json")
    : HttpMessageHandler
{
    public HttpRequestMessage? Request { get; private set; }

    public string? RequestBody { get; private set; }

    public Action<HttpResponseMessage>? ConfigureResponse { get; init; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Request = request;
        RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

        var response = new HttpResponseMessage(statusCode) { Content = new StringContent(content, Encoding.UTF8, mediaType) };
        ConfigureResponse?.Invoke(response);
        return response;
    }
}
