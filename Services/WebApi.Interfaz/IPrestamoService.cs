using WebApi.Modelo;

namespace WebApi.Interfaz
{
    public interface IPrestamoService
    {
        Task<IEnumerable<Prestamo>> GetPrestamosAsync();
        Task<Prestamo?> GetPrestamoByIdAsync(int id);
        Task<Prestamo> CreatePrestamoAsync(Prestamo prestamo);
        Task<Prestamo?> UpdatePrestamoAsync(Prestamo prestamo);
        Task<bool> DeletePrestamoAsync(int id);
        Task<Prestamo?> RegistrarPrestamoAsync(int usuarioId, int libroId, DateTime fechaLimite);
        Task<Prestamo?> RegistrarDevolucionAsync(int prestamoId);
    }
}
