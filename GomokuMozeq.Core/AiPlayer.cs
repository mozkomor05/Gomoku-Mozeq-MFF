using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core;

public sealed class AiPlayer(Player side, IAiEngine engine, AiDifficulty difficulty = AiDifficulty.Hard) : IPlayer
{
    private readonly IAiEngine _engine = engine ?? throw new ArgumentNullException(nameof(engine));
    private readonly SearchParameters _parameters = SearchParameters.FromDifficulty(difficulty);

    public Player Side { get; } = side;
    public SearchStatistics? LastSearchStats { get; private set; }

    public async Task<Move> GetMoveAsync(BoardState board, CancellationToken token)
    {
        var delayTask = Task.Delay(200, token);
        var result = await _engine.FindBestMoveAsync(board, Side, _parameters, null, token);
        
        await delayTask;
        
        LastSearchStats = result.Stats;
        return result.Best!.Value;
    }

    public void OnOpponentMove(BoardState state, Move mv) => _engine.OnMoveApplied(state, mv);
}