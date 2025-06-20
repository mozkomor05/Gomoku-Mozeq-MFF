using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Search;

public interface IAiEngine : IBoardObserver
{
    Player Side { get; set; }
    
    public Task<SearchResult> FindBestMoveAsync(BoardState root, TimeSpan? timeLimit = null,
        IProgress<SearchProgress>? progress = null, CancellationToken token = default);
}