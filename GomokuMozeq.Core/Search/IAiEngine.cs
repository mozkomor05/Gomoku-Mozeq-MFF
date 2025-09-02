using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

public interface IAiEngine<in TBoard> : IBoardObserver<TBoard> where TBoard : IAiScannableBoard<TBoard>
{
    public Task<SearchResult> FindBestMoveAsync(TBoard root, 
        Player side, SearchParameters parameters,
        IProgress<SearchProgress>? progress = null, CancellationToken token = default);
}