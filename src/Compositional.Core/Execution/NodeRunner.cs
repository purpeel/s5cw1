using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public sealed class NodeRunner : INodeRunner
{
    public static NodeRunner Default { get; } = new();

    public Task RunAsync(Node node, EvaluationContext context, CancellationToken ct)
        => node.ExecuteAsync(context, ct);
}
