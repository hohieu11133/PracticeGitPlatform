using GitHubService.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
namespace GitHubService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GitHubController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<GitHubController> _logger;
        // Cập nhật Constructor để nhận thêm ILogger
        public GitHubController(AppDbContext context, ILogger<GitHubController> logger)
        {
            _context = context;
            _logger = logger;
        }
        // GET: api/github/{problemId}
        [HttpGet("{problemId}")]
        public async Task<IActionResult> GetRepoInfo(Guid problemId)
        {
            // Tìm thông tin repo dựa vào ProblemId
            var repoInfo = await _context.GitHubRepos
                .FirstOrDefaultAsync(g => g.ProblemId == problemId);

            if (repoInfo == null)
            {
                // Nếu Kafka đang xử lý chưa xong hoặc không có link GitHub, trả về 404
                return NotFound(new { message = "Chưa có thông tin GitHub cho bài toán này, hoặc hệ thống đang xử lý..." });
            }

            return Ok(repoInfo);
        }

        [HttpPost("webhook")]
        public IActionResult ReceiveGitHubWebhook([FromBody] JsonElement payload)
        {
            // GitHub sẽ lén nhét tên hành động (push, pull_request,...) vào Header này
            Request.Headers.TryGetValue("X-GitHub-Event", out var eventName);

            _logger.LogInformation($"\n>>> [WEBHOOK] Nhận tín hiệu từ GitHub! Loại sự kiện: {eventName}");

            try
            {
                // KỊCH BẢN 1: Người dùng gõ lệnh 'git push'
                if (eventName == "push")
                {
                    // Bóc tách JSON để tìm tên nhánh (branch)
                    var refString = payload.GetProperty("ref").GetString();
                    var branchName = refString?.Replace("refs/heads/", ""); // Chuyển 'refs/heads/main' thành 'main'

                    // Tìm tên người dùng vừa gõ lệnh
                    var pusherName = payload.GetProperty("pusher").GetProperty("name").GetString();

                    _logger.LogInformation($">>> [CHẤM ĐIỂM] User '{pusherName}' vừa push code lên nhánh '{branchName}'.");

                    // (Sắp tới: Code lưu điểm số vào Database sẽ nằm ở đây)
                }
                // KỊCH BẢN 2: Người dùng tạo Pull Request (PR)
                else if (eventName == "pull_request")
                {
                    var action = payload.GetProperty("action").GetString(); // VD: opened, closed
                    var prTitle = payload.GetProperty("pull_request").GetProperty("title").GetString();

                    _logger.LogInformation($">>> [CHẤM ĐIỂM] Pull Request '{prTitle}' vừa chuyển trạng thái thành: {action}.");
                }
                else
                {
                    _logger.LogInformation(">>> [WEBHOOK] Sự kiện này bỏ qua, không chấm điểm.");
                }

                return Ok(new { message = "Hệ thống đã nhận lệnh và đang chấm điểm!" });
            }
            catch (Exception ex)
            {
                _logger.LogError($"[LỖI WEBHOOK] Dữ liệu GitHub gửi về không đúng chuẩn: {ex.Message}");
                return BadRequest("Payload không hợp lệ");
            }
        }
    }
}