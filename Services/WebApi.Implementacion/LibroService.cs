using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;
using WebApi.Interfaz;
using WebApi.Modelo;

namespace WebApi.Implementacion
{
    public class LibroService : ILibroService
    {
        private readonly string _connectionString;
        private readonly ILogger<LibroService> _logger;

        public LibroService(IConfiguration configuration, ILogger<LibroService> logger)
        {
            _connectionString = configuration?.GetConnectionString("DatabaseConnection") ?? throw new ArgumentNullException(nameof(configuration));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private Libro MapearLibro(SqlDataReader reader)
        {
            return new Libro
            {
                LibroID = reader.GetInt32(0),
                Titulo = reader.GetString(1),
                ISBN = reader.GetString(2),
                AnioPublicacion = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                Categoria = reader.IsDBNull(4) ? null : reader.GetString(4),
                CantidadTotal = reader.GetInt32(5),
                CantidadDisponible = reader.GetInt32(6),
                AutorID = reader.GetInt32(7)
            };
        }

        private async Task ValidarLibroAsync(Libro libro, bool esActualizacion = false)
        {
            if (string.IsNullOrWhiteSpace(libro.Titulo))
                throw new ArgumentException("El título del libro no puede estar vacío.");

            if (string.IsNullOrWhiteSpace(libro.ISBN))
                throw new ArgumentException("El ISBN es obligatorio.");

            if (libro.CantidadTotal < 0)
                throw new ArgumentException("La cantidad total no puede ser negativa.");

            if (libro.CantidadDisponible < 0)
                throw new ArgumentException("La cantidad disponible no puede ser negativa.");

            if (libro.CantidadDisponible > libro.CantidadTotal)
                throw new ArgumentException("La cantidad disponible no puede ser mayor que la cantidad total.");

            if (libro.AutorID <= 0)
                throw new ArgumentException("Debe especificar un Autor válido.");

            await using var connection = new SqlConnection(_connectionString);
            string query = "SELECT COUNT(*) FROM Libros WHERE ISBN = @ISBN";
            if (esActualizacion)
                query += " AND LibroID <> @ID";

            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@ISBN", libro.ISBN);
            if (esActualizacion)
                command.Parameters.AddWithValue("@ID", libro.LibroID);

            await connection.OpenAsync();
            int count = (int)await command.ExecuteScalarAsync();
            if (count > 0)
                throw new ArgumentException("Ya existe un libro con el mismo ISBN.");
        }

        public async Task<IEnumerable<Libro>> GetLibrosAsync()
        {
            var lista = new List<Libro>();
            await using var connection = new SqlConnection(_connectionString);
            const string query = @"SELECT LibroID, Titulo, ISBN, AnioPublicacion, Categoria, CantidadTotal, CantidadDisponible, AutorID FROM Libros";
            await using var command = new SqlCommand(query, connection);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                while (await reader.ReadAsync().ConfigureAwait(false))
                {
                    lista.Add(MapearLibro(reader));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista de libros");
            }
            return lista;
        }

        public async Task<Libro?> GetLibroByIdAsync(int id)
        {
            await using var connection = new SqlConnection(_connectionString);
            const string query = @"SELECT LibroID, Titulo, ISBN, AnioPublicacion, Categoria, CantidadTotal, CantidadDisponible, AutorID FROM Libros WHERE LibroID = @id";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                if (await reader.ReadAsync().ConfigureAwait(false))
                    return MapearLibro(reader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener libro con ID {ID}", id);
            }
            return null;
        }

        public async Task<Libro> CreateLibroAsync(Libro libro)
        {
            await ValidarLibroAsync(libro);
            await using var connection = new SqlConnection(_connectionString);
            const string query = @"INSERT INTO Libros (Titulo, ISBN, AnioPublicacion, Categoria, CantidadTotal, CantidadDisponible, AutorID)
                                   OUTPUT INSERTED.LibroID
                                   VALUES (@Titulo, @ISBN, @AnioPublicacion, @Categoria, @CantidadTotal, @CantidadDisponible, @AutorID)";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Titulo", libro.Titulo);
            command.Parameters.AddWithValue("@ISBN", libro.ISBN);
            command.Parameters.AddWithValue("@AnioPublicacion", (object?)libro.AnioPublicacion ?? DBNull.Value);
            command.Parameters.AddWithValue("@Categoria", (object?)libro.Categoria ?? DBNull.Value);
            command.Parameters.AddWithValue("@CantidadTotal", libro.CantidadTotal);
            command.Parameters.AddWithValue("@CantidadDisponible", libro.CantidadDisponible);
            command.Parameters.AddWithValue("@AutorID", libro.AutorID);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                libro.LibroID = (int)await command.ExecuteScalarAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear libro");
                throw;
            }
            return libro;
        }

        public async Task<Libro?> UpdateLibroAsync(Libro libro)
        {
            await ValidarLibroAsync(libro, true);
            await using var connection = new SqlConnection(_connectionString);
            const string query = @"UPDATE Libros
                                   SET Titulo = @Titulo,
                                       ISBN = @ISBN,
                                       AnioPublicacion = @AnioPublicacion,
                                       Categoria = @Categoria,
                                       CantidadTotal = @CantidadTotal,
                                       CantidadDisponible = @CantidadDisponible,
                                       AutorID = @AutorID
                                   WHERE LibroID = @id";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Titulo", libro.Titulo);
            command.Parameters.AddWithValue("@ISBN", libro.ISBN);
            command.Parameters.AddWithValue("@AnioPublicacion", (object?)libro.AnioPublicacion ?? DBNull.Value);
            command.Parameters.AddWithValue("@Categoria", (object?)libro.Categoria ?? DBNull.Value);
            command.Parameters.AddWithValue("@CantidadTotal", libro.CantidadTotal);
            command.Parameters.AddWithValue("@CantidadDisponible", libro.CantidadDisponible);
            command.Parameters.AddWithValue("@AutorID", libro.AutorID);
            command.Parameters.AddWithValue("@id", libro.LibroID);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                int rows = await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                return rows > 0 ? libro : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar libro con ID {ID}", libro.LibroID);
                throw;
            }
        }

        public async Task<bool> DeleteLibroAsync(int id)
        {
            await using var connection = new SqlConnection(_connectionString);
            const string query = "DELETE FROM Libros WHERE LibroID = @id";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                int rows = await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                return rows > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al eliminar libro con ID {ID}", id);
                throw;
            }
        }
    }
}
