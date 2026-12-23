using Compositional.Core.Graph;

namespace Compositional.Core.Execution;

public class ParallelExecutor : IExecutor
{
    public int MaxParallelism { get; }
    private readonly INodeRunner _runner;

    public ICollectionOperations Collections { get; }

    public ParallelExecutor(ICollectionOperations? collections = null, INodeRunner? runner = null)
        : this(Environment.ProcessorCount, collections, runner) { }

    public ParallelExecutor(int maxParallelism, ICollectionOperations? collections = null, INodeRunner? runner = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxParallelism);
        MaxParallelism = maxParallelism;
        _runner = runner ?? NodeRunner.Default;
        Collections = collections ?? new ParallelCollectionOperations(maxParallelism);
    }

    public T Execute<T>(ExecutionPlan<T> plan, EvaluationContext context)
        => ExecuteAsync(plan, context, default).GetAwaiter().GetResult();

    public async Task<T> ExecuteAsync<T>(ExecutionPlan<T> plan, EvaluationContext context, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        context.Collections = Collections;

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var remaining = plan.CreateDependencyCounts();
        Queue<int> ready = new(plan.InitiallyReady);
        List<Task<int>> running = [];
        int completed = 0;
        try
        {
            while (completed < plan.TopologicalOrder.Count)
            {
                ct.ThrowIfCancellationRequested();

                while (running.Count < MaxParallelism && ready.TryDequeue(out var next))
                {
                    var current = next;
                    var worker = Task.Run(async () =>
                    {
                        await _runner.RunAsync(plan.TopologicalOrder[current], context, stop.Token).ConfigureAwait(false);
                        return current;
                    }, stop.Token);
                    running.Add(worker);
                }

                var finished = await Task.WhenAny(running).ConfigureAwait(false);
                running.Remove(finished);
                var node = await finished.ConfigureAwait(false);
                completed++;

                foreach (var dependent in plan.Dependents[node])
                    if (--remaining[dependent] == 0)
                        ready.Enqueue(dependent);
            }
        }
        catch
        {
            stop.Cancel();
            await ((Task)Task.WhenAll(running)).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            throw;
        }

        return context.GetResult(plan.Root);
    }
}
