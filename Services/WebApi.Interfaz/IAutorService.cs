using WebApi.Modelo;

namespace WebApi.Interfaz
{
    public interface IAutorService
    {
        Task<IEnumerable<Autor>> GetAutoresAsync();
        Task<Autor?> GetAutorByIdAsync(int id);
        Task<Autor> CreateAutorAsync(Autor autor);
        Task<Autor?> UpdateAutorAsync(Autor autor);
        Task<bool> DeleteAutorAsync(int id);
    }
}
