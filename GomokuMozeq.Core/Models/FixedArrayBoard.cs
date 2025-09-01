using System.Runtime.CompilerServices;
using System.Text;
using GomokuMozeq.Core.Hashing;

namespace GomokuMozeq.Core.Models;

public sealed class FixedArrayBoard() : IAiScannableBoard
{
    private const int ScanRadius = 2;
    private const int BoardSize = 512;
    private const int Center = BoardSize / 2;
    private const int Stride = BoardSize;
    private const int Area = BoardSize * BoardSize;

    private readonly byte[] _cells = new byte[Area];
    private readonly byte[] _visCnt = new byte[Area];
    private readonly int[] _visList = new int[Area];
    private readonly int[] _visPos = Enumerable.Repeat(-1, Area).ToArray();
    private int _visSize;

    private readonly int[] _histIdx = new int[Area];

    public Player Side { get; private set; } = Player.X;
    public Player NextSide => Side.Opponent();
    public int Ply { get; private set; }

    public ulong Hash { get; private set; }

    public ulong? LastHash
        => Ply == 0
            ? null
            : Zobrist.Merge(Hash, _histIdx[Ply - 1], NextSide);

    public Move? LastMove
        => Ply == 0
            ? null
            : new Move(FromIndex(_histIdx[Ply - 1]), NextSide);

    public Player this[BoardPoint p] => (Player)_cells[ToIndex(p.X, p.Y)];
    public Player this[int x, int y] => (Player)_cells[ToIndex(x, y)];

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool IsFree(BoardPoint p) => _cells[ToIndex(p.X, p.Y)] == 0;

    public Move Move(BoardPoint p)
    {
        var mv = new Move(p, Side);
        Move(mv);
        return mv;
    }

    public void Move(Move m)
    {
        var (pt, pl) = m;
        var idx = ToIndex(pt.X, pt.Y);
        if (_cells[idx] != 0) throw new InvalidOperationException("Occupied");

        _cells[idx] = (byte)pl;
        Hash = Zobrist.Merge(Hash, idx, pl);
        _histIdx[Ply++] = idx;
        Side = pl.Opponent();

        UpdateVisibility(pt, +1);
    }

    public void Undo()
    {
        if (Ply == 0) throw new InvalidOperationException("Nothing to undo");

        var idx = _histIdx[--Ply];
        var pl = (Player)_cells[idx];

        Hash = Zobrist.Merge(Hash, idx, pl);
        _cells[idx] = 0;
        Side = pl;

        UpdateVisibility(FromIndex(idx), -1);
    }

    public void Reset(Player startingSide = Player.X)
    {
        Hash = 0;
        Ply = 0;
        Side = startingSide;
        Array.Clear(_cells, 0, Area);
        Array.Clear(_visCnt, 0, Area);
        Array.Clear(_visList, 0, Area);
        _visSize = 0;
        Array.Clear(_histIdx, 0, Area);
    }

