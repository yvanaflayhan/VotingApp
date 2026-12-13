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
            // Polls switched off (IsActive = false) are not counted
            var polls = _db.Polls.AsNoTracking().Where(p => p.IsActive);
            var votes = _db.Votes.AsNoTracking().Where(v => v.Poll!.IsActive);
            // Top polls: only polls that are still open. A finished poll leaves the chart.
            var openVotes = votes.Where(v =>
                v.Poll!.StartDate <= nowUtc && v.Poll.EndDate > nowUtc
            );

            // Most active voters: only the last 30 days
            var since = nowUtc.Date.AddDays(-(DashboardRules.ChartDays - 1));
            var recentVotes = votes.Where(v => v.VotedAt >= since);

            return new AdminDashboard
            {
                TotalUsers = await _db.Users.CountAsync(),
                TotalAdmins = await _db.UserRoles.CountAsync(ur =>
                    _db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Admin)
                ),
                TotalPolls = await polls.CountAsync(),
                TotalVotes = await votes.CountAsync(),
                OpenPolls = await polls.CountAsync(IsOpen(nowUtc)),
                FinishedPolls = await polls.CountAsync(IsFinished(nowUtc)),
                UpcomingPolls = await polls.CountAsync(IsUpcoming(nowUtc)),
                VotesPerDay = await VotesPerDayAsync(votes, nowUtc),
                TopPolls = await TopPollsAsync(openVotes),
                TopVoters = await TopVotersAsync(recentVotes),
                NewUsersPerWeek = await NewUsersPerWeekAsync(nowUtc),
                EndingSoon = await polls
                    .Where(IsOpen(nowUtc))
                    .OrderBy(p => p.EndDate) // the ones ending first come first
                    .Take(DashboardRules.EndingSoonSize)
                    .Select(p => new EndingPoll
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Type = p.Type.ToString(),
                        EndDate = p.EndDate,
                        Votes = _db.Votes.Count(v => v.PollId == p.Id),
                    })
                    .ToListAsync(),
            };
        }

        #endregion

        #region User (used later, for the user dashboard)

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
                    .OrderBy(p => p.EndDate)
                    .Take(DashboardRules.WaitingListSize)
                    .Select(p => new WaitingPoll
                    {
                        Id = p.Id,
                        Title = p.Title,
                        Type = p.Type.ToString(),
                        EndDate = p.EndDate,
                    })
                    .ToListAsync(),
                RecentVotes = await myVotes
                    .Where(v => v.Poll!.IsActive)
                    .OrderByDescending(v => v.VotedAt)
                    .Take(DashboardRules.RecentVotesSize)
                    .Select(v => new RecentVote
                    {
                        PollId = v.PollId,
                        Title = v.Poll!.Title,
                        VotedAt = v.VotedAt,
                        EndDate = v.Poll.EndDate,
                    })
                    .ToListAsync(),
            };
        }

        #endregion

        #region Shared pieces

        // The three states of a poll, written once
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

        // The users who voted the most, biggest first
        private static async Task<ChartSeries> TopVotersAsync(IQueryable<Vote> votes)
        {
            var top = await votes
                .GroupBy(v => new { v.UserId, v.User!.UserName })
                .Select(g => new { g.Key.UserName, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.UserName)
                .Take(DashboardRules.TopVoters)
                .ToListAsync();

            return new ChartSeries(
                top.Select(x => x.UserName ?? "").ToList(),
                top.Select(x => x.Count).ToList()
            );
        }

        #endregion

        // New accounts per week, for the last N weeks
        private async Task<ChartSeries> NewUsersPerWeekAsync(DateTime nowUtc)
        {
            var weeks = DashboardRules.ChartWeeks;
            var first = nowUtc.Date.AddDays(-(7 * weeks - 1));

            // Only the dates come from the database, the weeks are counted here
            var created = await _db
                .Users.AsNoTracking()
                .Where(u => u.CreatedAt >= first)
                .Select(u => u.CreatedAt)
                .ToListAsync();

            var values = new int[weeks];
            foreach (var date in created)
            {
                var week = (int)((date.Date - first).TotalDays / 7);
                if (week >= 0 && week < weeks)
                    values[week]++;
            }

            var labels = Enumerable
                .Range(0, weeks)
                .Select(i => first.AddDays(7 * i).ToString("MMM d", CultureInfo.InvariantCulture))
                .ToList();

            return new ChartSeries(labels, values.ToList());
        }
    }
}
