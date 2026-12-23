using System.Collections.Concurrent;
using System.Diagnostics;
using Compositional.Core.Execution;
using Compositional.Core.Nodes;

namespace Compositional.Demo.Diagnostics;

internal readonly record struct NodeTiming(long Start, long End);

internal sealed class TracingNodeRunner(INodeRunner inner) : INodeRunner
{
    private readonly ConcurrentDictionary<Node, NodeTiming> _timings = new(ReferenceEqualityComparer.Instance);
    public IReadOnlyDictionary<Node, NodeTiming> Timings => _timings;

    public async Task RunAsync(Node node, EvaluationContext context, CancellationToken ct)
    {
        long start = Stopwatch.GetTimestamp();
        await inner.RunAsync(node, context, ct).ConfigureAwait(false);
        _timings[node] = new(start, Stopwatch.GetTimestamp());
    }
}
