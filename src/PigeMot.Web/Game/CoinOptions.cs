namespace PigeMot.Web.Game;

public class CoinOptions
{
    /// <summary>Coins given to a new player.</summary>
    public int Start { get; set; } = 200;

    /// <summary>Coins earned for each solved puzzle.</summary>
    public int Solve { get; set; } = 10;
}
