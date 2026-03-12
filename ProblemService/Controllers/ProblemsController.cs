using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProblemService.Data;
using ProblemService.Models;
using ProblemService.Services;
using System.Security.Claims;

namespace ProblemService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProblemsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly KafkaProducerService _kafkaProducer;

        // Chỉ có 1 constructor duy nhất tiêm đủ 2 service
        public ProblemsController(AppDbContext context, KafkaProducerService kafkaProducer)
        {
            _context = context;
            _kafkaProducer = kafkaProducer;
        }

        [HttpGet]
        public async Task<IActionResult> GetProblems()
        {
            var problems = await _context.Problems.OrderByDescending(p => p.CreatedAt).ToListAsync();
            return Ok(problems);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateProblem([FromBody] Problem problem)
        {
            if (string.IsNullOrWhiteSpace(problem.Title) || string.IsNullOrWhiteSpace(problem.Content))
                return BadRequest("Tiêu đề và nội dung không được để trống.");

            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(userIdString, out Guid userId))
                return Unauthorized("Không nhận diện được người dùng.");

            problem.Id = Guid.NewGuid();
            problem.CreatedAt = DateTime.UtcNow;
            problem.UserId = userId;

            // 1. Lưu vào Database
            _context.Problems.Add(problem);
            await _context.SaveChangesAsync();

            // 2. CHUẨN BỊ VÀ BẮN KAFKA (Đoạn này rất hay bị thiếu)
            var eventMessage = new
            {
                ProblemId = problem.Id,
                Title = problem.Title,
                UserId = problem.UserId,
                CreatedAt = problem.CreatedAt,
                GitHubRepoUrl = problem.GitHubRepoUrl
            };

            // Gọi service bắn event lên topic 'problem-created'
            await _kafkaProducer.SendMessageAsync("problem-created", eventMessage);

            // 3. Trả về kết quả 201 cho Postman
            return CreatedAtAction(nameof(GetProblems), new { id = problem.Id }, problem);
        }
    }
}