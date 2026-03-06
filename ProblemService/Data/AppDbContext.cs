using Microsoft.EntityFrameworkCore;
using ProblemService.Models;

namespace ProblemService.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Problem> Problems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cấu hình thêm (nếu cần)
            modelBuilder.Entity<Problem>()
                .Property(p => p.Title)
                .IsRequired()
                .HasMaxLength(200);
        }
    }
}