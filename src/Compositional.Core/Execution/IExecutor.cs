using Compositional.Core.Nodes;

namespace Compositional.Core.Execution;

public interface IExecutor
{
    T Execute<T>(Node<T> root);
}
