using Compositional.Core.Execution;
using Compositional.Core;
using Compositional.Core.Nodes;

var computation = Expression<int>
    .Value(5)
    .Then(x => x * 5)
    .Every(
        x => x * 2,
        x => x.ToString()
    );

Console.WriteLine(computation.Eval());

var a = new ValueNode<int>(5);

var b = new ThenNode<int, int>(a, x => x * 2);
var c = new ThenNode<int, string>(a, x => x.ToString());

var d = new JoinNode<int, string>(b, c);

Console.WriteLine(new SequentialExecutor().Execute(d));

var userId = Expression<int>.Value(42);
var user = userId.ThenAsync((id, ct) => QueryAsync($"user-{id}", ct));
var orders = userId.ThenAsync((id, ct) => QueryAsync(new[] { 10m, 25m }, ct))
    .Then(prices => prices.Sum());
var balance = userId.ThenAsync((id, ct) => QueryAsync(90m, ct));

var report = user.Join(orders).Join(balance).Then(data =>
{
    var ((name, total), amount) = data;
    return $"{name}: orders = {total}, balance = {amount}";
});

await ShowReport(new SequentialExecutor());
await ShowReport(new ParallelExecutor(maxParallelism: 3));

async Task ShowReport(IExecutor executor)
{
    var timer = System.Diagnostics.Stopwatch.StartNew();
    var result = await report.EvalAsync(executor);
    Console.WriteLine($"{executor.GetType().Name} ({timer.ElapsedMilliseconds} ms): {result}");
}

// Simulate I/O without requiring a database.
static async Task<T> QueryAsync<T>(T result, CancellationToken ct)
{
    await Task.Delay(200, ct);
    return result;
}
