using Confluent.Kafka;
using System.Text.Json;

namespace AuthService.Services
{
    public class KafkaProducerService
    {
        private readonly string _bootstrapServers = "localhost:29092"; // Cổng Kafka đã mở trên Docker

        public async Task SendMessageAsync<T>(string topic, T message)
        {
            var config = new ProducerConfig { BootstrapServers = _bootstrapServers };
            using var producer = new ProducerBuilder<Null, string>(config).Build();

            var messageString = JsonSerializer.Serialize(message);

            await producer.ProduceAsync(topic, new Message<Null, string> { Value = messageString });
        }
    }
}