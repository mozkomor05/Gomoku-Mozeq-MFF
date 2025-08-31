using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class BoardEvaluator(double startScore = 0) : IBoardObserver
{
    public Player Winner { get; private set; } = Player.None;
    public bool WinDetected => Winner != Player.None;
    private double _score = startScore;

    public double Score => WinDetected ? Winner.Sign() * BoardEvaluation.WinScore : _score;

    public void OnMoveApplied(IAiScannableBoard board, Move move)
    {
        _score += DeltaForMove(board, move.Point, move.Player, out var winner);
        
        if (winner != Player.None)
            Winner = winner;
    }

    public void OnMoveUndone(IAiScannableBoard board, Move move)
    {
        _score -= DeltaForMove(board, move.Point, move.Player, out var winner);

        if (winner != Player.None)
            Winner = Player.None;
    }

    public void OnReset(IAiScannableBoard board)
    {
        _score = 0;
        Winner = Player.None;
    }

    private int DeltaForMove(IReadOnlyBoardState board, BoardPoint c, Player pl, out Player winner)
    {
        var sum = 0;
        winner = Player.None;

        foreach (var (dx, dy) in PatternTable.Directions)
        {
            var idBefore = PatternTable.Encode(board, c, dx, dy, Player.None);
            var idAfter = PatternTable.Encode(board, c, dx, dy, pl);

            if (PatternTable.ClassByPlayer(pl)[idAfter] == ThreatClass.Five)
                winner = pl;

            sum += PatternTable.Value[idAfter] - PatternTable.Value[idBefore];
        }

        return sum;
    }
}