using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public interface INodeRunner
{
    Task RunAsync(Node node, EvaluationContext context, CancellationToken ct);
}
