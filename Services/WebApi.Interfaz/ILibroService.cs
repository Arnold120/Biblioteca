using WebApi.Modelo;

namespace WebApi.Interfaz
{
    public interface ILibroService
    {
        Task<IEnumerable<Libro>> GetLibrosAsync();
        Task<Libro?> GetLibroByIdAsync(int id);
        Task<Libro> CreateLibroAsync(Libro libro);
        Task<Libro?> UpdateLibroAsync(Libro libro);
        Task<bool> DeleteLibroAsync(int id);
    }
}