    private void UpdateVisibility(BoardPoint bp, sbyte sgn)
    {
        for (var dx = -ScanRadius; dx <= ScanRadius; ++dx)
        for (var dy = -ScanRadius; dy <= ScanRadius; ++dy)
        {
            if (dx == 0 && dy == 0) continue;

            var idx = ToIndex(bp.X + dx, bp.Y + dy);
            var newCnt = _visCnt[idx] + sgn;
            _visCnt[idx] = (byte)newCnt;

            if (sgn > 0 && newCnt == 1)
            {
                _visPos[idx] = _visSize;
                _visList[_visSize++] = idx;
            }
            else if (sgn < 0 && newCnt == 0) // no longer visible
            {
                var pos = _visPos[idx];
                var lastIdx = _visList[--_visSize];

                _visList[pos] = lastIdx;
                _visPos[lastIdx] = pos;
                _visPos[idx] = -1;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GenerateVisibleMoves(Span<BoardPoint> dst)
    {
        var n = 0;
        for (var i = 0; i < _visSize && n < dst.Length; ++i)
        {
            var idx = _visList[i];
            if (_cells[idx] != 0) continue; // occupied => skip
            dst[n++] = FromIndex(idx);
        }

        return n;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ToIndex(int x, int y)
    {
        int ix = x + Center, iy = y + Center;
        if ((uint)ix >= BoardSize || (uint)iy >= BoardSize)
            throw new ArgumentOutOfRangeException(
                $"({x},{y}) outside ±{Center} window.");
        return iy * Stride + ix;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static BoardPoint FromIndex(int idx)
        => new(idx % Stride - Center, idx / Stride - Center);

    private FixedArrayBoard(FixedArrayBoard state) : this()
    {
        Hash = state.Hash;
        Ply = state.Ply;
        Array.Copy(state._cells, _cells, Area);
        Array.Copy(state._visCnt, _visCnt, Area);
        Array.Copy(state._visList, _visList, Area);
        _visSize = state._visSize;
        Array.Copy(state._histIdx, _histIdx, Area);
    }

    public IAiScannableBoard Clone()
    {
        return new FixedArrayBoard(this);
    }

    public Player GetWinner() => GetWinner(out _);

    public Player GetWinner(out HashSet<BoardPoint> winCells)
    {
        winCells = [];

        for (var i = 0; i < Ply; ++i)
        {
            var idx = _histIdx[i];
            var pl = (Player)_cells[idx];
            var pt = FromIndex(idx);

            if (HasFive(pt, 1, 0, pl, winCells) || // horizontal
                HasFive(pt, 0, 1, pl, winCells) || // vertical
                HasFive(pt, 1, 1, pl, winCells) || // diag ↘
                HasFive(pt, 1, -1, pl, winCells)) // diag ↗
                return pl;

            winCells.Clear(); // reuse the same set
        }

        return Player.None;
    }

    private bool HasFive(BoardPoint start, int dx, int dy,
        Player pl, HashSet<BoardPoint> col)
    {
        col.Clear();
        col.Add(start);

        for (var n = 1; n < 5; ++n)
        {
            var x = start.X + dx * n;
            var y = start.Y + dy * n;

            if ((uint)(x + Center) >= BoardSize ||
                (uint)(y + Center) >= BoardSize)
                return false;

            if (this[x, y] != pl) return false;
            col.Add(new BoardPoint(x, y));
        }

        return true;
    }

    public override string ToString()
    {
        if (Ply == 0) return "<empty board>";

        GetWinner(out var winCells);

        int minX = int.MaxValue, maxX = int.MinValue;
        int minY = int.MaxValue, maxY = int.MinValue;

        for (var i = 0; i < Ply; ++i)
        {
            var pt = FromIndex(_histIdx[i]);
            if (pt.X < minX) minX = pt.X;
            if (pt.X > maxX) maxX = pt.X;
            if (pt.Y < minY) minY = pt.Y;
            if (pt.Y > maxY) maxY = pt.Y;
        }

        --minX;
        ++maxX;
        --minY;
        ++maxY;

        var colW = Math.Max(Math.Max(Math.Abs(minX), Math.Abs(maxX)),
                Math.Max(Math.Abs(minY), Math.Abs(maxY)))
            .ToString().Length + 1;

        var cellFmt = $"{{0,{colW}}}";
        var sb = new StringBuilder();

        sb.Append("".PadLeft(colW));
        for (var x = minX; x <= maxX; ++x)
            sb.AppendFormat(cellFmt, x);
        sb.AppendLine();

        for (var y = maxY; y >= minY; --y)
        {
            sb.AppendFormat(cellFmt, y);
            for (var x = minX; x <= maxX; ++x)
            {
                var p = new BoardPoint(x, y);
                var ch = this[p].ToChar();
                var cell = winCells.Contains(p)
                    ? $"\u001b[1;31m{ch}\u001b[0m"
                    : ch.ToString();

                sb.Append(' ', colW - 1);
                sb.Append(cell);
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }
}