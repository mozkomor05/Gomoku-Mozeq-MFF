namespace GomokuMozeq.Core.Models;

public sealed class SearchParameters
{
    public int MaxDepth { get; init; } = 6;
    public int Breadth { get; init; } = 10;
    public int QuiescenceDepth { get; init; } = 10;
    public int MaxThreads { get; init; } = 1;
    public TimeSpan TimeLimit { get; init; } = TimeSpan.FromSeconds(2);

    public static SearchParameters FromDifficulty(AiDifficulty difficulty) => difficulty switch
    {
        AiDifficulty.Easy => new()
        {
            MaxDepth = 4,
            Breadth = 7,
            QuiescenceDepth = 6,
            TimeLimit = TimeSpan.FromSeconds(2)
        },
        AiDifficulty.Medium => new()
        {
            MaxDepth = 5,
            Breadth = 10,
            QuiescenceDepth = 7,
            TimeLimit = TimeSpan.FromSeconds(5)
        },
        AiDifficulty.Hard => new()
        {
            MaxDepth = 6,
            Breadth = 10,
            QuiescenceDepth = 10,
            TimeLimit = TimeSpan.FromSeconds(10)
        },
        _ => throw new ArgumentOutOfRangeException(nameof(difficulty), difficulty, null)
    };
}

public enum AiDifficulty
{
    Easy,
    Medium,
    Hard
}