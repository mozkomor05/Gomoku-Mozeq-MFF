namespace GomokuMozeq.Core.Models;

public sealed class SearchParameters
{
    public int MaxDepth { get; init; } = 7;
    public int Breadth { get; init; } = 10;
    public int QuiescenceDepth { get; init; } = 0;
    public int MaxThreads { get; init; } = 1;
    public TimeSpan TimeLimit { get; init; } = TimeSpan.FromSeconds(2);

    public static SearchParameters FromDifficulty(AiDifficulty difficulty) => difficulty switch
    {
        AiDifficulty.Easy => new()
        {
            MaxDepth = 3,
            Breadth = 5,
            TimeLimit = TimeSpan.FromSeconds(2)
        },
        AiDifficulty.Medium => new()
        {
            MaxDepth = 5,
            Breadth = 10,
            TimeLimit = TimeSpan.FromSeconds(5)
        },
        AiDifficulty.Hard => new()
        {
            MaxDepth = 7,
            Breadth = 15,
            TimeLimit = TimeSpan.FromSeconds(7)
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