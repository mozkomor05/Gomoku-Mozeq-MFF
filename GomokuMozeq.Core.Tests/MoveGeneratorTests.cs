using System.Runtime;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;
using NUnit.Framework.Legacy;

namespace GomokuMozeq.Core.Tests;

public sealed class MoveGeneratorTests
{
    [Test]
    public void KillerMoves_ContainWinningMove()
    {
        var b = new BoardState();
        var threatAnalyzer = new ThreatAnalyzer();
        var mg = new MoveGenerator(threatAnalyzer);

        // X has four in a row, O to move -> O must block (-1,0) or (4,0)
        var seq = new[]
        {
            (0, 0), (0, 1), (1, 0), (1, 1), (2, 0), (2, 1), (3, 0) // X X X X, O to play
        };
        var xTurn = true;
        foreach (var (x, y) in seq)
        {
            threatAnalyzer.OnMoveApplied(b, b.Move(new BoardPoint(x, y)));
            xTurn = !xTurn;
        }

        Console.WriteLine(b);

        Assert.That(b.Side, Is.EqualTo(Player.O));

        var km = mg.GetKillerMoves(b, Player.O).Select(m => m.Point).ToArray();

        Assert.That(km, Has.Member(new BoardPoint(-1, 0)).Or.Member(new BoardPoint(4, 0)));
    }
}