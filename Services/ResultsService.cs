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
        // 1) What this person is ALLOWED to see. The filters can only narrow it down.
        var since = nowUtc.AddDays(-ResultsRules.KeepDays);
        var allowed = _db.Polls.Where(p => p.IsActive && p.EndDate <= nowUtc && p.EndDate > since);

        if (!isAdmin)
        {
            allowed = allowed.Where(p => p.Type == PollType.Community);

            allowed =
                userId == null
                    ? allowed.Where(p => false)
                    : allowed.Where(p =>
                        _db.Votes.Any(v => v.PollId == p.Id && v.UserId == userId)
                    );
        }

        var total = await allowed.CountAsync();

        // 2) The filters the person chose
        var filteredQuery = allowed;

        if (request.Type != null)
            filteredQuery = filteredQuery.Where(p => p.Type == request.Type);

        if (request.Days is { } days && ResultsRules.Periods.Contains(days))
        {
            var from = nowUtc.AddDays(-days);
            filteredQuery = filteredQuery.Where(p => p.EndDate > from);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchPattern))
            filteredQuery = filteredQuery.Where(p =>
                EF.Functions.ILike(p.Title, request.SearchPattern)
            );

        var filtered = await filteredQuery.CountAsync();

        // 3) The order. Users can only sort by newest, because sorting by votes would reveal the ranking.
        var sort = isAdmin ? request.Sort : ResultsSort.Newest;

        IOrderedQueryable<Poll> ordered = sort switch
        {
            ResultsSort.MostVotes => filteredQuery
                .OrderByDescending(p => _db.Votes.Count(v => v.PollId == p.Id))
                .ThenByDescending(p => p.EndDate),
            ResultsSort.FewestVotes => filteredQuery
                .OrderBy(p => _db.Votes.Count(v => v.PollId == p.Id))
                .ThenByDescending(p => p.EndDate),
            _ => filteredQuery.OrderByDescending(p => p.EndDate),
        };

        // 4) The polls of this page
        var page = await ordered
            .ThenBy(p => p.Id)
            .Skip(request.SafeStart)
            .Take(request.SafeLength)
            .Include(p => p.Choices)
            .AsNoTracking()
            .ToListAsync();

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
            // Users see the winner, but never the numbers (IsWinner stays)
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
