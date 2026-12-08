namespace Voting_app.Models
{
    // What every chart needs: the names (Labels) and the numbers (Values)
    public record ChartSeries(List<string> Labels, List<int> Values);

    // A poll in the list "waiting for my vote"
    public class WaitingPoll
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public DateTime EndDate { get; set; }
    }

    public class AdminDashboard
    {
        // The four number cards
        public int TotalUsers { get; set; }
        public int TotalPolls { get; set; }
        public int TotalVotes { get; set; }
        public int OpenPolls { get; set; }
        public int TotalAdmins { get; set; }

        // The charts
        public ChartSeries VotesPerDay { get; set; } = new(new(), new());
        public ChartSeries TopPolls { get; set; } = new(new(), new());
        public ChartSeries ByType { get; set; } = new(new(), new());
        public ChartSeries ByStatus { get; set; } = new(new(), new());
    }

    public class UserDashboard
    {
        public int MyPolls { get; set; }
        public int MyVotes { get; set; }
        public int VotesOnMyPolls { get; set; }
        public int WaitingForMe { get; set; }

        public ChartSeries MyActivity { get; set; } = new(new(), new());
        public ChartSeries VotesPerMyPoll { get; set; } = new(new(), new());
        public ChartSeries MyPollsByStatus { get; set; } = new(new(), new());
        public List<WaitingPoll> WaitingList { get; set; } = new();
    }
}
