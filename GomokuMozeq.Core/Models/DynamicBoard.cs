using System.Text;
using GomokuMozeq.Core.Hashing;

namespace GomokuMozeq.Core.Models;

public sealed class DynamicBoard() : IAiScannableBoard<DynamicBoard>
{
    private readonly Dictionary<long, Player> _cells = new();
    private readonly Dictionary<long, sbyte> _visibility = new();
    private readonly Stack<long> _history = new();
    public Player Side { get; private set; } = Player.X;
    public Player NextSide => Side.Opponent();
    public ulong Hash { get; private set; }
    public ulong? LastHash => _history.TryPeek(out var k) ? Zobrist.Merge(Hash, k, NextSide) : null;
    public int Ply => _history.Count;

    public Move? LastMove =>
        _history.TryPeek(out var k)
            ? new Move(BoardPoint.Unpack(k), NextSide)
            : null;

    public Player this[BoardPoint p] =>
        _cells.GetValueOrDefault(p.Pack(), Player.None);

    public Player this[int x, int y] => this[new BoardPoint(x, y)];

    public bool IsFree(long key) => !_cells.ContainsKey(key);
    public bool IsFree(BoardPoint p) => IsFree(p.Pack());

    public Move Move(BoardPoint p)
    {
        var move = new Move(p, Side);
        Move(move);
        return move;
    }

    public void Move(Move move)
    {
        var (p, player) = move;
        if (!IsFree(p))
            throw new InvalidOperationException($"Cell {p} already occupied.");

        var key = p.Pack();

        _cells[key] = player;
        Hash = Zobrist.Merge(Hash, key, player);
        _history.Push(key);
        Side = player.Opponent();
        UpdateVisibility(p, +1);
    }

    public void Undo()
    {
        if (_history.Count == 0) throw new InvalidOperationException(); // nothing to undo

        var key = _history.Pop();

        var opp = _cells[key];
        Hash = Zobrist.Merge(Hash, key, opp); // reverse the hash
        _cells.Remove(key);
        Side = opp;
        UpdateVisibility(BoardPoint.Unpack(key), -1);
    }

    public void Reset(Player startingSide = Player.X)
    {
        Hash = 0;
        Side = startingSide;
        _cells.Clear();
        _visibility.Clear();
        _history.Clear();
    }

    private const byte ScanRadius = 2;

    private void UpdateVisibility(BoardPoint bp, sbyte sgn)
    {
        for (var dx = -ScanRadius; dx <= ScanRadius; ++dx)
        for (var dy = -ScanRadius; dy <= ScanRadius; ++dy)
        {
            if (dx == 0 && dy == 0) continue;
            var newKey = bp.Add(dx, dy).Pack();
            _visibility.TryGetValue(newKey, out var v);
            v += sgn;
            if (v <= 0) _visibility.Remove(newKey);
            else _visibility[newKey] = v;
        }
    }

    public int GenerateVisibleMoves(Span<BoardPoint> dst)
    {
        var n = 0;
        foreach (var key in _visibility.Keys)
        {
            if (_visibility[key] > 0 && IsFree(key))
            {
                dst[n++] = BoardPoint.Unpack(key);
            }
        }

        return n;
    }

    private DynamicBoard(DynamicBoard state) : this()
    {
        Hash = state.Hash;
        _history = state._history.Clone();

        foreach (var kv in state._cells)
            _cells.Add(kv.Key, kv.Value);

        foreach (var kv in state._visibility)
            _visibility.Add(kv.Key, kv.Value);
    }

    public DynamicBoard Clone()
    {
        return new DynamicBoard(this);
    }

    public Player GetWinner() => GetWinner(out _);

    public Player GetWinner(out HashSet<BoardPoint> winCells)
    {
        winCells = [];

        foreach (var (key, pl) in _cells)
        {
            var pt = BoardPoint.Unpack(key);

            if (HasFive(pt, 1, 0, pl, winCells) ||
                HasFive(pt, 0, 1, pl, winCells) ||
                HasFive(pt, 1, 1, pl, winCells) ||
                HasFive(pt, 1, -1, pl, winCells))
                return pl;

            winCells.Clear();
        }

        return Player.None;
    }

    private bool HasFive(BoardPoint pt, int dx, int dy, Player pl, HashSet<BoardPoint> wins)
    {
        for (var i = 1; i < 5; i++)
            if (this[pt.Add(dx, dy, i)] != pl)
                return false;

        for (var i = 0; i < 5; i++)
            wins.Add(pt.Add(dx, dy, i));

        return true;
    }

    public override string ToString()
    {
        if (_cells.Count == 0) return "<empty board>";

        GetWinner(out var winCells);

        Func<long, int> xCmp = k => BoardPoint.Unpack(k).X;
        Func<long, int> yCmp = k => BoardPoint.Unpack(k).Y;

        int minX = _cells.Keys.Min(xCmp) - 1,
            maxX = _cells.Keys.Max(xCmp) + 1,
            minY = _cells.Keys.Min(yCmp) - 1,
            maxY = _cells.Keys.Max(yCmp) + 1;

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

public static class StackExtensions
{
    public static Stack<T> Clone<T>(this Stack<T> original)
    {
        var arr = new T[original.Count];
        original.CopyTo(arr, 0);
        Array.Reverse(arr);
        return new Stack<T>(arr);
    }
}