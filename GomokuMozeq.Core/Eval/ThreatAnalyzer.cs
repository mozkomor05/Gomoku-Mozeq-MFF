using System.Collections.Concurrent;
using GomokuMozeq.Core.Models;

namespace GomokuMozeq.Core.Eval;

internal sealed class ThreatAnalyzer : IBoardObserver
{
    private readonly ConcurrentDictionary<ulong, BoardThreatSummary> _summaryCache = new();

    public void OnMoveApplied(IScanningBoardState newState, Move mv)
    {
        if (_summaryCache.ContainsKey(newState.Hash)) return;
        
        var lastHash = newState.LastHash;
        var summary = lastHash.HasValue && lastHash != 0
            ? _summaryCache[lastHash.Value].Clone()
            : new BoardThreatSummary();
        
        ThreatScanner.SummarizeThreats(summary, newState, mv);
        
        _summaryCache[newState.Hash] = summary;
    }
    
    public BoardThreatSummary GetSummary(IReadOnlyBoardState b) => _summaryCache[b.Hash];

    /// <summary>
    /// Scan threats for player at a board position 
    /// </summary>
    /// <param name="board">Game Board</param>
    /// <param name="pt">Point to analyze</param>
    /// <param name="pl">Player threats will be analyzed for</param>
    public ThreatSet GetThreatsAt(IReadOnlyBoardState board, BoardPoint pt, Player pl)
    {
        var ts = new ThreatSet();
        ThreatScanner.ScanThreats(ref ts, board, pt, pl);
        return ts;
    }
}