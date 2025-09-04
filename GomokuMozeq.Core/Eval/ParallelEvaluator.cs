using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public interface IParallelEvaluator<T, in TBoard> : IBoardEvaluator<TBoard>
    where TBoard : IAiScannableBoard<TBoard>
    where T : IParallelEvaluator<T, TBoard>
{
    T Clone();
}