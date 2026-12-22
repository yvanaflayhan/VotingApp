using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Voting_app.Models;

namespace Voting_app.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<long>, long>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Poll> Polls => Set<Poll>();
        public DbSet<Choice> Choices => Set<Choice>();
        public DbSet<Vote> Votes => Set<Vote>();
        public DbSet<PasswordResetCode> PasswordResetCodes => Set<PasswordResetCode>();
        public DbSet<PasswordChangeLog> PasswordChangeLogs => Set<PasswordChangeLog>();

        protected override void OnModelCreating(ModelBuilder builder) //database Rules
        {
            base.OnModelCreating(builder);

            builder.Entity<Poll>(e =>
            {
                e.ToTable(t =>
                {
                    // Poll.Type is a smallint. The database only accepts the two real values.
                    t.HasCheckConstraint("CK_Polls_Type", "\"Type\" IN (0, 1)");

                    // A poll must end after it starts
                    t.HasCheckConstraint("CK_Polls_Dates", "\"EndDate\" > \"StartDate\"");
                });

                // The Results page filters on these two columns
                e.HasIndex(p => new { p.IsActive, p.EndDate });
            });

            // A unique pair (Id, PollId): it exists only so that Votes can point to it
            builder.Entity<Choice>().HasAlternateKey(c => new { c.Id, c.PollId });

            builder.Entity<Vote>(e =>
            {
                // A user can vote once in each poll (if two votes arrive, the database rejects one)
                e.HasIndex(v => new { v.UserId, v.PollId }).IsUnique();

                // The choice must belong to the same poll as the vote.
                // Restrict: a choice cannot be deleted while votes reference it.
                e.HasOne(v => v.Choice)
                    .WithMany()
                    .HasForeignKey(v => new { v.ChoiceId, v.PollId })
                    .HasPrincipalKey(c => new { c.Id, c.PollId })
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
