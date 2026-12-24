using Compositional.Core;
using Compositional.Scenarios.Museum.Infrastructure;

namespace Compositional.Scenarios.Museum;

public sealed partial class MuseumScenarios(MuseumStore store, Services services)
{
    private static Offer Quote(Visit visit, int seats, int discount, int fee)
        => new(visit, seats, decimal.Round(visit.Price * (100 - discount) / 100 + fee, 2));

    private Expression<Offer> OfferGraph(Expression<Request> input)
        => input.ThenAsync(store.ReadVisit)
            .Join(input.ThenAsync(store.ReadQuota), input.ThenAsync(services.Discount), input.ThenAsync(services.Fee))
            .Then(Quote);

    public Computation<Request, Offer> OfferPlan() => Expression.Variable<Request>().Build(OfferGraph);

    public Computation<Request, Receipt> PurchasePlan() => Expression.Variable<Request>().Build(input =>
        OfferGraph(input)
            .ThenAsync(store.Reserve)
            .ThenAsync(services.Charge)
            .If(payment => payment.Approved)
                .Then(payment => new Receipt(payment.Order, "paid"))
                .Else(payment => new Receipt(payment.Order, "declined"))
            .ThenAsync(store.Finish));

    public async Task<Offer> ManualOffer(Request request, CancellationToken ct)
    {
        var visit = store.ReadVisit(request, ct);
        var seats = store.ReadQuota(request, ct);
        var discount = services.Discount(request, ct);
        var fee = services.Fee(request, ct);
        await Task.WhenAll(visit, seats, discount, fee);
        return Quote(await visit, await seats, await discount, await fee);
    }

    public static Computation<decimal[], (Sales Sales, Funds Distribution)> Analytics()
        => Expression.Variable<decimal[]>().Build(prices =>
        {
            var gross = prices.Map(price => new Sales(price, price))
                .FoldAssociative((a, b) => new Sales(a.Gross + b.Gross, Math.Max(a.Peak, b.Peak)));
            var funds = prices.FlatMap(price =>
            {
                var restoration = decimal.Round(price * 0.15m, 2);
                return new[] { new Funds(restoration, 0), new Funds(0, price - restoration) };
            }).FoldAssociative((a, b) => new Funds(a.Restoration + b.Restoration, a.Operations + b.Operations));
            return gross.Join(funds);
        });
}
