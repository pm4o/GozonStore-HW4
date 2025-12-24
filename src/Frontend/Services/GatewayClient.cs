using System.Text.Json;

namespace Frontend.Services;

public sealed class GatewayClient
{
    private readonly HttpClient _http;

    public GatewayClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<bool> CreateAccount(long userId, CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "api/payments/accounts");
        req.Headers.Add("X-User-Id", userId.ToString());
        using var res = await _http.SendAsync(req, cancellationToken);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> TopUp(long userId, long amount, CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "api/payments/accounts/topup");
        req.Headers.Add("X-User-Id", userId.ToString());
        req.Content = JsonContent.Create(new { amount });
        using var res = await _http.SendAsync(req, cancellationToken);
        return res.IsSuccessStatusCode;
    }

    public async Task<long?> GetBalance(long userId, CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "api/payments/accounts/balance");
        req.Headers.Add("X-User-Id", userId.ToString());
        using var res = await _http.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode)
            return null;

        var json = await res.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("balance", out var bal))
            return null;
        return bal.GetInt64();
    }

    public async Task<Guid?> CreateOrder(long userId, long amount, string description, CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "api/orders/orders");
        req.Headers.Add("X-User-Id", userId.ToString());
        req.Content = JsonContent.Create(new { amount, description });
        using var res = await _http.SendAsync(req, cancellationToken);
        if (!res.IsSuccessStatusCode)
            return null;

        var json = await res.Content.ReadAsStringAsync(cancellationToken);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("id", out var id))
            return null;
        return id.GetGuid();
    }

    public async Task<string> ListOrdersRaw(long userId, CancellationToken cancellationToken)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "api/orders/orders");
        req.Headers.Add("X-User-Id", userId.ToString());
        using var res = await _http.SendAsync(req, cancellationToken);
        return await res.Content.ReadAsStringAsync(cancellationToken);
    }
}
