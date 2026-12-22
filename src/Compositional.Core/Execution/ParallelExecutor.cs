using Compositional.Core.Graph;
using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public class ParallelExecutor : IExecutor
{
    public int MaxParallelism { get; }

    public ParallelExecutor() : this(Environment.ProcessorCount) { }

    public ParallelExecutor(int maxParallelism)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxParallelism);
        MaxParallelism = maxParallelism;
    }

    public T Execute<T>(Node<T> root)
        => Execute(root, new EvaluationContext());

    public T Execute<T>(Node<T> root, EvaluationContext context)
        => ExecuteAsync(root, context, default).GetAwaiter().GetResult();

    public Task<T> ExecuteAsync<T>(Node<T> root, CancellationToken ct = default)
        => ExecuteAsync(root, new EvaluationContext(), ct);

    public async Task<T> ExecuteAsync<T>(Node<T> root, EvaluationContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var      nodes = GraphTraversal.Traverse(root);

        Dictionary<Node, int>         remaining = new(ReferenceEqualityComparer.Instance);
        Dictionary<Node, List<Node>> dependents = new(ReferenceEqualityComparer.Instance);
        Queue<Node>                       ready = new();

        foreach (var node in nodes)
            dependents[node] = [];

        foreach (var node in nodes)
        {
            var inputs = node.Dependencies;
            remaining[node] = inputs.Count;
            if (inputs.Count == 0)
                ready.Enqueue(node);

            foreach (var input in inputs)
                dependents[input].Add(node);
        }

        List<Task<Node>> running = [];
        int completed = 0;
        try
        {
            while (completed < nodes.Count)
            {
                ct.ThrowIfCancellationRequested();
                
                while (running.Count < MaxParallelism && ready.TryDequeue(out var next))
                {
                    var current = next;
                    var worker = Task.Run(async () =>
                    {
                        await current.ExecuteAsync(context, stop.Token).ConfigureAwait(false);
                        return current;
                    }, stop.Token);
                    running.Add(worker);
                }

                if (running.Count == 0)
                    throw new InvalidOperationException("Cycle in computation graph.");

                var finished = await Task.WhenAny(running).ConfigureAwait(false);
                running.Remove(finished);
                var node = await finished.ConfigureAwait(false);
                completed++;

                foreach (var dependent in dependents[node])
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

        return context.GetResult(root);
    }
}
