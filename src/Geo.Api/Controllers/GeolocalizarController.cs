using Microsoft.AspNetCore.Mvc;
using System;
using Geo.Infrastructure;
using Geo.Infrastructure.Entities;
using System.Threading.Tasks;
using RabbitMQ.Client;
using System.Text.Json;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;

namespace Geo.Api.Controllers
{
    [Authorize] // requiere token válido
    [ApiController]
    [Route("api/[controller]")]
    public class GeolocalizarController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IModel _channel;
        private readonly string _exchange;
        private readonly string _routingKey;


        public GeolocalizarController(AppDbContext db, IModel channel, IConfiguration cfg)
        {
            _db = db;
            _channel = channel;
            _exchange = cfg["Rabbit:Exchange"];
            _routingKey = cfg["Rabbit:RequestRoutingKey"];
        }

        [HttpPost]
        [Route("geolocalizar")]
        [ProducesResponseType(typeof(GeocodingRequest),StatusCodes.Status201Created)]
        public async Task<IActionResult> Post([FromBody] RequestDto dto)
        {
            var id = Guid.NewGuid();
            var entity = new GeocodingRequest
            {
                Id = id,
                Calle = dto.calle,
                Numero = dto.numero,
                Ciudad = dto.ciudad,
                CodigoPostal = dto.codigo_postal,
                Provincia = dto.provincia,
                Pais = dto.pais,
                Estado = "PROCESANDO",
                CreatedAtUtc = DateTime.UtcNow
            };

            _db.GeocodingRequests.Add(entity);
            await _db.SaveChangesAsync();

            // publicar mensaje
            var msg = new Geo.Contracts.Messages.GeocodeRequest
            {
                Id = id.ToString(),
                Calle = entity.Calle,
                Numero = entity.Numero,
                Ciudad = entity.Ciudad,
                CodigoPostal = entity.CodigoPostal,
                Provincia = entity.Provincia,
                Pais = entity.Pais
            };

            var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(msg));
            var props = _channel.CreateBasicProperties();
            props.Persistent = true;

            _channel.BasicPublish(exchange: _exchange, routingKey: _routingKey, basicProperties: props, body: body);

            return Accepted(new { Id = id.ToString() });
        }

        [HttpGet]
        [Route("geocodificar")]
        public IActionResult Get([FromQuery] string id)
        {
            if (!Guid.TryParse(id, out var gid)) return BadRequest("Invalid id");

            var item = _db.GeocodingRequests.Find(gid);
            if (item == null) return NotFound();

            return Ok(new
            {
                id = item.Id.ToString(),
                latitud = item.Latitud,
                longitud = item.Longitud,
                estado = item.Estado
            });
        }

        public class RequestDto
        {
            public string calle { get; set; }
            public string numero { get; set; }
            public string ciudad { get; set; }
            public string codigo_postal { get; set; }
            public string provincia { get; set; }
            public string pais { get; set; }
        }
    }
}
