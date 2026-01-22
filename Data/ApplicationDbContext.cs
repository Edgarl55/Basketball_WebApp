using Basketball_WebApp.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Basketball_WebApp.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Continent> Continents { get; set; }
        public DbSet<Country> Countries { get; set; }
        public DbSet<League> Leagues { get; set; }
        public DbSet<Team> Teams { get; set; }
        public DbSet<Season> Seasons { get; set; }
        public DbSet<TeamStanding> TeamStandings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Continent-Country relationship
            modelBuilder.Entity<Country>()
                .HasOne(c => c.Continent)
                .WithMany(cn => cn.Countries)
                .HasForeignKey(c => c.ContinentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure Country-League relationship
            modelBuilder.Entity<League>()
                .HasOne(l => l.Country)
                .WithMany(c => c.Leagues)
                .HasForeignKey(l => l.CountryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure League-Team relationship
            modelBuilder.Entity<Team>()
                .HasOne(t => t.League)
                .WithMany(l => l.Teams)
                .HasForeignKey(t => t.LeagueId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure Team-TeamStanding relationship
            modelBuilder.Entity<TeamStanding>()
                .HasOne(ts => ts.Team)
                .WithMany(t => t.Standings)
                .HasForeignKey(ts => ts.TeamId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure Season-TeamStanding relationship
            modelBuilder.Entity<TeamStanding>()
                .HasOne(ts => ts.Season)
                .WithMany(s => s.Standings)
                .HasForeignKey(ts => ts.SeasonId)
                .OnDelete(DeleteBehavior.Cascade);

            // Add indexes for better query performance
            modelBuilder.Entity<Country>()
                .HasIndex(c => c.ContinentId);

            modelBuilder.Entity<League>()
                .HasIndex(l => l.CountryId);

            modelBuilder.Entity<Team>()
                .HasIndex(t => t.LeagueId);

            modelBuilder.Entity<TeamStanding>()
                .HasIndex(ts => new { ts.TeamId, ts.SeasonId });
        }
    }
}