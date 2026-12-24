using System.Diagnostics;
using Compositional.Core.Execution;
using Compositional.Scenarios.Museum;

namespace Compositional.Scenarios.Commands;

public record Measurement(string Scenario, string Mode, double Median, double P95, double Speedup, double[] Samples)
{
    public override string ToString() =>
        $"{Scenario,-16} {Mode,-14} median {Median,8:F2} ms   p95 {P95,8:F2} ms   {Speedup:F2}x";
}

public sealed class Benchmarks(int iterations, CancellationToken ct, IProgress<string>? progress = null)
{
    public async Task<List<Measurement>> Run(Stand stand, string scenario = "all", int degree = 4,
        int days = 90, int limit = int.MaxValue, bool sweep = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(iterations);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(degree);
        var results = new List<Measurement>();
        var scenarios = stand.Scenarios;
        var request = Request.Sample with { Decline = true };

        if (scenario is "all" or "offer" or "purchase")
        {
            var expected = await scenarios.ManualOffer(request, ct);
            if (scenario is "all" or "offer")
            {
                var plan = scenarios.OfferPlan();
                var modes = GraphModes<Offer>(executor => plan.EvalAsync(request, executor, ct), degree);
                modes.Add(("WhenAll", () => scenarios.ManualOffer(request, ct)));
                results.AddRange(await Compare("offer", expected, modes));
            }
            if (scenario is "all" or "purchase")
            {
                var purchase = scenarios.PurchasePlan();
                async Task<(Offer, string)> Buy(IExecutor executor)
                {
                    var receipt = await purchase.EvalAsync(request, executor, ct);
                    return (receipt.Order.Offer, receipt.Status);
                }
                results.AddRange(await Compare("purchase", (expected, "declined"), GraphModes<(Offer, string)>(Buy, degree)));
                if (await stand.Store.ReadQuota(request, ct) != expected.Seats)
                    throw new InvalidOperationException("Квота изменилась после отказа.");
            }
        }
        if (scenario is "all" or "analytics")
        {
            var source = await stand.Store.TicketPrices(ct, limit);
            var plan = MuseumScenarios.Analytics();
            int[] sizes = sweep ? [.. new[] { 1000, 10000, 100000, source.Length }.Where(n => n <= source.Length).Distinct()] : [source.Length];
            foreach (int size in sizes)
            {
                var prices = source[..size];
                var gross = prices.Sum();
                var fund = prices.Sum(p => decimal.Round(p * 0.15m, 2));
                var expected = (new Sales(gross, prices.Max()), new Funds(fund, gross - fund));
                var modes = DataModes<(Sales, Funds)>(e => plan.EvalAsync(prices, e, ct), degree, sweep);
                results.AddRange(await Compare(sweep ? $"cpu-{size}" : "analytics", expected, modes));
            }
        }
        if (scenario is "finance" or "all")
        {
            var period = Period.LastDays(days);
            var plan = scenarios.Finance();
            if (scenario == "finance" || await stand.Store.HasHistory(period, ct))
            {
                var expected = await plan.EvalAsync(period, ct);
                results.AddRange(await Compare("finance", expected,
                    DataModes<Report>(e => plan.EvalAsync(period, e, ct), degree, sweep)));
            }
        }
        return results;
    }

    private static IEnumerable<int> Degrees(int max) =>
        new[] { 1, 2, 4, 8, 16, 32, max }.Where(x => x <= max).Distinct();

    private static List<(string, Func<Task<T>>)> GraphModes<T>(Func<IExecutor, Task<T>> run, int degree)
    {
        List<(string, Func<Task<T>>)> modes = [("sequential", () => run(new SequentialExecutor()))];
        foreach (int d in Degrees(degree))
            modes.Add(($"graph-{d}", () => run(new ParallelExecutor(d))));
        return modes;
    }

    private static List<(string, Func<Task<T>>)> DataModes<T>(Func<IExecutor, Task<T>> run, int degree, bool sweep)
    {
        List<(string, Func<Task<T>>)> modes = [("sequential", () => run(new SequentialExecutor()))];
        foreach (int d in sweep ? Degrees(degree) : new[] { degree })
        {
            var serial = new SequentialCollectionOperations();
            var parallel = new ParallelCollectionOperations(d);
            modes.Add(($"graph-{d}", () => run(new ParallelExecutor(d, serial))));
            modes.Add(($"collections-{d}", () => run(new SequentialExecutor(parallel))));
            modes.Add(($"both-{d}", () => run(new ParallelExecutor(d, parallel))));
        }
        return modes;
    }

    private async Task<List<Measurement>> Compare<T>(string scenario, T expected, List<(string, Func<Task<T>>)> cases)
    {
        var samples = cases.Select(_ => new double[iterations]).ToArray();
        for (int round = 0; round <= iterations; round++)
        {
            progress?.Report($"{scenario} · {round}/{iterations}");
            for (int j = 0; j < cases.Count; j++)
            {
                int i = (round + j) % cases.Count;
                var (mode, run) = cases[i];
                ct.ThrowIfCancellationRequested();
                long start = Stopwatch.GetTimestamp();
                var result = await run();
                double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                if (!EqualityComparer<T>.Default.Equals(expected, result))
                    throw new InvalidOperationException($"{scenario}/{mode}: {result} != {expected}");
                if (round > 0) samples[i][round - 1] = elapsed;
            }
        }
        var results = new List<Measurement>();
        for (int i = 0; i < cases.Count; i++)
        {
            var xs = samples[i].Order().ToArray();
            double median = (xs[(iterations - 1) / 2] + xs[iterations / 2]) / 2;
            double p95 = xs[(int)Math.Ceiling(iterations * 0.95) - 1];
            results.Add(new(scenario, cases[i].Item1, median, p95, i == 0 ? 1 : results[0].Median / median, samples[i]));
        }
        return results;
    }

    public static void Export(IEnumerable<Measurement> results, string path)
    {
        using var csv = new StreamWriter(path);
        csv.WriteLine("scenario,mode,iteration,elapsed_ms");
        foreach (var row in results)
            for (int i = 0; i < row.Samples.Length; i++)
                csv.WriteLine(FormattableString.Invariant($"{row.Scenario},{row.Mode},{i + 1},{row.Samples[i]:F6}"));
    }
}
