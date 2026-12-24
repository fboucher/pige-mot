namespace PigeMot.Web.Game;

public class CoinOptions
{
    /// <summary>Coins given to a new player.</summary>
    public int Start { get; set; } = 200;

    /// <summary>Coins earned for each solved puzzle.</summary>
    public int Solve { get; set; } = 10;

    /// <summary>Price of revealing one letter.</summary>
    public int RevealLetter { get; set; } = 30;

    /// <summary>Price of removing all the wrong letters.</summary>
    public int RemoveWrongLetters { get; set; } = 40;
}
