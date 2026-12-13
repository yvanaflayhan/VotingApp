using Microsoft.EntityFrameworkCore;
using Voting_app.Common;
using Voting_app.Data;
using Voting_app.Models;

namespace Voting_app.Services;

public interface IResultsService
{
    Task<PagedResult<PollResultItem>> GetFinishedAsync(
        ResultsRequest request,
        DateTime nowUtc,
        long? userId,
        bool isAdmin
    );
}

public class ResultsService : IResultsService
{
    private readonly ApplicationDbContext _db;

    public ResultsService(ApplicationDbContext db) => _db = db;

    #region Reading

    public async Task<PagedResult<PollResultItem>> GetFinishedAsync(
        ResultsRequest request,
        DateTime nowUtc,
        long? userId,
        bool isAdmin
    )
    {
        // Finished polls of the last KeepDays days, optionally of one type
        var since = nowUtc.AddDays(-ResultsRules.KeepDays);

        var finished = _db.Polls.Where(p => p.IsActive && p.EndDate <= nowUtc && p.EndDate > since);

        if (request.Type != null)
            finished = finished.Where(p => p.Type == request.Type);

        // Admin sees all, a user sees Community polls they voted in, guests see nothing
        if (!isAdmin)
        {
            finished = finished.Where(p => p.Type == PollType.Community);

            finished =
                userId == null
                    ? finished.Where(p => false)
                    : finished.Where(p =>
                        _db.Votes.Any(v => v.PollId == p.Id && v.UserId == userId)
                    );
        }

        var total = await finished.CountAsync();

        // Search on the title
        var filteredQuery = finished;

        if (!string.IsNullOrWhiteSpace(request.SearchPattern))
        {
            filteredQuery = filteredQuery.Where(p =>
                EF.Functions.ILike(p.Title, request.SearchPattern)
            );
        }

        var filtered = await filteredQuery.CountAsync();

        // Polls of this page, newest ending first
        var ordered = filteredQuery.OrderByDescending(p => p.EndDate).ThenBy(p => p.Id);

        var page = await ordered
            .Skip(request.SafeStart)
            .Take(request.SafeLength)
            .Include(p => p.Choices)
            .AsNoTracking()
            .ToListAsync();

        // Votes per choice for all polls of this page
        var counts = await _db.Votes.CountByChoiceAsync(page.Select(p => p.Id).ToList());

        return new PagedResult<PollResultItem>(
            total,
            filtered,
            page.Select(p => ToItem(p, counts, isAdmin)).ToList()
        );
    }

    #endregion

    #region Private methods

    private static PollResultItem ToItem(
        Poll poll,
        IReadOnlyDictionary<int, int> counts,
        bool isAdmin
    )
    {
        var choices = PollResults.Build(poll.Choices, counts);

        PollResults.MarkWinners(choices);

        var total = choices.Sum(c => c.Votes);

        List<OptionResult> shown;

        if (isAdmin)
        {
            shown = choices.OrderByDescending(c => c.Votes).ThenBy(c => c.Text).ToList();
        }
        else
        {
            foreach (var c in choices)
            {
                c.Votes = 0;
                c.Percent = 0;
            }

            shown = choices.OrderBy(c => c.Id).ToList();
        }

        return new PollResultItem
        {
            Id = poll.Id,
            Title = poll.Title,
            Type = poll.Type.ToString(),
            ImageUrl = poll.ImagePath,
            EndedAt = poll.EndDate,
            TotalVotes = isAdmin ? total : 0,
            Choices = shown,
        };
    }

    #endregion
}
