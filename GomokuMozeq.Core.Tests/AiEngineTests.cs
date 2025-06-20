using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core.Tests;

public sealed class AiEngineTests
{
    private static void Play(BoardState b, BoardPoint p, IAiEngine ai) =>
        ai.OnMoveApplied(b, b.Move(p));

    private static async Task ExpectBestMoveAsync(
        (int x, int y)[] moves, // moves already on the board (X first)
        Player aiPlayer, // side to move / side controlled by AI
        BoardPoint[] expectedMoves // acceptable replies
    )
    {
        var eval = new ThreatBoardEvaluator();
        var ai = new IterativeParallelPvs(aiPlayer, eval);

        var b = new BoardState();
        foreach (var (x, y) in moves)
            Play(b, new BoardPoint(x, y), ai);
        Console.WriteLine(b);

        Assert.That(b.Side, Is.EqualTo(aiPlayer), "Side-to-move mismatch.");

        var res = await ai.FindBestMoveAsync(b, TimeSpan.FromSeconds(2));
        Assert.That(res.Best, Is.Not.Null, "AI returned no move.");

        var best = res.Best!.Value.Point;
        Assert.That(expectedMoves, Has.Member(best),
            $"AI played {best}, expected one of: {string.Join(", ", expectedMoves)}");
    }

    [Test]
    public Task AiPlaysWinningMove() =>
        ExpectBestMoveAsync(
            // X: 4 in a row, X to move → must win at (4,0)
            [(0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0), (3, 1)],
            Player.X,
            [new BoardPoint(4, 0)]);

    [Test]
    public Task AiBlocksOpenThree() =>
        ExpectBestMoveAsync(
            // X open-three, O to move → block either end
            [(0, 0), (0, 1), (1, 0), (1, 1), (2, 0)],
            Player.O,
            [new BoardPoint(-1, 0), new BoardPoint(3, 0)]);

    [Test]
    public Task AiBlocksClosedFour() =>
        ExpectBestMoveAsync(
            // X “closed” four (blocked on one side), O to move → block at (5,0)
            [(1, 0), (0, 0), (2, 0), (0, 1), (3, 0), (0, 2), (4, 0)],
            Player.O,
            [new BoardPoint(5, 0)]);

    [Test]
    public Task AiExampleGame() =>
        ExpectBestMoveAsync(
            [(5, 5), (3, 3), (4, 5), (2, 5), (4, 4), (5, 4), (4, 3)],
            Player.O,
            [new BoardPoint(4, 2), new BoardPoint(4, 6)]);
}