using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class ThreatBoardEvaluator : IIncrementalEvaluator
{
    private readonly ThreatAnalyzer _threatAnalyzer = new();
    private readonly MoveGenerator _moveGenerator;

    public ThreatBoardEvaluator()
    {
        _moveGenerator = new MoveGenerator(_threatAnalyzer);
    }

    public double Evaluate(BoardState board) => _threatAnalyzer.GetSummary(board).Evaluate();

    public bool IsTerminal(BoardState board) => Math.Abs(Evaluate(board)) >= BoardEvaluation.WinScore;

    public IEnumerable<Move> GetSortedMoves(BoardState board, Player player, Move? hashMove = null) =>
        _moveGenerator.GetSortedMoves(board, player, hashMove);


    public IEnumerable<Move> GetKillerMoves(BoardState board, Player player) =>
        _moveGenerator.GetKillerMoves(board, player);

    public void OnMoveApplied(BoardState newState, Move move) => _threatAnalyzer.OnMoveApplied(newState, move);
}