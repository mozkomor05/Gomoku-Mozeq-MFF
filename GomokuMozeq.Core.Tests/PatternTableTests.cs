using System.Xml;
using GomokuMozeq.Core.Eval;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Tests;

public sealed class PatternTableTests
{
    [Test]
    public void PatternTable_IsPrecomputed()
    {
        // Tables should be initialized
        Assert.That(PatternTable.Value.Length, Is.EqualTo(PatternTable.TableSize));
        Assert.That(PatternTable.ClassX.Length, Is.EqualTo(PatternTable.TableSize));
        Assert.That(PatternTable.ClassO.Length, Is.EqualTo(PatternTable.TableSize));
    }

    [Test]
    public void Encode_EmptyLine_ReturnsCorrectId()
    {
        var b = new FixedArrayBoard();
        var centre = new BoardPoint(7, 7);
        
        var id = PatternTable.Encode(b, centre, 1, 0, Player.None);
        
        // All empty cells should encode to a specific pattern
        Assert.That(id, Is.GreaterThanOrEqualTo(0));
        Assert.That(id, Is.LessThan(PatternTable.TableSize));
    }

    [Test]
    public void Encode_WithStones_ReturnsDifferentIds()
    {
        var b = new FixedArrayBoard();
        var centre = new BoardPoint(7, 7);
        
        var idEmpty = PatternTable.Encode(b, centre, 1, 0, Player.None);
        
        b.Move(new BoardPoint(8, 7)); // Place X to the right
        var idWithX = PatternTable.Encode(b, centre, 1, 0, Player.None);
        
        Assert.That(idWithX, Is.Not.EqualTo(idEmpty));
    }

    [Test]
    public void Encode_CentreValue_AffectsId()
    {
        var b = new FixedArrayBoard();
        var centre = new BoardPoint(7, 7);
        
        var idNone = PatternTable.Encode(b, centre, 1, 0, Player.None);
        var idX = PatternTable.Encode(b, centre, 1, 0, Player.X);
        var idO = PatternTable.Encode(b, centre, 1, 0, Player.O);
        
        Assert.Multiple(() =>
        {
            Assert.That(idX, Is.Not.EqualTo(idNone));
            Assert.That(idO, Is.Not.EqualTo(idNone));
            Assert.That(idX, Is.Not.EqualTo(idO));
        });
    }

    [Test]
    public void ClassX_DetectsFive()
    {
        var b = new FixedArrayBoard();
        
        // Create five X's in a row
        for (var i = 0; i < 5; i++)
        {
            b.Move(new BoardPoint(5 + i, 7));
            if (i < 4) b.Move(new BoardPoint(5 + i, 8)); // O moves
        }

        Console.WriteLine(b);
        
        var centre = new BoardPoint(7, 7);
        var id = PatternTable.Encode(b, centre, 1, 0);
        
        Assert.That(PatternTable.ClassX[id], Is.EqualTo(ThreatClass.Five));
    }

    [Test]
    public void ClassX_DetectsOpenFour()
    {
        var b = new FixedArrayBoard();
        
        // Create open four: _XXXX_
        b.Move(new BoardPoint(6, 7)); // X
        b.Move(new BoardPoint(5, 8)); // O
        b.Move(new BoardPoint(7, 7)); // X
        b.Move(new BoardPoint(6, 8)); // O
        b.Move(new BoardPoint(8, 7)); // X
        b.Move(new BoardPoint(7, 8)); // O
        b.Move(new BoardPoint(9, 7)); // X
        b.Move(new BoardPoint(8, 8)); // O

        Console.WriteLine(b);
        
        var centre = new BoardPoint(6, 7);
        var id = PatternTable.Encode(b, centre, 1, 0);
        
        Assert.That(PatternTable.ClassX[id], Is.EqualTo(ThreatClass.OpenFour));
    }

