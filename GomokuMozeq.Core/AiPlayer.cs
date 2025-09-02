using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core;

public sealed class AiPlayer<TBoard>(Player side, IAiEngine<TBoard> engine, AiDifficulty difficulty = AiDifficulty.Hard)
    : IPlayer<TBoard> where TBoard : IAiScannableBoard<TBoard>
{
    private readonly IAiEngine<TBoard> _engine = engine ?? throw new ArgumentNullException(nameof(engine));
    private readonly SearchParameters _parameters = SearchParameters.FromDifficulty(difficulty);

    public Player Side { get; } = side;
    public SearchStatistics? LastSearchStats { get; private set; }

    public async Task<Move?> GetMoveAsync(TBoard board, CancellationToken token)
    {
        var delayTask = Task.Delay(200, token);
        var result = await _engine.FindBestMoveAsync(board, Side, _parameters, null, token);

        await delayTask;

        LastSearchStats = result.Stats;
        return result.Best;
    }

    public void OnOpponentMove(TBoard state, Move mv)
    {
        _engine.OnMoveApplied(state, mv);
    }

    public void OnReset(TBoard board)
    {
        _engine.OnReset(board);
    }
}