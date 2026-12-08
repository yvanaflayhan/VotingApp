namespace Voting_app.Models;

public enum ResultsSort
{
    Newest = 0,
    MostVotes = 1,
    FewestVotes = 2,
}

public class ResultsRequest : DataTableRequest
{
    public PollType? Type { get; set; }

    // "Ended in the last N days". The service only accepts the values of ResultsRules.Periods.
    public int? Days { get; set; }

    public ResultsSort Sort { get; set; }
}

public record PagedResult<T>(int Total, int Filtered, List<T> Items);

public class PollResultItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string? ImageUrl { get; set; }
    public DateTime EndedAt { get; set; }
    public int TotalVotes { get; set; }
    public List<OptionResult> Choices { get; set; } = new();
}
