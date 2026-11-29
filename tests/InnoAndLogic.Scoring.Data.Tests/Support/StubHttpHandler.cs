using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InnoAndLogic.Scoring.Data.Tests.Support;

/// <summary>Answers HTTP requests from canned responses keyed by a URL fragment; records every request URL.</summary>
internal sealed class StubHttpHandler : HttpMessageHandler {
    private readonly List<CannedResponse> _responses = new();

    /// <summary>The request URLs, in order.</summary>
    internal List<string> RequestedUrls { get; } = new();

    internal StubHttpHandler Respond(string urlFragment, HttpStatusCode status, string body) {
        _responses.Add(new CannedResponse(urlFragment, status, body, null));
        return this;
    }

    internal StubHttpHandler Throw(string urlFragment, Exception error) {
        _responses.Add(new CannedResponse(urlFragment, HttpStatusCode.OK, "", error));
        return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
        cancellationToken.ThrowIfCancellationRequested();
        string url = request.RequestUri!.ToString();
        RequestedUrls.Add(url);
        foreach (CannedResponse response in _responses) {
            if (!url.Contains(response.UrlFragment, StringComparison.Ordinal))
                continue;
            if (response.Error is not null)
                throw response.Error;
            return Task.FromResult(new HttpResponseMessage(response.Status) {
                Content = new StringContent(response.Body, Encoding.UTF8, "application/json"),
            });
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") });
    }

    /// <summary>One canned answer.</summary>
    /// <param name="UrlFragment">A request whose URL contains this gets the answer.</param>
    /// <param name="Status">The HTTP status returned.</param>
    /// <param name="Body">The response body.</param>
    /// <param name="Error">When set, thrown instead of answering.</param>
    private sealed record CannedResponse(string UrlFragment, HttpStatusCode Status, string Body, Exception? Error);
}
