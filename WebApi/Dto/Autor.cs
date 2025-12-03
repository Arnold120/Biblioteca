namespace WebApi.Modelo
{
    public class AutorDto
    {
        public string Nombre { get; set; } = string.Empty;
        public string? Nacionalidad { get; set; }
        public DateTime? FechaNacimiento { get; set; }
        public DateTime? FechaFallecimiento { get; set; }
    }
}
