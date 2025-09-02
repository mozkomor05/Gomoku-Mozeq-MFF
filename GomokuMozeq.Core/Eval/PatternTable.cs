using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public static class PatternTable
{
    public const int TupleSize = 9;
    public const int TableSize = 19_683; // 3^9

    public static readonly int[] Value = new int[TableSize];
    public static readonly ThreatClass[] ClassX = new ThreatClass[TableSize];
    public static readonly ThreatClass[] ClassO = new ThreatClass[TableSize];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ThreatClass[] ClassByPlayer(Player pl) => pl == Player.X ? ClassX : ClassO;

    public static readonly Direction[] Directions =
        [Direction.Horizontal, Direction.Vertical, Direction.Diagonal1, Direction.Diagonal2];

    private static readonly int[] ClassScore =
    [
        0, // None
        2, // ClosedTwo
        5, // PokedTwo
        10, // OpenTwo
        50, // ClosedThree
        400, // PokedThree
        600, // OpenThree
        3_000, // ClosedFour
        6_000, // PokedFour
        100_000, // OpenFour
        (int)BoardEvaluation.WinScore, // Five
    ];

    static PatternTable() => Precompute();

    private static void Precompute()
    {
        Span<Player> cells = stackalloc Player[TupleSize];

        for (var id = 0; id < TableSize; ++id)
        {
            Decode(id, cells);

            ClassX[id] = Analyse(cells, Player.X);
            ClassO[id] = Analyse(cells, Player.O);

            Value[id] = ClassScore[(byte)ClassX[id]] - ClassScore[(byte)ClassO[id]];
        }
    }

    // Base-3 decode 
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Decode(int id, Span<Player> target)
    {
        for (var i = 0; i < TupleSize; ++i)
        {
            target[i] = (id % 3) switch
            {
                0 => Player.None,
                1 => Player.X,
                _ => Player.O,
            };
            id /= 3;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int Encode(IReadOnlyBoardState board, BoardPoint centre, Direction dir, Player centreVal)
    {
        var id = 0;
        var (dx, dy) = dir.ToDelta();
        for (var k = -4; k <= 4; ++k)
        {
            var cell = k == 0
                ? centreVal
                // Not using Add here leads to speedup
                : board[centre.X + k * dx, centre.Y + k * dy];

            id = id * 3 + cell.ToByte();
        }

        return id;
    }

    private static ThreatClass Analyse(ReadOnlySpan<Player> c, Player pl)
    {
        var best = ThreatClass.None;

        // Scan all 5-stone substrings inside the 9-tuple
        for (var start = 0; start <= 4; ++start)
        {
            var stones = 0;
            int leftBound = start - 1, rightBound = start + 5;

            for (var k = 0; k < 5; ++k)
            {
                var cell = c[start + k];
                if (cell == pl)
                {
                    if (stones == 0) leftBound = start + k - 1;
                    rightBound = start + k + 1;
                    stones++;
                }
                else if (cell != Player.None)
                {
                    stones = -99;
                    break;
                }
            }

            switch (stones)
            {
                case 5:
                    return ThreatClass.Five;
                case 4:
                {
                    var four = IsOpen(c, leftBound) && IsOpen(c, rightBound)
                        ? rightBound == leftBound + 5
                            ? ThreatClass.OpenFour
                            : ThreatClass.PokedFour
                        : ThreatClass.ClosedFour;
                    best = Max(best, four);
                    break;
                }
                case 3:
                {
                    var tree = IsOpen(c, leftBound) && IsOpen(c, rightBound)
                        ? rightBound == leftBound + 4
                            ? ThreatClass.OpenThree
                            : ThreatClass.PokedThree
                        : ThreatClass.ClosedThree;
                    best = Max(best, tree);
                    break;
                }
                case 2:
                {
                    var two = IsOpen(c, leftBound) && IsOpen(c, rightBound)
                        ? rightBound == leftBound + 3
                            ? ThreatClass.OpenTwo
                            : ThreatClass.PokedTwo
                        : ThreatClass.ClosedTwo;
                    best = Max(best, two);
                    break;
                }
            }
        }

        return best;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsOpen(ReadOnlySpan<Player> c, int idx)
    {
        return idx >= 0 && idx < TupleSize && c[idx] == Player.None;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ThreatClass Max(ThreatClass a, ThreatClass b) => (byte)a >= (byte)b ? a : b;
}

// Threat classes, ordered from weakest to strongest
public enum ThreatClass : byte
{
    None,
    ClosedTwo,
    PokedTwo,
    OpenTwo,
    ClosedThree,
    PokedThree,
    OpenThree,
    ClosedFour,
    PokedFour,
    OpenFour,
    Five,
}

public enum Direction : byte
{
    Horizontal = 0,
    Vertical = 1,
    Diagonal1 = 2,
    Diagonal2 = 3,
}

public static class DirectionExtensions
{
    private static readonly (int dx, int dy)[] Directions = [(1, 0), (0, 1), (1, 1), (1, -1)];

    public static (int dx, int dy) ToDelta(this Direction dir) => Directions[(int)dir];
}