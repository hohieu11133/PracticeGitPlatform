namespace ProblemService.Models
{
    public class Problem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? GitHubRepoUrl { get; set; } // Liên kết tới GitHub [cite: 24]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid UserId { get; set; } // ID người tạo từ Auth Service [cite: 22]
    }
}