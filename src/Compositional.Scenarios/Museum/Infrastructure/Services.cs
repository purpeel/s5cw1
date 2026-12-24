using System.Net.Http.Json;

namespace Compositional.Scenarios.Museum.Infrastructure;

public sealed class Services(HttpClient payments, HttpClient loyalty)
{
    public async Task<Entry[]> Payments(Period period, CancellationToken ct)
    {
        string from = Uri.EscapeDataString(period.From.ToString("O"));
        string to = Uri.EscapeDataString(period.To.ToString("O"));
        return await payments.GetFromJsonAsync<Entry[]>($"payments?from={from}&to={to}&historical=true", ct)
            ?? throw new InvalidDataException("Пустой ответ платёжного сервиса.");
    }

    public Task<int> Discount(Request request, CancellationToken ct)
        => loyalty.GetFromJsonAsync<int>($"discount/{request.Visitor}", ct);

    public Task<int> Fee(Request _, CancellationToken ct)
        => payments.GetFromJsonAsync<int>("fee", ct);

    public async Task<Payment> Charge(Order order, CancellationToken ct)
    {
        using var response = await payments.PostAsJsonAsync("charge", new
        {
            orderId = order.Id, order.Offer.Amount, order.Offer.Visit.Request.Decline
        }, ct);
        response.EnsureSuccessStatusCode();
        bool? approved = await response.Content.ReadFromJsonAsync<bool?>(ct);
        return new(order, approved ?? throw new InvalidDataException("Нет ответа об оплате."));
    }
}
