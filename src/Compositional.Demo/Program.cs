using Compositional.Scenarios;
using Compositional.Scenarios.Commands;
using Compositional.Core.Execution;
using Compositional.Demo.Commands;
using Compositional.Scenarios.Diagnostics;
using Compositional.Scenarios.Museum;
using Compositional.Scenarios.Museum.Infrastructure;
using Npgsql;

if (args.Length == 0 || args is ["examples"])
{
    await Examples.RunAsync();
    return 0;
}

int iterations = 10;
bool sequentialPurchase = args is ["demo", "sequential"];
if (args is not (["finance"] or ["demo"] or ["demo", "sequential"] or ["bench"] or ["bench", _] or ["sweep"] or ["sweep", _]) ||
    args is ["bench" or "sweep", var count] && (!int.TryParse(count, out iterations) || iterations < 1))
{
    Console.Error.WriteLine("Usage: examples | finance | demo [sequential] | bench [iterations] | sweep [iterations]");
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var ct = stop.Token;
Directory.CreateDirectory("artifacts");
await using var stand = new Stand();
var scenarios = stand.Scenarios;
var store = stand.Store;

try
{
    if (args[0] == "finance")
    {
        var trace = new TraceExecutor(runner => new ParallelExecutor(4, runner: runner), "artifacts/finance");
        Console.WriteLine(await scenarios.Finance().EvalAsync(Period.LastDays(90), trace, ct));
        return 0;
    }
    if (args[0] is "bench" or "sweep")
    {
        var results = await new Benchmarks(iterations, ct).Run(stand, sweep: args[0] == "sweep");
        foreach (var result in results) Console.WriteLine(result);
        Benchmarks.Export(results, "artifacts/samples.csv");
        Console.WriteLine("artifacts/samples.csv");
        return 0;
    }

    var request = Request.Sample;
    var plan = scenarios.OfferPlan();
    var reference = await scenarios.ManualOffer(request, ct);
    Console.WriteLine($"{reference.Visit.Visitor} · {reference.Visit.Title} · {reference.Amount:F2} ₽ · мест: {reference.Seats}");
    foreach (var trace in new[]
    {
        new TraceExecutor(runner => new SequentialExecutor(runner: runner), "artifacts/sequential"),
        new TraceExecutor(runner => new ParallelExecutor(4, runner: runner), "artifacts/parallel")
    })
    {
        var result = await plan.EvalAsync(request, trace, ct);
        if (result != reference) throw new InvalidOperationException("Разные результаты расчёта цены.");
    }

    var purchase = scenarios.PurchasePlan();
    foreach (bool decline in new[] { true, false })
    {
        string status = decline ? "declined" : "paid";
        var trace = sequentialPurchase
            ? new TraceExecutor(runner => new SequentialExecutor(runner: runner), $"artifacts/{status}-sequential")
            : new TraceExecutor(runner => new ParallelExecutor(4, runner: runner), $"artifacts/{status}");
        var receipt = await purchase.EvalAsync(request with { Decline = decline }, trace, ct);
        int seats = await store.ReadQuota(request, ct);
        Console.WriteLine($"Заказ {receipt.Order.Id} · {receipt.Status} · мест: {seats}");
        if (receipt.Status != status || seats != reference.Seats - (decline ? 0 : 1))
            throw new InvalidOperationException("Ошибка статуса или квоты.");
    }
    Console.WriteLine("Графы и временные диаграммы: artifacts/*.dot, artifacts/*.svg");
    return 0;
}
catch (OperationCanceledException) when (ct.IsCancellationRequested)
{
    return 130;
}
catch (Exception ex) when (ex is NpgsqlException or HttpRequestException or InvalidOperationException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}
