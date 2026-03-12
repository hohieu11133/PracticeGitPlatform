using GitHubService.Models;
using Microsoft.EntityFrameworkCore;

namespace GitHubService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<GitHubRepoInfo> GitHubRepos { get; set; }
    }
}