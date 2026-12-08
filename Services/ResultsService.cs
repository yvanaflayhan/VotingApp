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
        // 1) What this person is ALLOWED to see. The filters below can only narrow it down.
        var since = nowUtc.AddDays(-ResultsRules.KeepDays);
        var allowed = _db.Polls.Where(p => p.IsActive && p.EndDate <= nowUtc && p.EndDate > since);

        // The admin sees all, a user only the Community polls they voted in, a guest nothing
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

        // Only the periods we offer are accepted. Anything else means "everything allowed".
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

        // 3) The order. Votes are counted by the database, so the sort works on ALL the polls, not only this page.
        IOrderedQueryable<Poll> ordered = request.Sort switch
        {
            ResultsSort.MostVotes => filteredQuery
                .OrderByDescending(p => _db.Votes.Count(v => v.PollId == p.Id))
                .ThenByDescending(p => p.EndDate),
            ResultsSort.FewestVotes => filteredQuery
                .OrderBy(p => _db.Votes.Count(v => v.PollId == p.Id))
                .ThenByDescending(p => p.EndDate),
            _ => filteredQuery.OrderByDescending(p => p.EndDate),
        };

        // 4) The polls of this page (with their choices)
        var page = await ordered
            .ThenBy(p => p.Id) // a stable order, needed for paging
            .Skip(request.SafeStart)
            .Take(request.SafeLength)
            .Include(p => p.Choices)
            .AsNoTracking()
            .ToListAsync();

        // Votes per choice for ALL the polls of this page: one query
        var counts = await _db.Votes.CountByChoiceAsync(page.Select(p => p.Id).ToList());

        return new PagedResult<PollResultItem>(
            total,
            filtered,
            page.Select(p => ToItem(p, counts)).ToList()
        );
    }

    #endregion

    #region Private methods

    private static PollResultItem ToItem(Poll poll, IReadOnlyDictionary<int, int> counts)
    {
        var choices = PollResults.Build(poll.Choices, counts);
        PollResults.MarkWinners(choices);

        return new PollResultItem
        {
            Id = poll.Id,
            Title = poll.Title,
            Type = poll.Type.ToString(),
            ImageUrl = poll.ImagePath,
            EndedAt = poll.EndDate,
            TotalVotes = choices.Sum(c => c.Votes),
            Choices = choices.OrderByDescending(c => c.Votes).ThenBy(c => c.Text).ToList(),
        };
    }

    #endregion
}
