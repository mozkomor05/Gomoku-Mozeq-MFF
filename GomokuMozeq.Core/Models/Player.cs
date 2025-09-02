using System.Runtime.CompilerServices;

namespace GomokuMozeq.Core.Models;

public enum Player : sbyte
{
    None = 0,
    X = 1,
    O = -1
}

public static class PlayerExtensions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Player Opponent(this Player player)
        => (Player)((sbyte)player * -1);
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static sbyte Sign(this Player player)
        => (sbyte)player;

    public static char ToChar(this Player player)
    {
        return player switch
        {
            Player.X => 'X',
            Player.O => 'O',
            _ => '.',
        };
    }
}