using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core;

public sealed class AiPlayer(Player side, IAiEngine engine, AiDifficulty difficulty = AiDifficulty.Hard) : IPlayer
{
    private readonly IAiEngine _engine = engine ?? throw new ArgumentNullException(nameof(engine));
    private readonly SearchParameters _parameters = SearchParameters.FromDifficulty(difficulty);

    public Player Side { get; } = side;
    public SearchStatistics? LastSearchStats { get; private set; }

    public async Task<Move?> GetMoveAsync(IReadOnlyBoardState board, CancellationToken token)
    {
        if (board is not IAiScannableBoard aiBoard)
            throw new InvalidOperationException("AiPlayer requires IAiBoardState");
            
        var delayTask = Task.Delay(200, token);
        var result = await _engine.FindBestMoveAsync(aiBoard, Side, _parameters, null, token);
        
        await delayTask;
        
        LastSearchStats = result.Stats;
        return result.Best;
    }

    public void OnOpponentMove(IReadOnlyBoardState state, Move mv)
    {
        if (state is IAiScannableBoard aiState)
            _engine.OnMoveApplied(aiState, mv);
    }

    public void OnReset(IReadOnlyBoardState board)
    {
        if (board is IAiScannableBoard aiState)
            _engine.OnReset(aiState);
    }
}