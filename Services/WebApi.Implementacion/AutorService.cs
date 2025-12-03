using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;
using WebApi.Interfaz;
using WebApi.Modelo;

namespace WebApi.Implementacion
{
    public class AutorService : IAutorService
    {
        private readonly string _connectionString;
        private readonly ILogger<AutorService> _logger;

        public AutorService(IConfiguration configuration, ILogger<AutorService> logger)
        {
            _connectionString = configuration?.GetConnectionString("DatabaseConnection") ?? throw new ArgumentNullException(nameof(configuration));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private Autor MapearAutor(SqlDataReader reader)
        {
            return new Autor
            {
                AutorID = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Nacionalidad = reader.IsDBNull(2) ? null : reader.GetString(2),
                FechaNacimiento = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                FechaFallecimiento = reader.IsDBNull(4) ? null : reader.GetDateTime(4)
            };
        }

        private void ValidarAutor(Autor autor)
        {
            if (string.IsNullOrWhiteSpace(autor.Nombre))
                throw new ArgumentException("El nombre del autor es obligatorio.");

            if (autor.FechaFallecimiento.HasValue && autor.FechaNacimiento.HasValue && autor.FechaFallecimiento < autor.FechaNacimiento)
                throw new ArgumentException("La fecha de fallecimiento no puede ser anterior a la fecha de nacimiento.");
        }

        public async Task<IEnumerable<Autor>> GetAutoresAsync()
        {
            var lista = new List<Autor>();
            await using var connection = new SqlConnection(_connectionString);
            const string query = "SELECT AutorID, Nombre, Nacionalidad, FechaNacimiento, FechaFallecimiento FROM Autores";
            await using var command = new SqlCommand(query, connection);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                while (await reader.ReadAsync().ConfigureAwait(false))
                {
                    lista.Add(MapearAutor(reader));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista de autores");
            }
            return lista;
        }

        public async Task<Autor?> GetAutorByIdAsync(int id)
        {
            await using var connection = new SqlConnection(_connectionString);
            const string query = "SELECT AutorID, Nombre, Nacionalidad, FechaNacimiento, FechaFallecimiento FROM Autores WHERE AutorID = @id";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                if (await reader.ReadAsync().ConfigureAwait(false))
                    return MapearAutor(reader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener autor con ID {ID}", id);
            }
            return null;
        }

        public async Task<Autor> CreateAutorAsync(Autor autor)
        {
            ValidarAutor(autor);
            await using var connection = new SqlConnection(_connectionString);
            const string query = @"INSERT INTO Autores (Nombre, Nacionalidad, FechaNacimiento, FechaFallecimiento)
                                   OUTPUT INSERTED.AutorID
                                   VALUES (@Nombre, @Nacionalidad, @FechaNacimiento, @FechaFallecimiento)";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Nombre", autor.Nombre);
            command.Parameters.AddWithValue("@Nacionalidad", (object?)autor.Nacionalidad ?? DBNull.Value);
            command.Parameters.AddWithValue("@FechaNacimiento", (object?)autor.FechaNacimiento ?? DBNull.Value);
            command.Parameters.AddWithValue("@FechaFallecimiento", (object?)autor.FechaFallecimiento ?? DBNull.Value);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                autor.AutorID = (int)await command.ExecuteScalarAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear autor");
                throw;
            }
            return autor;
        }

        public async Task<Autor?> UpdateAutorAsync(Autor autor)
        {
            ValidarAutor(autor);
            await using var connection = new SqlConnection(_connectionString);
            const string query = @"UPDATE Autores
                                   SET Nombre = @Nombre,
                                       Nacionalidad = @Nacionalidad,
                                       FechaNacimiento = @FechaNacimiento,
                                       FechaFallecimiento = @FechaFallecimiento
                                   WHERE AutorID = @id";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Nombre", autor.Nombre);
            command.Parameters.AddWithValue("@Nacionalidad", (object?)autor.Nacionalidad ?? DBNull.Value);
            command.Parameters.AddWithValue("@FechaNacimiento", (object?)autor.FechaNacimiento ?? DBNull.Value);
            command.Parameters.AddWithValue("@FechaFallecimiento", (object?)autor.FechaFallecimiento ?? DBNull.Value);
            command.Parameters.AddWithValue("@id", autor.AutorID);
            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                int rows = await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                return rows > 0 ? autor : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar autor con ID {ID}", autor.AutorID);
                throw;
            }
        }

        public async Task<bool> DeleteAutorAsync(int id)
        {
            await using var connection = new SqlConnection(_connectionString);
            const string query = "DELETE FROM Autores WHERE AutorID = @id";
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
                _logger.LogError(ex, "Error al eliminar autor con ID {ID}", id);
                throw;
            }
        }
    }
}
