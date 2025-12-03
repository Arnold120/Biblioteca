using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Data.SqlClient;
using WebApi.Interfaz;
using WebApi.Modelo;

namespace WebApi.Implementacion
{
    public class PrestamoService : IPrestamoService
    {
        private readonly string _connectionString;
        private readonly ILogger<PrestamoService> _logger;

        public PrestamoService(IConfiguration configuration, ILogger<PrestamoService> logger)
        {
            _connectionString = configuration?.GetConnectionString("DatabaseConnection")
                ?? throw new ArgumentNullException(nameof(configuration));

            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        private Prestamo MapearPrestamo(SqlDataReader reader)
        {
            return new Prestamo
            {
                PrestamoID = reader.GetInt32(0),
                LibroID = reader.GetInt32(1),
                UsuarioID = reader.GetInt32(2),
                FechaPrestamo = reader.GetDateTime(3),
                FechaLimite = reader.GetDateTime(4),
                FechaDevolucion = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
                Estado = reader.GetString(6)
            };
        }

        private void ValidarPrestamo(Prestamo prestamo)
        {
            if (prestamo == null)
                throw new ArgumentNullException(nameof(prestamo), "El préstamo no puede ser nulo.");
            if (prestamo.LibroID <= 0)
                throw new ArgumentException("El LibroID es obligatorio y debe ser mayor que cero.");
            if (prestamo.UsuarioID <= 0)
                throw new ArgumentException("El UsuarioID es obligatorio y debe ser mayor que cero.");
            if (prestamo.FechaPrestamo > DateTime.Now)
                throw new ArgumentException("La fecha de préstamo no puede ser futura.");
            if (prestamo.FechaLimite < prestamo.FechaPrestamo)
                throw new ArgumentException("La fecha límite debe ser mayor o igual a la fecha de préstamo.");
        }
        private DateTime ObtenerHoraMexico()
        {
            var zonaMexico = TimeZoneInfo.FindSystemTimeZoneById("Central Standard Time");
            return TimeZoneInfo.ConvertTime(DateTime.UtcNow, zonaMexico);
        }

        public async Task<IEnumerable<Prestamo>> GetPrestamosAsync()
        {
            var lista = new List<Prestamo>();

            await using var connection = new SqlConnection(_connectionString);
            const string query = @"SELECT PrestamoID, LibroID, UsuarioID, FechaPrestamo, FechaLimite, FechaDevolucion, Estado 
                                   FROM Prestamos";

            await using var command = new SqlCommand(query, connection);

            try
            {
                await connection.OpenAsync().ConfigureAwait(false);

                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                while (await reader.ReadAsync().ConfigureAwait(false))
                {
                    lista.Add(MapearPrestamo(reader));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener la lista de préstamos");
            }

            return lista;
        }

        public async Task<Prestamo?> GetPrestamoByIdAsync(int id)
        {
            await using var connection = new SqlConnection(_connectionString);
            const string query = @"SELECT PrestamoID, LibroID, UsuarioID, FechaPrestamo, FechaLimite, FechaDevolucion, Estado
                                   FROM Prestamos
                                   WHERE PrestamoID = @id";

            await using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@id", id);

            try
            {
                await connection.OpenAsync().ConfigureAwait(false);

                await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
                if (await reader.ReadAsync().ConfigureAwait(false))
                    return MapearPrestamo(reader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener préstamo con ID {ID}", id);
            }

            return null;
        }

        public async Task<Prestamo> CreatePrestamoAsync(Prestamo prestamo)
        {

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync().ConfigureAwait(false);

            using var transaction = connection.BeginTransaction();

            try
            {
                var checkQuery = "SELECT CantidadDisponible FROM Libros WHERE LibroID = @LibroID";
                await using (var checkCmd = new SqlCommand(checkQuery, connection, transaction))
                {
                    checkCmd.Parameters.AddWithValue("@LibroID", prestamo.LibroID);
                    var disponible = (int?)await checkCmd.ExecuteScalarAsync().ConfigureAwait(false) ?? 0;

                    if (disponible <= 0)
                        throw new InvalidOperationException("El libro no tiene ejemplares disponibles.");
                }

                prestamo.FechaPrestamo = ObtenerHoraMexico();
                prestamo.FechaDevolucion = prestamo.FechaPrestamo.AddDays(7);
                prestamo.FechaLimite = prestamo.FechaPrestamo.AddDays(14);

                var insertQuery = @"INSERT INTO Prestamos 
                                    (LibroID, UsuarioID, FechaPrestamo, FechaLimite, FechaDevolucion, Estado)
                                    OUTPUT INSERTED.PrestamoID
                                    VALUES (@LibroID, @UsuarioID, @FechaPrestamo, @FechaLimite, @FechaDevolucion, 'Prestado')";

                await using (var insertCmd = new SqlCommand(insertQuery, connection, transaction))
                {
                    insertCmd.Parameters.AddWithValue("@LibroID", prestamo.LibroID);
                    insertCmd.Parameters.AddWithValue("@UsuarioID", prestamo.UsuarioID);
                    insertCmd.Parameters.AddWithValue("@FechaPrestamo", prestamo.FechaPrestamo);
                    insertCmd.Parameters.AddWithValue("@FechaLimite", prestamo.FechaLimite);
                    insertCmd.Parameters.AddWithValue("@FechaDevolucion", prestamo.FechaDevolucion);

                    prestamo.PrestamoID = (int)await insertCmd.ExecuteScalarAsync().ConfigureAwait(false);
                    prestamo.Estado = "Prestado";
                }

                var updateLibroQuery = @"UPDATE Libros SET CantidadDisponible = CantidadDisponible - 1 WHERE LibroID = @LibroID";
                await using (var updateCmd = new SqlCommand(updateLibroQuery, connection, transaction))
                {
                    updateCmd.Parameters.AddWithValue("@LibroID", prestamo.LibroID);
                    await updateCmd.ExecuteNonQueryAsync().ConfigureAwait(false);
                }

                transaction.Commit();
                return prestamo;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogError(ex, "Error al crear préstamo para LibroID {LibroID} UsuarioID {UsuarioID}", prestamo.LibroID, prestamo.UsuarioID);
                throw;
            }
        }


        public async Task<Prestamo?> UpdatePrestamoAsync(Prestamo prestamo)
        {
            ValidarPrestamo(prestamo);

            await using var connection = new SqlConnection(_connectionString);
            const string query = @"UPDATE Prestamos
                                   SET LibroID = @LibroID,
                                       UsuarioID = @UsuarioID,
                                       FechaPrestamo = @FechaPrestamo,
                                       FechaLimite = @FechaLimite,
                                       FechaDevolucion = @FechaDevolucion,
                                       Estado = @Estado
                                   WHERE PrestamoID = @id";

            await using var command = new SqlCommand(query, connection);

            command.Parameters.AddWithValue("@LibroID", prestamo.LibroID);
            command.Parameters.AddWithValue("@UsuarioID", prestamo.UsuarioID);
            command.Parameters.AddWithValue("@FechaPrestamo", prestamo.FechaPrestamo);
            command.Parameters.AddWithValue("@FechaLimite", prestamo.FechaLimite);
            command.Parameters.AddWithValue("@FechaDevolucion", (object?)prestamo.FechaDevolucion ?? DBNull.Value);
            command.Parameters.AddWithValue("@Estado", prestamo.Estado);
            command.Parameters.AddWithValue("@id", prestamo.PrestamoID);

            try
            {
                await connection.OpenAsync().ConfigureAwait(false);
                int rows = await command.ExecuteNonQueryAsync().ConfigureAwait(false);
                return rows > 0 ? prestamo : null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar préstamo con ID {ID}", prestamo.PrestamoID);
                throw;
            }
        }

        public async Task<bool> DeletePrestamoAsync(int id)
        {
            await using var connection = new SqlConnection(_connectionString);
            const string query = "DELETE FROM Prestamos WHERE PrestamoID = @id";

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
                _logger.LogError(ex, "Error al eliminar préstamo con ID {ID}", id);
                throw;
            }
        }

        public async Task<Prestamo?> RegistrarPrestamoAsync(int usuarioId, int libroId, DateTime fechaLimite)
        {
            var prestamo = new Prestamo
            {
                UsuarioID = usuarioId,
                LibroID = libroId,
                FechaPrestamo = DateTime.Now,
                FechaLimite = fechaLimite
            };

            return await CreatePrestamoAsync(prestamo).ConfigureAwait(false);
        }

        public async Task<Prestamo?> RegistrarDevolucionAsync(int prestamoId)
        {
            var prestamo = await GetPrestamoByIdAsync(prestamoId).ConfigureAwait(false);
            if (prestamo == null || prestamo.Estado != "Prestado")
                return null;

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync().ConfigureAwait(false);

            using var transaction = connection.BeginTransaction();

            try
            {
                prestamo.FechaDevolucion = DateTime.Now;
                prestamo.Estado = "Devuelto";

                const string updatePrestamoQuery = @"UPDATE Prestamos
                                                     SET FechaDevolucion = @FechaDevolucion,
                                                         Estado = @Estado
                                                     WHERE PrestamoID = @PrestamoID";

                await using (var cmd = new SqlCommand(updatePrestamoQuery, connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@FechaDevolucion", prestamo.FechaDevolucion);
                    cmd.Parameters.AddWithValue("@Estado", prestamo.Estado);
                    cmd.Parameters.AddWithValue("@PrestamoID", prestamo.PrestamoID);

                    await cmd.ExecuteNonQueryAsync().ConfigureAwait(false);
                }

                const string updateLibroQuery = @"UPDATE Libros SET CantidadDisponible = CantidadDisponible + 1 
                                                  WHERE LibroID = @LibroID";
                await using (var cmd = new SqlCommand(updateLibroQuery, connection, transaction))
                {
                    cmd.Parameters.AddWithValue("@LibroID", prestamo.LibroID);
                    await cmd.ExecuteNonQueryAsync().ConfigureAwait(false);
                }

                transaction.Commit();
                return prestamo;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                _logger.LogError(ex, "Error al registrar devolución del préstamo {ID}", prestamoId);
                throw;
            }
        }
    }
}
