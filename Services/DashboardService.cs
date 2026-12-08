using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Voting_app.Common;
using Voting_app.Data;
using Voting_app.Models;

namespace Voting_app.Services
{
    public interface IDashboardService
    {
        Task<AdminDashboard> GetAdminAsync(DateTime nowUtc);
        Task<UserDashboard> GetUserAsync(long userId, DateTime nowUtc);
    }

    public class DashboardService : IDashboardService
    {
        private readonly ApplicationDbContext _db;

        public DashboardService(ApplicationDbContext db)
        {
            _db = db;
        }

        #region Admin

        public async Task<AdminDashboard> GetAdminAsync(DateTime nowUtc)
        {
            var polls = _db.Polls.AsNoTracking().Where(p => p.IsActive);
            var votes = _db.Votes.AsNoTracking().Where(v => v.Poll!.IsActive);

            var community = await polls.CountAsync(p => p.Type == PollType.Community);
            var awards = await polls.CountAsync(p => p.Type == PollType.Awards);

            return new AdminDashboard
            {
                TotalUsers = await _db.Users.CountAsync(),
                TotalAdmins = await _db.UserRoles.CountAsync(ur =>
                    _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Admin)
                ),
                TotalPolls = community + awards,
                TotalVotes = await votes.CountAsync(),
                OpenPolls = await polls.CountAsync(IsOpen(nowUtc)),
                VotesPerDay = await VotesPerDayAsync(votes, nowUtc),
                TopPolls = await TopPollsAsync(votes),
                ByType = new ChartSeries(
                    new List<string> { "Community", "Awards" },
                    new List<int> { community, awards }
                ),
                ByStatus = await StatusAsync(polls, nowUtc),
            };
        }

        #endregion

        #region User

        public async Task<UserDashboard> GetUserAsync(long userId, DateTime nowUtc)
        {
            var myPolls = _db.Polls.AsNoTracking().Where(p => p.IsActive && p.CreatorId == userId);
            var myVotes = _db.Votes.AsNoTracking().Where(v => v.UserId == userId);
            var votesOnMine = _db
                .Votes.AsNoTracking()
                .Where(v => v.Poll!.IsActive && v.Poll.CreatorId == userId);

            // Open polls of other people where I have not voted yet
            var waiting = _db
                .Polls.AsNoTracking()
                .Where(IsOpen(nowUtc))
                .Where(p => p.IsActive && p.CreatorId != userId)
                .Where(p => !_db.Votes.Any(v => v.PollId == p.Id && v.UserId == userId));

            return new UserDashboard
            {
                MyPolls = await myPolls.CountAsync(),
                MyVotes = await myVotes.CountAsync(),
                VotesOnMyPolls = await votesOnMine.CountAsync(),
                WaitingForMe = await waiting.CountAsync(),
                MyActivity = await VotesPerDayAsync(myVotes, nowUtc),
                VotesPerMyPoll = await TopPollsAsync(votesOnMine),
                MyPollsByStatus = await StatusAsync(myPolls, nowUtc),
                WaitingList = await waiting
                    .OrderBy(p => p.EndDate) // the ones ending soon come first
                    .Take(DashboardRules.WaitingListSize)
                    .Select(p => new WaitingPoll
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Type = p.Type.ToString(),
                        EndDate = p.EndDate,
                    })
                    .ToListAsync(),
            };
        }

        #endregion

        #region Shared pieces

        // The three states of a poll, written once (the same rule as the poll cards)
        private static Expression<Func<Poll, bool>> IsOpen(DateTime now) =>
            p => p.StartDate <= now && p.EndDate > now;

        private static Expression<Func<Poll, bool>> IsFinished(DateTime now) =>
            p => p.EndDate <= now;

        private static Expression<Func<Poll, bool>> IsUpcoming(DateTime now) =>
            p => p.StartDate > now;

        private static async Task<ChartSeries> StatusAsync(IQueryable<Poll> polls, DateTime now) =>
            new ChartSeries(
                new List<string> { "Open", "Finished", "Upcoming" },
                new List<int>
                {
                    await polls.CountAsync(IsOpen(now)),
                    await polls.CountAsync(IsFinished(now)),
                    await polls.CountAsync(IsUpcoming(now)),
                }
            );

        // One number per day for the last N days. Days without votes show 0.
        private static async Task<ChartSeries> VotesPerDayAsync(
            IQueryable<Vote> votes,
            DateTime nowUtc
        )
        {
            var first = nowUtc.Date.AddDays(-(DashboardRules.ChartDays - 1));

            var perDay = await votes
                .Where(v => v.VotedAt >= first)
                .GroupBy(v => v.VotedAt.Date)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToListAsync();

            var counts = perDay.ToDictionary(x => x.Day.Date, x => x.Count);

            var labels = new List<string>();
            var values = new List<int>();
            for (var i = 0; i < DashboardRules.ChartDays; i++)
            {
                var day = first.AddDays(i);
                labels.Add(day.ToString("MMM d", CultureInfo.InvariantCulture));
                values.Add(counts.GetValueOrDefault(day.Date));
            }

            return new ChartSeries(labels, values);
        }

        // The polls with the most votes, biggest first
        private static async Task<ChartSeries> TopPollsAsync(IQueryable<Vote> votes)
        {
            var top = await votes
                .GroupBy(v => new { v.PollId, v.Poll!.Title })
                .Select(g => new { g.Key.Title, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Title)
                .Take(DashboardRules.TopPolls)
                .ToListAsync();

            return new ChartSeries(
                top.Select(x => x.Title).ToList(),
                top.Select(x => x.Count).ToList()
            );
        }

        #endregion
    }
}
