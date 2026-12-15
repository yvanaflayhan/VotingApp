namespace Voting_app.Common;

public static class ResultsRules
{
    // A finished poll stays on the Results page for this number of days
    public const int KeepDays = 30;

    // The periods the filter offers (days). KeepDays is the biggest one.
    public static readonly int[] Periods = { 7, 14, KeepDays };
}
