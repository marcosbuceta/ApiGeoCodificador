using System;

namespace Geo.Infrastructure.Entities
{
    public class GeocodingRequest
    {
        public Guid Id { get; set; }
        public string Calle { get; set; }
        public string Numero { get; set; }
        public string Ciudad { get; set; }
        public string CodigoPostal { get; set; }
        public string Provincia { get; set; }
        public string Pais { get; set; }

        public double? Latitud { get; set; }
        public double? Longitud { get; set; }

        public string Estado { get; set; } // "PROCESANDO" | "TERMINADO" | "FALLIDO"

        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }
}
