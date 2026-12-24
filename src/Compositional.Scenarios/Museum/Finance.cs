using Compositional.Core;

namespace Compositional.Scenarios.Museum;

public readonly record struct Period(DateTimeOffset From, DateTimeOffset To)
{
    public static Period LastDays(int days)
    {
        var end = DateTimeOffset.UtcNow;
        return new(end.AddDays(-days), end);
    }
}

public readonly record struct Entry(Guid Id, decimal Amount, bool Approved, DateTimeOffset? RefundedAt = null);

public readonly record struct Report(int Paid, int Declined, int Mismatches, decimal Gross, decimal Refunds, decimal Fees)
{
    public decimal Net => Gross - Refunds - Fees;

    public static Report Sum(Report a, Report b) => new(
        a.Paid + b.Paid, a.Declined + b.Declined, a.Mismatches + b.Mismatches,
        a.Gross + b.Gross, a.Refunds + b.Refunds, a.Fees + b.Fees);
}

public sealed partial class MuseumScenarios
{
    public Computation<Period, Report> Finance() => Expression.Variable<Period>().Build(period =>
    {
        var tickets = period.ThenAsync(store.Tickets).Then(Index);
        var orders = period.ThenAsync(store.Orders).Then(Index);
        var payments = period.ThenAsync(services.Payments).Then(Index);
        return tickets.Join(orders, payments)
            .Then(Match)
            .Map(Reconcile)
            .FoldAssociative(Report.Sum);
    });

    private static Dictionary<Guid, Entry> Index(Entry[] records) => records.ToDictionary(x => x.Id);
    private readonly record struct Row(Entry? Ticket, Entry? Order, Entry? Charge);

    private static Row[] Match(Dictionary<Guid, Entry> tickets, Dictionary<Guid, Entry> orders,
        Dictionary<Guid, Entry> payments)
    {
        var ids = new HashSet<Guid>(orders.Keys);
        ids.UnionWith(tickets.Keys);
        ids.UnionWith(payments.Keys);
        if (ids.Count == 0)
            throw new InvalidOperationException("Нет данных за период. Запустите seeder или увеличьте период.");

        static Entry? Find(Dictionary<Guid, Entry> source, Guid id) =>
            source.TryGetValue(id, out var item) ? item : null;
        return ids.Select(id => new Row(Find(tickets, id), Find(orders, id), Find(payments, id))).ToArray();
    }

    // Declined attempts have no ticket. The provider keeps its fee on refunds.
    private static Report Reconcile(Row row)
    {
        bool matches = row.Order is { } order && row.Charge is { } charge &&
            order.Amount == charge.Amount && order.Approved == charge.Approved &&
            (order.Approved ? row.Ticket?.Amount == order.Amount : row.Ticket is null);
        int mismatch = matches ? 0 : 1;
        if (row.Charge is not { Approved: true } sale)
            return new(0, row.Charge is null ? 0 : 1, mismatch, 0, 0, 0);

        var fee = decimal.Round(sale.Amount * 0.025m, 2, MidpointRounding.AwayFromZero);
        return new(1, 0, mismatch, sale.Amount, sale.RefundedAt is null ? 0 : sale.Amount, fee);
    }
}
