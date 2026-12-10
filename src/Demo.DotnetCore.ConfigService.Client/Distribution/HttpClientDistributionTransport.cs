using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Demo.DotnetCore.ConfigService.Client;

internal sealed class HttpClientDistributionTransport : IDistributionTransport
{
    private readonly HttpClient _httpClient;

    internal HttpClientDistributionTransport(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        if (httpClient.Timeout != Timeout.InfiniteTimeSpan)
        {
            throw new ArgumentException(
                "The Client transport requires package-owned timeout tokens.",
                nameof(httpClient));
        }

        _httpClient = httpClient;
    }

    public async Task<DistributionHttpResponse> ResolveAsync(
        Uri endpoint,
        DistributionResolveRequest request,
        CancellationToken cancellationToken)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(request);
        using var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = content
        };
        using HttpResponseMessage response = await _httpClient.SendAsync(
            message,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.OK)
        {
            return new DistributionHttpResponse(
                response.StatusCode,
                await response.Content.ReadAsByteArrayAsync(cancellationToken));
        }

        return new DistributionHttpResponse(
            response.StatusCode,
            ReadOnlyMemory<byte>.Empty,
            await TryReadProblemAsync(response, cancellationToken));
    }

    // 非 200 的回應本文只當成 Central 的 Problem Details 讀取，且只有通過驗證的 code 與 trace id
    // 會離開這個配接器；讀取失敗時，結果就只有 HTTP 狀態。
    private static async Task<CentralProblemReference?> TryReadProblemAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(
                response.Content.Headers.ContentType?.MediaType,
                CentralProblemReference.MediaType,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        try
        {
            byte[] body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            return CentralProblemReference.Read(body);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return null;
        }
    }
}
