using Compositional.Core.Execution;
using Compositional.Demo.Commands;
using Compositional.Demo.Diagnostics;
using Compositional.Demo.Museum;
using Compositional.Demo.Museum.Infrastructure;
using Npgsql;

if (args.Length == 0 || args is ["examples"])
{
    await Examples.RunAsync();
    return 0;
}

int iterations = 10;
bool sequentialPurchase = args is ["demo", "sequential"];
if (args is not (["demo"] or ["demo", "sequential"] or ["bench"] or ["bench", _]) ||
    args is ["bench", var count] && (!int.TryParse(count, out iterations) || iterations < 1))
{
    Console.Error.WriteLine("Usage: examples | demo [sequential] | bench [iterations]");
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
var ct = stop.Token;
Directory.CreateDirectory("artifacts");
await using var museum = Database("museum", 55431);
await using var booking = Database("booking", 55432);
using var payments = Client("PAYMENTS_URL", 58081);
using var loyalty = Client("LOYALTY_URL", 58082);
var store = new MuseumStore(museum, booking);
var scenarios = new Scenarios(store, new Services(payments, loyalty));

try
{
    if (args[0] == "bench")
    {
        await new Benchmarks(iterations, ct).Run(scenarios, store);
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

static NpgsqlDataSource Database(string name, int port) => NpgsqlDataSource.Create(
    Environment.GetEnvironmentVariable(name.ToUpperInvariant() + "_DB") ??
    $"Host=127.0.0.1;Port={port};Database={name};Username=postgres;Password=demo");

static HttpClient Client(string key, int port) => new()
{
    BaseAddress = new Uri(Environment.GetEnvironmentVariable(key) ?? $"http://127.0.0.1:{port}/"),
    Timeout = TimeSpan.FromSeconds(10)
};
