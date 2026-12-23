using System.Diagnostics;
using Compositional.Core.Execution;
using Compositional.Demo.Museum;
using Compositional.Demo.Museum.Infrastructure;

namespace Compositional.Demo.Commands;

internal sealed class Benchmarks(int iterations, CancellationToken ct)
{
    public async Task Run(Scenarios scenarios, MuseumStore store)
    {
        using var csv = new StreamWriter("artifacts/samples.csv");
        csv.WriteLine("scenario,mode,iteration,elapsed_ms");
        var request = Request.Sample with { Decline = true };
        var offer = scenarios.OfferPlan();
        var expected = await scenarios.ManualOffer(request, ct);
        await Compare<Offer>(csv, "offer", expected, [
            ("sequential", () => offer.EvalAsync(request, new SequentialExecutor(), ct)),
            ("graph-2", () => offer.EvalAsync(request, new ParallelExecutor(2), ct)),
            ("graph-4", () => offer.EvalAsync(request, new ParallelExecutor(4), ct)),
            ("WhenAll", () => scenarios.ManualOffer(request, ct))
        ]);

        // A deterministic decline measures the write path without consuming the quota.
        var purchase = scenarios.PurchasePlan();
        async Task<(Offer, string)> Buy(IExecutor executor)
        {
            var receipt = await purchase.EvalAsync(request, executor, ct);
            return (receipt.Order.Offer, receipt.Status);
        }
        await Compare<(Offer, string)>(csv, "purchase", (expected, "declined"), [
            ("sequential", () => Buy(new SequentialExecutor())),
            ("graph-4", () => Buy(new ParallelExecutor(4)))
        ]);
        if (await store.ReadQuota(request, ct) != expected.Seats)
            throw new InvalidOperationException("Квота изменилась после отказа.");

        var prices = await store.TicketPrices(ct);
        int degree = Math.Min(4, Math.Max(2, Environment.ProcessorCount));
        Console.WriteLine($"Tickets: {prices.Length}, processors: {Environment.ProcessorCount}, collection degree: {degree}");
        var analytics = Scenarios.Analytics();
        var gross = prices.Sum();
        var fund = prices.Sum(p => decimal.Round(p * 0.15m, 2));
        var reference = (new Sales(gross, prices.Max()), new Funds(fund, gross - fund));
        var seq = new SequentialCollectionOperations();
        var par = new ParallelCollectionOperations(degree);
        await Compare<(Sales, Funds)>(csv, "analytics", reference, [
            ("sequential", () => analytics.EvalAsync(prices, new SequentialExecutor(seq), ct)),
            ("graph", () => analytics.EvalAsync(prices, new ParallelExecutor(2, seq), ct)),
            ("collections", () => analytics.EvalAsync(prices, new SequentialExecutor(par), ct)),
            ("both", () => analytics.EvalAsync(prices, new ParallelExecutor(2, par), ct))
        ]);
    }

    private async Task Compare<T>(StreamWriter csv, string scenario, T expected,
        (string Mode, Func<Task<T>> Run)[] cases)
    {
        var samples = cases.Select(_ => new List<double>()).ToArray();
        // Round zero warms up each implementation. Rotate the starting mode each round.
        for (int round = 0; round <= iterations; round++)
        for (int j = 0; j < cases.Length; j++)
        {
            int i = (round + j) % cases.Length;
            var (mode, run) = cases[i];
            ct.ThrowIfCancellationRequested();
            long start = Stopwatch.GetTimestamp();
            var result = await run();
            var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (!EqualityComparer<T>.Default.Equals(expected, result))
                throw new InvalidOperationException($"{scenario}/{mode}: {result} != {expected}");
            if (round == 0) continue;
            samples[i].Add(elapsed);
            csv.WriteLine(FormattableString.Invariant($"{scenario},{mode},{round},{elapsed:F6}"));
        }
        double baseline = 0;
        for (int i = 0; i < cases.Length; i++)
        {
            var xs = samples[i];
            xs.Sort();
            double median = (xs[(iterations - 1) / 2] + xs[iterations / 2]) / 2;
            if (i == 0) baseline = median;
            double p95 = xs[(int)Math.Ceiling(iterations * 0.95) - 1];
            Console.WriteLine($"{scenario,-12} {cases[i].Mode,-12} median {median,8:F2} ms   p95 {p95,8:F2} ms   {baseline / median:F2}x");
        }
    }
}
