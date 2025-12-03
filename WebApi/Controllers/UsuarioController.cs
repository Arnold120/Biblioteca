using Microsoft.AspNetCore.Mvc;
using WebApi.Interfaz;
using WebApi.Modelo;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        private readonly IUsuarioService _usuarioService;

        public UsuariosController(IUsuarioService usuarioService)
        {
            _usuarioService = usuarioService;
        }

        [HttpGet]
        public async Task<IActionResult> GetUsuarios()
        {
            var usuarios = await _usuarioService.GetUsuariosAsync();
            if (usuarios == null || !usuarios.Any())
                return NotFound("No se encontraron usuarios.");

            return Ok(usuarios);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUsuario(int id)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            var usuario = await _usuarioService.GetUsuarioByIdAsync(id);
            if (usuario == null)
                return NotFound($"No se encontró el usuario con ID {id}.");

            return Ok(usuario);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUsuario([FromBody] UsuarioDto usuarioDto)
        {
            if (usuarioDto == null)
                return BadRequest(new { message = "El usuario es obligatorio." });

            if (string.IsNullOrWhiteSpace(usuarioDto.Nombre))
                return BadRequest(new { message = "El nombre es obligatorio." });

            if (string.IsNullOrWhiteSpace(usuarioDto.Email))
                return BadRequest(new { message = "El email es obligatorio." });

            if (!System.Text.RegularExpressions.Regex.IsMatch(usuarioDto.Email,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                return BadRequest(new { message = "El email no tiene un formato válido." });
            }

            if (!string.IsNullOrWhiteSpace(usuarioDto.Telefono) &&
                !System.Text.RegularExpressions.Regex.IsMatch(usuarioDto.Telefono, @"^\d{7,15}$"))
            {
                return BadRequest(new { message = "El teléfono debe contener solo números y tener entre 7 y 15 dígitos." });
            }

            var usuario = new Usuario
            {
                Nombre = usuarioDto.Nombre,
                Email = usuarioDto.Email,
                Telefono = usuarioDto.Telefono
            };

            try
            {
                var nuevo = await _usuarioService.CreateUsuarioAsync(usuario);
                return CreatedAtAction(nameof(GetUsuario), new { id = nuevo.UsuarioID }, nuevo);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUsuario(int id, [FromBody] Usuario usuario)
        {
            if (id <= 0)
                return BadRequest(new { message = "El ID debe ser mayor que 0." });

            if (usuario == null)
                return BadRequest(new { message = "El usuario es obligatorio." });

            var usuarioExistente = await _usuarioService.GetUsuarioByIdAsync(id);
            if (usuarioExistente == null)
                return NotFound(new { message = $"No se encontró el usuario con ID {id}." });

            usuario.UsuarioID = id;

            try
            {
                var actualizado = await _usuarioService.UpdateUsuarioAsync(usuario);
                return Ok(actualizado);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception)
            {
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUsuario(int id)
        {
            if (id <= 0)
                return BadRequest(new { message = "El ID debe ser mayor que 0." });

            var usuarioExistente = await _usuarioService.GetUsuarioByIdAsync(id);
            if (usuarioExistente == null)
                return NotFound(new { message = $"No se encontró el usuario con ID {id}." });

            var result = await _usuarioService.DeleteUsuarioAsync(id);
            if (!result)
                return StatusCode(500, "Ocurrió un error al intentar eliminar el usuario.");

            return NoContent();
        }
    }
}