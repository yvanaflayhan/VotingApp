using Microsoft.EntityFrameworkCore;
using Voting_app.Data;
using Voting_app.Models;

namespace Voting_app.Services
{
    public interface IPasswordLogService
    {
        Task LogAsync(long userId, string source);
        Task<DataTableResponse<PasswordChangeItem>> GetListAsync(DataTableRequest request);
    }

    public class PasswordLogService : IPasswordLogService
    {
        private readonly ApplicationDbContext _db;

        public PasswordLogService(ApplicationDbContext db) => _db = db;

        public async Task LogAsync(long userId, string source)
        {
            Console.WriteLine($"PASSWORD LOG: user {userId}, source {source}");
            _db.PasswordChangeLogs.Add(new PasswordChangeLog { UserId = userId, Source = source });
            await _db.SaveChangesAsync();
        }

        public async Task<DataTableResponse<PasswordChangeItem>> GetListAsync(
            DataTableRequest request
        )
        {
            var query = _db.PasswordChangeLogs.AsNoTracking();
            var total = await query.CountAsync();

            if (request.SearchPattern is { } term)
                query = query.Where(l =>
                    EF.Functions.ILike(l.User!.UserName!, term)
                    || EF.Functions.ILike(l.User.FullName, term)
                );

            var filtered = await query.CountAsync();

            var rows = await query
                .OrderByDescending(l => l.ChangedAt) // newest first
                .ThenByDescending(l => l.Id)
                .Skip(request.SafeStart)
                .Take(request.SafeLength)
                .Select(l => new PasswordChangeItem
                {
                    UserId = l.UserId,
                    UserName = l.User!.UserName ?? "",
                    FullName = l.User.FullName,
                    Email = l.User.Email ?? "",
                    ProfileImagePath = l.User.ProfileImagePath,
                    Source = l.Source,
                    ChangedAt = l.ChangedAt,
                })
                .ToListAsync();

            return new DataTableResponse<PasswordChangeItem>
            {
                Draw = request.Draw,
                RecordsTotal = total,
                RecordsFiltered = filtered,
                Data = rows,
            };
        }
    }
}
