using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public interface IIncrementalEvaluator<T>: IBoardEvaluator<T>, IBoardObserver<T> where T : IAiScannableBoard<T>
{
    IIncrementalEvaluator<T> Clone();
}