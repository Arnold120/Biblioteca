namespace WebApi.Modelo
{
    public class Libro
    {
        public int LibroID { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string ISBN { get; set; } = string.Empty;
        public int? AnioPublicacion { get; set; }
        public string? Categoria { get; set; }
        public int CantidadTotal { get; set; }
        public int CantidadDisponible { get; set; }
        public int AutorID { get; set; }
    }
}
