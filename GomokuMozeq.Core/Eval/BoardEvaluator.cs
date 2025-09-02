using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class BoardEvaluator<T>(PatternEncoder<T> encoder, double startScore = 0)
    : IBoardObserver<T> where T : IAiScannableBoard<T>
{
    public Player Winner { get; private set; } = Player.None;
    public bool WinDetected => Winner != Player.None;
    private double _score = startScore;

    public double Score => WinDetected ? Winner.Sign() * BoardEvaluation.WinScore : _score;

    public void OnMoveApplied(T board, Move move)
    {
        _score += DeltaForMove(board, move.Point, move.Player, out var winner);

        if (winner != Player.None)
            Winner = winner;
    }

    public void OnMoveUndone(T board, Move move)
    {
        _score -= DeltaForMove(board, move.Point, move.Player, out var winner);

        if (winner != Player.None)
            Winner = Player.None;
    }

    public void OnReset(T board)
    {
        _score = 0;
        Winner = Player.None;
    }

    private int DeltaForMove(T board, BoardPoint c, Player pl, out Player winner)
    {
        var sum = 0;
        winner = Player.None;

        foreach (var dir in PatternTable.Directions)
        {
            var idBefore = encoder.Encode(board, c, dir, Player.None);
            var idAfter = encoder.Encode(board, c, dir, pl);

            if (PatternTable.ClassByPlayer(pl)[idAfter] == ThreatClass.Five)
                winner = pl;

            sum += PatternTable.Value[idAfter] - PatternTable.Value[idBefore];
        }

        return sum;
    }
}