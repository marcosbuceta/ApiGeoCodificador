namespace Geo.Contracts.Messages
{
    public class GeocodeRequest
    {
        public string Id { get; set; } // Guid string
        public string Calle { get; set; }
        public string Numero { get; set; }
        public string Ciudad { get; set; }
        public string CodigoPostal { get; set; }
        public string Provincia { get; set; }
        public string Pais { get; set; }
    }
}
