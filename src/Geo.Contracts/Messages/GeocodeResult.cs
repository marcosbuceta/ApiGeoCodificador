namespace Geo.Contracts.Messages
{
    public class GeocodeResult
    {
        public string Id { get; set; }
        public double? Latitud { get; set; }
        public double? Longitud { get; set; }
        public string Estado { get; set; } // "TERMINADO" | "FALLIDO"
        public string Error { get; set; }
    }
}
