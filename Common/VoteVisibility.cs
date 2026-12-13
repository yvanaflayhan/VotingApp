using Voting_app.Models;

namespace Voting_app.Common
{
    public static class VoteVisibility
    {
        // The same choices, but with no numbers. Votes and Percent stay 0.
        // Sorted by id, so the order cannot show who is winning.
        public static List<OptionResult> Hide(IEnumerable<OptionResult> options) =>
            options
                .OrderBy(o => o.Id)
                .Select(o => new OptionResult
                {
                    Id = o.Id,
                    Text = o.Text,
                    ImageUrl = o.ImageUrl,
                })
                .ToList();
    }
}
