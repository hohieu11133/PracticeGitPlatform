namespace GitHubService.Models
{
    public class GitHubRepoInfo
    {
        public Guid Id { get; set; }
        public Guid ProblemId { get; set; } // Liên kết với Câu hỏi bên ProblemService
        public string Owner { get; set; } = string.Empty;
        public string RepoName { get; set; } = string.Empty;
        public int Stars { get; set; }
        public string? Language { get; set; }
        public string Url { get; set; } = string.Empty;
        public DateTime FetchedAt { get; set; }
    }
}