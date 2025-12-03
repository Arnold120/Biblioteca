using Microsoft.AspNetCore.Mvc;
using WebApi.Interfaz;
using WebApi.Modelo;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PrestamosController : ControllerBase
    {
        private readonly IPrestamoService _prestamoService;

        public PrestamosController(IPrestamoService prestamoService)
        {
            _prestamoService = prestamoService;
        }

        [HttpGet]
        public async Task<IActionResult> GetPrestamos()
        {
            var prestamos = await _prestamoService.GetPrestamosAsync();
            if (prestamos == null || !prestamos.Any())
                return NotFound("No se encontraron préstamos.");

            return Ok(prestamos);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetPrestamo(int id)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            var prestamo = await _prestamoService.GetPrestamoByIdAsync(id);
            if (prestamo == null)
                return NotFound($"No se encontró el préstamo con ID {id}.");

            return Ok(prestamo);
        }

        [HttpPost]
        public async Task<IActionResult> CreatePrestamo([FromBody] PrestamoDto prestamoDto)
        {
            if (prestamoDto == null)
                return BadRequest("El cuerpo de la solicitud no puede estar vacío.");

            if (prestamoDto.LibroID <= 0)
                return BadRequest("El LibroID es obligatorio y debe ser mayor que 0.");

            if (prestamoDto.UsuarioID <= 0)
                return BadRequest("El UsuarioID es obligatorio y debe ser mayor que 0.");

            var prestamo = new Prestamo
            {
                LibroID = prestamoDto.LibroID,
                UsuarioID = prestamoDto.UsuarioID
            };

            try
            {
                var nuevo = await _prestamoService.CreatePrestamoAsync(prestamo);
                return CreatedAtAction(nameof(GetPrestamo), new { id = nuevo.PrestamoID }, nuevo);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}/devolver")]
        public async Task<IActionResult> RegistrarDevolucion(int id)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            var prestamo = await _prestamoService.RegistrarDevolucionAsync(id);
            if (prestamo == null)
                return NotFound($"No se encontró el préstamo con ID {id}.");

            return Ok(prestamo);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeletePrestamo(int id)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            var prestamoExistente = await _prestamoService.GetPrestamoByIdAsync(id);
            if (prestamoExistente == null)
                return NotFound($"No se encontró el préstamo con ID {id}.");

            var result = await _prestamoService.DeletePrestamoAsync(id);
            if (!result)
                return StatusCode(500, "Ocurrió un error al intentar eliminar el préstamo.");

            return NoContent();
        }
    }
}