using System.Net.Http.Json;

namespace Compositional.Demo.Museum.Infrastructure;

internal sealed class Services(HttpClient payments, HttpClient loyalty)
{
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
