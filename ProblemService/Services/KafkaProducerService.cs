using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System;
using System.Threading.Tasks;

namespace ProblemService.Services
{
    public class KafkaProducerService
    {
        private readonly string _bootstrapServers = "localhost:29092";
        private readonly ILogger<KafkaProducerService> _logger;

        // Bơm ILogger vào để ghi log chuẩn của .NET
        public KafkaProducerService(ILogger<KafkaProducerService> logger)
        {
            _logger = logger;
        }

        public async Task SendMessageAsync<T>(string topic, T message)
        {
            var config = new ProducerConfig
            {
                BootstrapServers = _bootstrapServers,
                MessageTimeoutMs = 5000,
                Acks = Acks.All
            };

            using var producer = new ProducerBuilder<Null, string>(config).Build();
            var messageString = JsonSerializer.Serialize(message);

            try
            {
                _logger.LogInformation(">>> BẮT ĐẦU GỬI KAFKA TỚI TOPIC: {Topic} <<<", topic);

                var result = await producer.ProduceAsync(topic, new Message<Null, string> { Value = messageString });

                _logger.LogInformation(">>> GỬI KAFKA THÀNH CÔNG! Partition: {Partition}, Offset: {Offset} <<<", result.Partition, result.Offset);

                producer.Flush(TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, ">>> LỖI GỬI KAFKA RỒI!!! LÝ DO: {Message} <<<", ex.Message);
                throw; // Ném lỗi để Postman văng lỗi 500
            }
        }
    }
}