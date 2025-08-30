using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

public interface IAiEngine : IBoardObserver
{
    public Task<SearchResult> FindBestMoveAsync(IScanningBoardState root, 
        Player side, SearchParameters parameters,
        IProgress<SearchProgress>? progress = null, CancellationToken token = default);
}