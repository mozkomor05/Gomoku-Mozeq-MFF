using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using GomokuMozeq.Core.Search;

namespace GomokuMozeq.Core.Tests;

public sealed class AiEngineTests
{
    private static void Play(FixedArrayBoard b, BoardPoint p, IAiEngine<FixedArrayBoard> ai) =>
        ai.OnMoveApplied(b, b.Move(p));

    private static async Task ExpectBestMoveAsync(
        (int x, int y)[] moves,
        Player aiPlayer,
        BoardPoint[] expectedMoves
    )
    {
        var eval = new PatternBoardEvaluator<FixedArrayBoard>();
        var ai = new IterativeParallelPvs<FixedArrayBoard, PatternBoardEvaluator<FixedArrayBoard>>(eval);

        var b = new FixedArrayBoard();
        foreach (var (x, y) in moves)
            Play(b, new BoardPoint(x, y), ai);
        Console.WriteLine(b);

        Assert.That(b.Side, Is.EqualTo(aiPlayer), "Side-to-move mismatch.");

        var parameters = SearchParameters.FromDifficulty(AiDifficulty.Hard);
        var res = await ai.FindBestMoveAsync(b, aiPlayer, parameters);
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
            [new BoardPoint(-1, 0), new BoardPoint(4, 0)]);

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

    [Test]
    public Task AiComplexGame() =>
        ExpectBestMoveAsync(
            [
                (0, 1), (-2, 2), (1, 0), (-1, 2), (1, 2), (0, 3), (-1, 0), (2, 3), (0, 0), (-2, 0), (-2, -1), (-3, -2),
                (0, -1)
            ],
            Player.O,
            [new BoardPoint(0, -2), new BoardPoint(0, 2)]
        );
}