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

            //User can vote once in each poll
            builder.Entity<Vote>().HasIndex(v => new { v.UserId, v.PollId }).IsUnique(); //if two vote the database rejected

            //Prevent deleting a choice while votes reference it
            builder
                .Entity<Vote>()
                .HasOne(v => v.Choice)
                .WithMany()
                .HasForeignKey(v => v.ChoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
