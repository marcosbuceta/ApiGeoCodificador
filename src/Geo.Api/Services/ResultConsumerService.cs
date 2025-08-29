using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Text.Json;
using Geo.Contracts.Messages;
using Geo.Infrastructure;
using System;
using Microsoft.EntityFrameworkCore;

namespace Geo.Api.Services
{
    public class ResultConsumerService : BackgroundService
    {
        private readonly ILogger<ResultConsumerService> _logger;
        private readonly IConfiguration _cfg;
        private readonly AppDbContext _db;
        private readonly IModel _ch;
        private readonly string _queue;

        public ResultConsumerService(ILogger<ResultConsumerService> logger, IConfiguration cfg, AppDbContext db, IConnection conn)
        {
            _logger = logger;
            _cfg = cfg;
            _db = db;

            _ch = conn.CreateModel();
            _queue = cfg["Rabbit:ResultQueue"];
            _ch.QueueDeclare(_queue, durable: true, exclusive: false, autoDelete: false);
            _ch.BasicQos(0, 10, false);
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var consumer = new AsyncEventingBasicConsumer(_ch);
            consumer.Received += async (_, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                    var msg = JsonSerializer.Deserialize<GeocodeResult>(json);

                    if (Guid.TryParse(msg.Id, out var gid))
                    {
                        var entity = await _db.GeocodingRequests.FirstOrDefaultAsync(x => x.Id == gid, stoppingToken);
                        if (entity != null)
                        {
                            entity.Latitud = msg.Latitud;
                            entity.Longitud = msg.Longitud;
                            entity.Estado = msg.Estado ?? "TERMINADO";
                            entity.UpdatedAtUtc = DateTime.UtcNow;
                            await _db.SaveChangesAsync(stoppingToken);
                        }
                    }

                    _ch.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing result message");
                    _ch.BasicNack(ea.DeliveryTag, false, requeue: false);
                }
            };

            _ch.BasicConsume(queue: _queue, autoAck: false, consumer: consumer);

            return Task.CompletedTask;
        }

        public override void Dispose()
        {
            _ch?.Dispose();
            base.Dispose();
        }
    }
}
