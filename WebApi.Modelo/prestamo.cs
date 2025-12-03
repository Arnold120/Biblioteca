namespace WebApi.Modelo
{
    public class Prestamo
    {
        public int PrestamoID { get; set; }
        public int LibroID { get; set; }
        public int UsuarioID { get; set; }
        public DateTime FechaPrestamo { get; set; }
        public DateTime FechaLimite { get; set; }
        public DateTime? FechaDevolucion { get; set; }
        public string Estado { get; set; } = "Prestado";
    }
}
