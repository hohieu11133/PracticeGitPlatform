using Confluent.Kafka;
using GitHubService.Data;
using GitHubService.Models;
using Octokit;
using System.Text.Json;

namespace GitHubService.Services
{
    public class KafkaConsumerService : BackgroundService
    {
        private readonly ILogger<KafkaConsumerService> _logger;
        private readonly string _bootstrapServers = "localhost:29092";
        private readonly string _topic = "problem-created";
        private readonly string _groupId = "github-integration-group";

        // Vũ khí bí mật: Dùng ScopeFactory để gọi DbContext trong Background Service
        private readonly IServiceScopeFactory _scopeFactory;

        public KafkaConsumerService(ILogger<KafkaConsumerService> logger, IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _ = Task.Run(() => StartConsumerLoop(stoppingToken), stoppingToken);
            return Task.CompletedTask;
        }

        private async void StartConsumerLoop(CancellationToken stoppingToken)
        {
            var config = new ConsumerConfig
            {
                BootstrapServers = _bootstrapServers,
                GroupId = _groupId,
                AutoOffsetReset = AutoOffsetReset.Earliest
            };

            using var consumer = new ConsumerBuilder<Ignore, string>(config).Build();
            consumer.Subscribe(_topic);

            _logger.LogInformation(">>> [GITHUB SERVICE] Đã bật bộ đàm! Đang lắng nghe topic: {Topic} <<<", _topic);

            var githubClient = new GitHubClient(new ProductHeaderValue("PracticeLabPlatform"));

            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    try
                    {
                        var consumeResult = consumer.Consume(stoppingToken);
                        if (consumeResult != null)
                        {
                            var message = consumeResult.Message.Value;
                            using var jsonDoc = JsonDocument.Parse(message);
                            var root = jsonDoc.RootElement;

                            if (root.TryGetProperty("ProblemId", out var idElement) &&
                                root.TryGetProperty("GitHubRepoUrl", out var urlElement))
                            {
                                var problemIdString = idElement.GetString();
                                var repoUrl = urlElement.GetString();

                                if (Guid.TryParse(problemIdString, out Guid problemId) && !string.IsNullOrWhiteSpace(repoUrl) && repoUrl.Contains("github.com"))
                                {
                                    var parts = repoUrl.TrimEnd('/').Split('/');
                                    if (parts.Length >= 2)
                                    {
                                        var owner = parts[parts.Length - 2];
                                        var repoName = parts[parts.Length - 1];

                                        if (repoName.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
                                            repoName = repoName.Substring(0, repoName.Length - 4);

                                        _logger.LogInformation($"[GITHUB SERVICE] Đang kéo data từ GitHub cho: {owner}/{repoName}...");

                                        var repoInfo = await githubClient.Repository.Get(owner, repoName);

                                        // --- KHÚC NÀY LÀ ĐỂ LƯU VÀO DATABASE ---
                                        using (var scope = _scopeFactory.CreateScope())
                                        {
                                            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                                            var newRepoRecord = new GitHubRepoInfo
                                            {
                                                Id = Guid.NewGuid(),
                                                ProblemId = problemId,
                                                Owner = owner,
                                                RepoName = repoName,
                                                Stars = repoInfo.StargazersCount,
                                                Language = repoInfo.Language,
                                                Url = repoUrl,
                                                FetchedAt = DateTime.UtcNow
                                            };

                                            dbContext.GitHubRepos.Add(newRepoRecord);
                                            await dbContext.SaveChangesAsync();

                                            // Dòng log mới sẽ hiện ra ở đây:
                                            _logger.LogInformation($">>> [THÀNH CÔNG] Đã lưu SQL Server! ProblemId: {problemId} | Stars: {repoInfo.StargazersCount}");
                                        }
                                        // ------------------------------------------
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"[LỖI XỬ LÝ] {ex.Message}");
                    }
                }
            }
            catch (OperationCanceledException)
            {
                consumer.Close();
            }
        }
    }
}