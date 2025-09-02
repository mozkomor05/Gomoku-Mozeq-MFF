using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

public sealed class PatternEncoder<T> : IBoardObserver<T> where T : IBoardState<T>
{
    private const int BoardSize = 512;
    private const int Half = BoardSize / 2;
    private const int Area = BoardSize * BoardSize;
    private const int DirectionCount = 4;

    private readonly int[] _cache = new int[Area * DirectionCount];

    private static readonly int[] Pow3 =
    {
        1, 3, 9, 27, 81, 243, 729, 2187, 6561
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ToIndex(int x, int y, Direction dir)
        => (x + Half) + (y + Half) * BoardSize + (int)dir * Area;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Encode(T _, BoardPoint centre, Direction dir)
        => _cache[ToIndex(centre.X, centre.Y, dir)];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Encode(T board, BoardPoint centre, Direction dir, Player centreVal)
    {
        var id = _cache[ToIndex(centre.X, centre.Y, dir)];
        var want = centreVal.ToByte();
        var old = (id / Pow3[4]) % 3;

        return old == want ? id : id + (want - old) * Pow3[4];
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnMoveApplied(T _, Move move) => Apply(move.Point, move.Player.ToByte());

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void OnMoveUndone(T _, Move move) => Apply(move.Point, 0);

    public void OnReset(T _) => Array.Clear(_cache);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Apply(BoardPoint p, int newDigit)
    {
        for (var d = 0; d < DirectionCount; ++d)
        {
            var (dx, dy) = ((Direction)d).ToDelta();

            for (var k = -4; k <= 4; ++k)
            {
                var cx = p.X - k * dx;
                var cy = p.Y - k * dy;

                var idx = ToIndex(cx, cy, (Direction)d);
                ref var id = ref _cache[idx];

                var digitIdx = 4 - k;
                var pow = Pow3[digitIdx];

                var oldDigit = (id / pow) % 3;
                if (oldDigit == newDigit) continue;

                id += (newDigit - oldDigit) * pow;
            }
        }
    }
}