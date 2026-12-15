namespace Voting_app.Common
{
    public static class DashboardRules
    {
        public const int ChartDays = 30; // the daily chart shows the last 30 days
        public const int ChartWeeks = 12; // the weekly chart shows the last 12 weeks
        public const int TopPolls = 5; // the bar charts show the 5 biggest
        public const int TopVoters = 5;
        public const int EndingSoonSize = 5; // the list "polls ending soon"
        public const int WaitingListSize = 5; // (user dashboard, later)
        public const int RecentVotesSize = 5; // the list "my recent votes"
    }
}
