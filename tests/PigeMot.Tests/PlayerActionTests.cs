using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class PlayerActionTests
{
    private static readonly Puzzle Puzzle = new(
        Guid.NewGuid(), "chat", "CHATXXXXXXXX",
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1);

    /// <summary>A data service where the player was given the puzzle and has not solved it.</summary>
    private class FakeData(HttpStatusCode actionStatus) : HttpMessageHandler
    {
        public List<string> Actions { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var entity = request.RequestUri!.AbsolutePath.Split('/')[2];
            if (request.Method == HttpMethod.Post)
            {
                if (entity != "PlayerAction")
                {
                    return new(HttpStatusCode.Created);
                }
                Actions.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
                return new(actionStatus);
            }
            object[] rows = entity switch
            {
                "PlayerPuzzle" => [new { user_id = Guid.Empty, position = 1, puzzle_id = Puzzle.Id }],
                "Puzzle" =>
                [
                    new
                    {
                        id = Puzzle.Id, word = Puzzle.Word, tiles = Puzzle.Tiles, number = 1,
                        image1_id = Puzzle.Image1Id, image2_id = Puzzle.Image2Id,
                        image3_id = Puzzle.Image3Id, image4_id = Puzzle.Image4Id,
                    },
                ],
                _ => [],
            };
            return new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(new { value = rows })) };
        }

        public IEnumerable<string> Kinds => Actions.Select(body => JsonDocument.Parse(body).RootElement.GetProperty("kind").GetString()!);
    }

    private static GameService Game(FakeData data) => new(
        new DataApiClient(new HttpClient(data) { BaseAddress = new Uri("http://data:5000/api/") }),
        Options.Create(new CoinOptions()), NullLogger<GameService>.Instance);

    [Fact]
    public async Task Showing_the_puzzle_is_recorded()
    {
        var data = new FakeData(HttpStatusCode.Created);

        await Game(data).GetCurrentAsync(Guid.Empty);

        Assert.Equal([PlayerAction.Opened], data.Kinds);
    }

    [Fact]
    public async Task A_wrong_answer_is_recorded_without_what_was_typed()
    {
        var data = new FakeData(HttpStatusCode.Created);

        Assert.Null(await Game(data).TrySolveAsync(Guid.Empty, Puzzle.Id, "TACH"));

        Assert.Equal([PlayerAction.Wrong], data.Kinds);
        Assert.DoesNotContain("TACH", data.Actions.Single());
    }

    [Fact]
    public async Task A_right_answer_and_a_hint_are_recorded()
    {
        var data = new FakeData(HttpStatusCode.Created);

        await Game(data).RevealLetterAsync(Guid.Empty, Puzzle.Id, [0]);
        await Game(data).TrySolveAsync(Guid.Empty, Puzzle.Id, "CHAT");

        Assert.Equal([PlayerAction.Hint, PlayerAction.Solved], data.Kinds);
    }

    [Fact]
    public async Task The_game_goes_on_when_an_action_cannot_be_recorded()
    {
        var data = new FakeData(HttpStatusCode.InternalServerError);

        var solved = await Game(data).TrySolveAsync(Guid.Empty, Puzzle.Id, "CHAT");

        Assert.Equal("chat", solved?.Word);
    }
}
