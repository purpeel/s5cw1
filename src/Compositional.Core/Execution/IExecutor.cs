using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public interface IExecutor
{
    T Execute<T>(Node<T> root);
    Task<T> ExecuteAsync<T>(Node<T> root, CancellationToken ct = default);
    T Execute<T>(Node<T> root, EvaluationContext context);
    Task<T> ExecuteAsync<T>(Node<T> root, EvaluationContext context, CancellationToken ct);
}
