namespace PigeMot.Web.Game;

/// <summary>The letters a player has placed for one puzzle, on top of the hints they bought.</summary>
public class Board(PuzzleView puzzle)
{
    private PuzzleView puzzle = puzzle;

    // The index of the tile placed in each slot, or null.
    private int?[] slots = StartingSlots(puzzle);

    public int SlotCount => slots.Length;

    public bool IsFull => !slots.Contains(null);

    /// <summary>True when there is a letter that the player can take back.</summary>
    public bool HasPlacedLetters => Enumerable.Range(0, slots.Length).Any(CanTakeBack);

    public IEnumerable<int> EmptySlots => Enumerable.Range(0, slots.Length).Where(slot => slots[slot] is null);

    public string Answer => string.Concat(slots.Select(tile => tile is { } t ? puzzle.Tiles[t] : ' '));

    public char? LetterAt(int slot) => slots[slot] is { } tile ? puzzle.Tiles[tile] : null;

    public bool IsRevealed(int slot) => puzzle.RevealedTiles.ContainsKey(slot);

    public bool CanTakeBack(int slot) => slots[slot] is not null && !IsRevealed(slot);

    public bool CanPlace(int tile) => !slots.Contains(tile) && !puzzle.RemovedTiles.Contains(tile);

    /// <summary>Puts a tile in the first empty slot. Returns false when that is not possible.</summary>
    public bool Place(int tile)
    {
        var free = Array.IndexOf(slots, null);
        if (free < 0 || !CanPlace(tile))
        {
            return false;
        }
        slots[free] = tile;
        return true;
    }

    public void TakeBack(int slot)
    {
        if (CanTakeBack(slot))
        {
            slots[slot] = null;
        }
    }

    public void Clear() => slots = StartingSlots(puzzle);

    /// <summary>Shows newly bought hints, and keeps the player's letters that still fit.</summary>
    public void Update(PuzzleView updated)
    {
        var placed = slots;
        puzzle = updated;
        slots = StartingSlots(updated);
        for (var slot = 0; slot < slots.Length; slot++)
        {
            if (slots[slot] is null && placed[slot] is { } tile)
            {
                slots[slot] = CanPlace(tile) ? tile : FindSameLetter(tile, placed);
            }
        }
    }

    // A hint can take the very tile the player used, while another tile has the same letter.
    private int? FindSameLetter(int tile, int?[] placed)
    {
        for (var other = 0; other < puzzle.Tiles.Length; other++)
        {
            if (puzzle.Tiles[other] == puzzle.Tiles[tile] && CanPlace(other) && !placed.Contains(other))
            {
                return other;
            }
        }
        return null;
    }

    private static int?[] StartingSlots(PuzzleView puzzle)
    {
        var slots = new int?[puzzle.LetterCount];
        foreach (var (slot, tile) in puzzle.RevealedTiles)
        {
            slots[slot] = tile;
        }
        return slots;
    }
}
