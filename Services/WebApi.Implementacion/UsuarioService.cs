using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;
using WebApi.Interfaz;
using WebApi.Modelo;

namespace WebApi.Implementacion
{
    public class UsuarioService : IUsuarioService
    {
        private readonly string _connectionString;
        private readonly ILogger<UsuarioService> _logger;

        public UsuarioService(IConfiguration configuration, ILogger<UsuarioService> logger)
        {
            _connectionString = configuration?.GetConnectionString("DatabaseConnection")
                ?? throw new ArgumentNullException(nameof(configuration));

            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private Usuario MapearUsuario(SqlDataReader reader)
        {
            return new Usuario
            {
                UsuarioID = reader.GetInt32(0),
                Nombre = reader.IsDBNull(1) ? null : reader.GetString(1),
                Email = reader.IsDBNull(2) ? null : reader.GetString(2),
                Telefono = reader.IsDBNull(3) ? null : reader.GetString(3),
                FechaRegistro = reader.GetDateTime(4)
            };
        }

        private async Task ValidarEmailUnicoAsync(SqlConnection connection, string email, int? usuarioId = null)
        {
            const string query = "SELECT COUNT(1) FROM Usuarios WHERE Email = @Email AND (@UsuarioID IS NULL OR UsuarioID <> @UsuarioID)";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Email", email);
            command.Parameters.AddWithValue("@UsuarioID", usuarioId.HasValue ? (object)usuarioId.Value : DBNull.Value);
            var count = (int?)await command.ExecuteScalarAsync().ConfigureAwait(false) ?? 0;
            if (count > 0)
                throw new InvalidOperationException("El email ya está registrado.");
        }

        private void ValidarUsuario(Usuario usuario)
        {
            if (string.IsNullOrWhiteSpace(usuario.Email))
                throw new ArgumentException("El email es obligatorio.");

            if (string.IsNullOrWhiteSpace(usuario.Nombre))
                throw new ArgumentException("El nombre es obligatorio.");
        }

        public async Task<IEnumerable<Usuario>> GetUsuariosAsync()
        {
            var lista = new List<Usuario>();
            await using var connection = new SqlConnection(_connectionString);
            const string query = "SELECT UsuarioID, Nombre, Email, Telefono, FechaRegistro FROM Usuarios";
            await using var command = new SqlCommand(query, connection);

            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                while (await reader.ReadAsync().ConfigureAwait(false))
                    lista.Add(MapearUsuario(reader));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista de usuarios");
            }

            return lista;
        }

        public async Task<Usuario?> GetUsuarioByIdAsync(int id)
        {
            await using var connection = new SqlConnection(_connectionString);
            const string query = "SELECT UsuarioID, Nombre, Email, Telefono, FechaRegistro FROM Usuarios WHERE UsuarioID = @id";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);

            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                if (await reader.ReadAsync().ConfigureAwait(false))
                    return MapearUsuario(reader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener el usuario con ID {ID}", id);
            }

            return null;
        }

        public async Task<Usuario> CreateUsuarioAsync(Usuario usuario)
        {
            ValidarUsuario(usuario);

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync().ConfigureAwait(false);

            await ValidarEmailUnicoAsync(connection, usuario.Email);

            const string query = @"INSERT INTO Usuarios (Nombre, Email, Telefono)
                                   OUTPUT INSERTED.UsuarioID, INSERTED.FechaRegistro
                                   VALUES (@Nombre, @Email, @Telefono)";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Nombre", usuario.Nombre);
            command.Parameters.AddWithValue("@Email", usuario.Email);
            command.Parameters.AddWithValue("@Telefono", (object?)usuario.Telefono ?? DBNull.Value);

            try
            {
                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                if (await reader.ReadAsync().ConfigureAwait(false))
                {
                    usuario.UsuarioID = reader.GetInt32(0);
                    usuario.FechaRegistro = reader.GetDateTime(1);
                }
            }
            catch (SqlException sqlEx)
            {
                _logger.LogError(sqlEx, "Error SQL al crear usuario");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear usuario");
                throw;
            }

            return usuario;
        }

        public async Task<Usuario?> UpdateUsuarioAsync(Usuario usuario)
        {
            ValidarUsuario(usuario);

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync().ConfigureAwait(false);

            await ValidarEmailUnicoAsync(connection, usuario.Email, usuario.UsuarioID);

            const string query = @"UPDATE Usuarios
                                   SET Nombre = @Nombre, Email = @Email, Telefono = @Telefono
                                   WHERE UsuarioID = @id";
            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Nombre", usuario.Nombre);
            command.Parameters.AddWithValue("@Email", usuario.Email);
            command.Parameters.AddWithValue("@Telefono", (object?)usuario.Telefono ?? DBNull.Value);
            command.Parameters.AddWithValue("@id", usuario.UsuarioID);

            try
            {
                int rows = await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                return rows > 0 ? usuario : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar usuario con ID {ID}", usuario.UsuarioID);
                throw;
            }
        }

        public async Task<bool> DeleteUsuarioAsync(int id)
        {
            await using var connection = new SqlConnection(_connectionString);
            const string query = "DELETE FROM Usuarios WHERE UsuarioID = @id";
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
                _logger.LogError(ex, "Error al eliminar usuario con ID {ID}", id);
                throw;
            }
        }
    }
}
