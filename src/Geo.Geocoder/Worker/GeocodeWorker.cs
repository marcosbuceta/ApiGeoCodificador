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
using System;
using System.Net.Http;
using System.Web;

namespace Geo.Geocoder.Worker
{
    public class GeocodeWorker : BackgroundService
    {
        private readonly ILogger<GeocodeWorker> _logger;
        private readonly IConfiguration _cfg;
        private IConnection _conn;
        private IModel _ch;
        private readonly HttpClient _http;

        public GeocodeWorker(ILogger<GeocodeWorker> logger, IConfiguration cfg)
        {
            _logger = logger;
            _cfg = cfg;
            _http = new HttpClient();
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("GeoGeocoderDemo/1.0 (marcos@example.com)");
        }

        public override Task StartAsync(CancellationToken cancellationToken)
        {
            var factory = new ConnectionFactory
            {
                HostName = _cfg["Rabbit:Host"],
                UserName = _cfg["Rabbit:User"],
                Password = _cfg["Rabbit:Pass"],
                DispatchConsumersAsync = true
            };
            _conn = factory.CreateConnection();
            _ch = _conn.CreateModel();

            var exchange = _cfg["Rabbit:Exchange"];
            _ch.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true);
            _ch.QueueDeclare(_cfg["Rabbit:RequestQueue"], durable: true, exclusive: false, autoDelete: false);
            _ch.QueueBind(_cfg["Rabbit:RequestQueue"], exchange, _cfg["Rabbit:RequestRoutingKey"]);

            return base.StartAsync(cancellationToken);
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var consumer = new AsyncEventingBasicConsumer(_ch);
            consumer.Received += async (_, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                    var req = JsonSerializer.Deserialize<GeocodeRequest>(json);

                    var q = $"{req.Calle} {req.Numero} {req.Ciudad} {req.Provincia} {req.Pais} {req.CodigoPostal}";
                    var query = HttpUtility.UrlEncode(q);
                    var url = $"https://nominatim.openstreetmap.org/search?q={query}&format=json&limit=1";

                    double? lat = null, lon = null;
                    string estado = "TERMINADO";
                    string error = null;

                    try
                    {
                        var resp = await _http.GetAsync(url, stoppingToken);
                        resp.EnsureSuccessStatusCode();
                        var content = await resp.Content.ReadAsStringAsync();

                        using var doc = JsonDocument.Parse(content);
                        if (doc.RootElement.ValueKind == JsonValueKind.Array && doc.RootElement.GetArrayLength() > 0)
                        {
                            var el = doc.RootElement[0];
                            if (el.TryGetProperty("lat", out var plat) && el.TryGetProperty("lon", out var plon))
                            {
                                lat = double.Parse(plat.GetString(), System.Globalization.CultureInfo.InvariantCulture);
                                lon = double.Parse(plon.GetString(), System.Globalization.CultureInfo.InvariantCulture);
                            }
                        }
                        else
                        {
                            estado = "FALLIDO";
                            error = "No results";
                        }
                    }
                    catch (Exception ex)
                    {
                        estado = "FALLIDO";
                        error = ex.Message;
                    }

                    var result = new GeocodeResult
                    {
                        Id = req.Id,
                        Latitud = lat,
                        Longitud = lon,
                        Estado = estado,
                        Error = error
                    };

                    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(result));
                    var props = _ch.CreateBasicProperties();
                    props.Persistent = true;
                    _ch.BasicPublish(_cfg["Rabbit:Exchange"], _cfg["Rabbit:ResultRoutingKey"], props, body);

                    _ch.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing request");
                    try { _ch.BasicNack(ea.DeliveryTag, false, requeue: false); } catch { }
                }
            };

            _ch.BasicQos(0, 5, false);
            _ch.BasicConsume(queue: _cfg["Rabbit:RequestQueue"], autoAck: false, consumer: consumer);

            return Task.CompletedTask;
        }

        public override void Dispose()
        {
            _ch?.Dispose();
            _conn?.Dispose();
            _http?.Dispose();
            base.Dispose();
        }
    }
}
