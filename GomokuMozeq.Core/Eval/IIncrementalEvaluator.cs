using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public interface IIncrementalEvaluator<in T> : IBoardEvaluator<T>, IBoardObserver<T> where T : IAiScannableBoard<T>
{
}