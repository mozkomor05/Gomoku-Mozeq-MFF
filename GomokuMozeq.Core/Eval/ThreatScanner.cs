using System.Runtime.CompilerServices;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

internal static class ThreatScanner
{
    private static readonly (sbyte dx, sbyte dy)[] Dirs = [(1, 0), (0, 1), (1, 1), (1, -1)];

    public static void SummarizeThreats(BoardThreatSummary summary, IReadOnlyBoardState board, Move move)
    {
        // Maximum sequence length is 11 (5 + centre + 5)
        Span<Player> line = stackalloc Player[11];
        var (pt, pl) = move;

        foreach (var (dx, dy) in Dirs)
        {
            for (var i = -5; i < 6; i++)
            {
                line[i + 5] = board[pt.Add(dx, dy, i)];
            }

            Scan(line, ref summary[Player.X], Player.X);
            Scan(line, ref summary[Player.O], Player.O);

            // revert to before the move took place
            line[5] = Player.None;

            Scan(line, ref summary[Player.X], Player.X, add: false);
            Scan(line, ref summary[Player.O], Player.O, add: false);
        }
    }

    /// <summary>
    /// Scan threats for player to ThreatSet at a board position 
    /// </summary>
    /// <param name="ts">ThreatSet to add threats to</param>
    /// <param name="board">Game Board</param>
    /// <param name="pt">Point to analyze</param>
    /// <param name="pl">Player threats will be analyzed for</param>
    public static void ScanThreats(ref ThreatSet ts, IReadOnlyBoardState board, BoardPoint pt, Player pl)
    {
        // Maximum sequence length is 11 (5 + centre + 5)
        Span<Player> line = stackalloc Player[11];

        foreach (var (dx, dy) in Dirs)
        {
            const int centreIdx = 5;
            line[centreIdx] = pl;

            // build the two half-lines
            FillHalf(line, board, pt, pl, centreIdx, -dx, -dy, true);
            FillHalf(line, board, pt, pl, centreIdx, dx, dy, false);

            Scan(line, ref ts, pl);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void FillHalf(Span<Player> buf, IReadOnlyBoardState board, BoardPoint origin, Player player, int centreIdx,
        int dx,
        int dy, bool toLeft)
    {
        var emptyCnt = player != Player.None ? 0 : 1;
        var written = 0;

        for (var step = 1; step <= 5; ++step)
        {
            var val = board[origin.Add(dx, dy, step)];
            ++written;

            var idx = toLeft ? centreIdx - written : centreIdx + written;
            buf[idx] = val;

            if (val == Player.None)
            {
                if (++emptyCnt > 1) break; // second empty ⇒ stop
            }
            else if (val != player)
            {
                break; // opponent stone ⇒ stop
            }
        }
    }

    // Scans relevant threats in a line
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Scan(ReadOnlySpan<Player> line, ref ThreatSet ts, Player pl, bool add = true)
    {
        int i = 0, n = line.Length;
        while (i < n)
        {
            while (i < n && line[i] != pl) i++;
            if (i == n) break;

            // Start of a potential sequence
            int s = i, e = i;
            var poked = false;

            // End of the contiguous sequence
            while (e + 1 < n && line[e + 1] == pl) e++;
            var len = e - s + 1;

            if (len >= 5)
            {
                Apply(ref ts, ThreatType.Five, add);
                i = e + 1;
                continue;
            }

            // Check for poked sequences
            var j = e + 1;
            if (j + 1 < n && line[j] == 0 && line[j + 1] == pl)
            {
                int inLine = 1, k = j + 1;
                while (k + 1 < n && line[k + 1] == pl)
                {
                    k++;
                    inLine++;
                }

                if (inLine >= 5)
                {
                    Apply(ref ts, ThreatType.Five, add);
                    i = k + 1;
                    continue;
                }

                poked = true;
                len += inLine;
                e = k;
            }

            var leftBlocked = s == 0 || line[s - 1] != 0;
            var rightBlocked = e == n - 1 || line[e + 1] != 0;
            var blocked = leftBlocked || rightBlocked;

            // Blocked unpoked sequence is not a threat
            if (len >= 2 && (!blocked || poked))
                Apply(ref ts, ThreatTypeExtension.From(len, blocked, poked), add);

            i = e + 1;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Apply(ref ThreatSet ts, ThreatType t, bool add)
    {
        if (add) ts.Add(t);
        else ts.Remove(t);
    }
}