    [Test]
    public void ClassX_DetectsOpenThree()
    {
        var b = new FixedArrayBoard();
        
        // Create open three: _XXX_
        b.Move(new BoardPoint(6, 7)); // X
        b.Move(new BoardPoint(5, 8)); // O
        b.Move(new BoardPoint(7, 7)); // X
        b.Move(new BoardPoint(6, 8)); // O
        b.Move(new BoardPoint(8, 7)); // X
        b.Move(new BoardPoint(7, 8)); // O
        
        // Check from position 5,7 or 9,7 (empty spots at the ends)
        var centre = new BoardPoint(5, 7);
        var id = PatternTable.Encode(b, centre, 1, 0, Player.X);
        
        // Should detect at least open three
        Assert.That(PatternTable.ClassX[id], Is.GreaterThanOrEqualTo(ThreatClass.OpenThree));
    }

    [Test]
    public void Value_PositiveForX_NegativeForO()
    {
        var b = new FixedArrayBoard();
        
        // Place some X stones
        b.Move(new BoardPoint(7, 7)); // X
        b.Move(new BoardPoint(5, 5)); // O
        b.Move(new BoardPoint(8, 7)); // X
        
        var centreX = new BoardPoint(9, 7);
        var idX = PatternTable.Encode(b, centreX, 1, 0, Player.X);
        
        // X pattern should have positive value
        Assert.That(PatternTable.Value[idX], Is.GreaterThan(0));
        
        // Check O pattern
        b.Move(new BoardPoint(6, 5)); // O
        var centreO = new BoardPoint(7, 5);
        var idO = PatternTable.Encode(b, centreO, 1, 0, Player.O);
        
        // O pattern should contribute negative value
        Assert.That(PatternTable.Value[idO], Is.LessThan(0));
    }

    [Test]
    public void Max_ReturnsCorrectMaximum()
    {
        Assert.Multiple(() =>
        {
            Assert.That(PatternTable.Max(ThreatClass.None, ThreatClass.OpenTwo), Is.EqualTo(ThreatClass.OpenTwo));
            Assert.That(PatternTable.Max(ThreatClass.OpenThree, ThreatClass.ClosedThree), Is.EqualTo(ThreatClass.OpenThree));
            Assert.That(PatternTable.Max(ThreatClass.Five, ThreatClass.OpenFour), Is.EqualTo(ThreatClass.Five));
            Assert.That(PatternTable.Max(ThreatClass.ClosedFour, ThreatClass.ClosedFour), Is.EqualTo(ThreatClass.ClosedFour));
        });
    }

    [Test]
    public void Directions_ContainsAllFourDirections()
    {
        var directions = PatternTable.Directions;
        
        Assert.Multiple(() =>
        {
            Assert.That(directions.Length, Is.EqualTo(4));
            Assert.That(directions, Contains.Item((1, 0)));  // Horizontal
            Assert.That(directions, Contains.Item((0, 1)));  // Vertical
            Assert.That(directions, Contains.Item((1, 1)));  // Diagonal \
            Assert.That(directions, Contains.Item((1, -1))); // Diagonal /
        });
    }

    [Test]
    public void Class_ComplexPosition()
    {
        var b = new FixedArrayBoard();
        
        b.Move(new BoardPoint(7, 7)); // X
        b.Move(new BoardPoint(5, 5)); // O
        b.Move(new BoardPoint(8, 7)); // X 
        b.Move(new BoardPoint(6, 6)); // O
        b.Move(new BoardPoint(7, 8)); // X
        b.Move(new BoardPoint(4, 4)); // 0
        b.Move(new BoardPoint(7, 9)); // X

        Console.WriteLine(b);
        
        var centreX = new BoardPoint(7, 7);
        var centreO = new BoardPoint(6, 6);

        var idHorizontal = PatternTable.Encode(b, centreX, 1, 0);
        var idVertical = PatternTable.Encode(b, centreX, 0, 1);
        var idDiagonal1 = PatternTable.Encode(b, centreO, 1, 1);
        var idDiagonal2 = PatternTable.Encode(b, centreO, 1, -1);
        
        // Different directions should produce different patterns
        Assert.Multiple(() =>
        {
            Assert.That(PatternTable.ClassX[idHorizontal], Is.EqualTo(ThreatClass.OpenTwo));
            Assert.That(PatternTable.ClassX[idVertical], Is.EqualTo(ThreatClass.OpenThree));
            Assert.That(PatternTable.ClassO[idDiagonal1], Is.EqualTo(ThreatClass.ClosedThree));
            Assert.That(PatternTable.ClassO[idDiagonal2], Is.EqualTo(ThreatClass.None));
        });
    }
}