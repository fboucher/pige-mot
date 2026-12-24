using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class HintTests
{
    // Tiles:                                    0123456789AB
    private static readonly Puzzle Puzzle = new(
        Guid.NewGuid(), new(2026, 12, 24), "Étoile", "EXOTEEILSRNA",
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static PuzzleView View(params int[] letterIndexes) =>
        GameService.ToView(Puzzle, solved: false, [.. letterIndexes.Select(i => new Hint(Guid.Empty, Puzzle.Id, i, 30))]);

    [Fact]
    public void Without_hints_nothing_is_revealed()
    {
        var view = View();

        Assert.Null(view.Word);
        Assert.Empty(view.RevealedTiles);
        Assert.Empty(view.RemovedTiles);
    }

    [Fact]
    public void A_revealed_letter_is_the_right_one_and_the_only_one()
    {
        var view = View(2);

        var (slot, tile) = Assert.Single(view.RevealedTiles);
        Assert.Equal(2, slot);
        Assert.Equal('O', view.Tiles[tile]);
        Assert.Null(view.Word);
    }

    [Fact]
    public void Removing_wrong_letters_leaves_exactly_the_answer()
    {
        var view = View(Hint.WrongLetters);

        var left = view.Tiles.Where((_, tile) => !view.RemovedTiles.Contains(tile)).Order();
        Assert.Equal("ETOILE".Order(), left);
    }

    [Fact]
    public void Revealing_every_letter_never_uses_a_removed_tile()
    {
        var view = View(Hint.WrongLetters, 0, 1, 2, 3, 4, 5);

        Assert.Equal("ETOILE", new Board(view).Answer);
        Assert.Empty(view.RevealedTiles.Values.Intersect(view.RemovedTiles));
    }

    [Fact]
    public void A_revealed_letter_cannot_be_taken_back_or_cleared()
    {
        var board = new Board(View(0));
        board.Place(3);

        board.TakeBack(0);
        board.Clear();

        Assert.Equal("E     ", board.Answer);
        Assert.False(board.HasPlacedLetters);
    }

    [Fact]
    public void A_hint_keeps_the_letters_already_placed()
    {
        var board = new Board(View());
        board.Place(4); // An E, in the first slot
        board.Place(3); // T

        board.Update(View(2));

        Assert.Equal("ETO   ", board.Answer);
        Assert.Equal([3, 4, 5], board.EmptySlots);
    }

    [Fact]
    public void A_placed_letter_moves_to_another_tile_when_the_hint_needs_its_own()
    {
        var board = new Board(View());
        board.Place(1); // X, in the first slot
        board.Place(0); // The E that the hint uses for the first slot

        board.Update(View(0));

        Assert.Equal("EE    ", board.Answer);
        Assert.False(board.CanPlace(0));
        Assert.True(board.CanPlace(1));
    }

    [Fact]
    public void Removed_letters_leave_the_slots_and_cannot_be_placed()
    {
        var board = new Board(View());
        board.Place(1); // X
        board.Place(3); // T

        board.Update(View(Hint.WrongLetters));

        Assert.Equal(" T    ", board.Answer);
        Assert.False(board.Place(1));
    }
}
