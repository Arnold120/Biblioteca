using Microsoft.AspNetCore.Mvc;
using WebApi.Interfaz;
using WebApi.Modelo;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AutoresController : ControllerBase
    {
        private readonly IAutorService _autorService;

        public AutoresController(IAutorService autorService)
        {
            _autorService = autorService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAutores()
        {
            var autores = await _autorService.GetAutoresAsync();
            if (autores == null || !autores.Any())
                return NotFound("No se encontraron autores.");

            return Ok(autores);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetAutor(int id)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            var autor = await _autorService.GetAutorByIdAsync(id);
            if (autor == null)
                return NotFound($"No se encontró el autor con ID {id}.");

            return Ok(autor);
        }

        [HttpPost]
        public async Task<IActionResult> CreateAutor([FromBody] AutorDto autorDto)
        {
            if (autorDto == null)
                return BadRequest("El cuerpo de la solicitud no puede estar vacío.");

            if (string.IsNullOrWhiteSpace(autorDto.Nombre))
                return BadRequest("El nombre del autor es obligatorio.");

            var autor = new Autor
            {
                Nombre = autorDto.Nombre,
                Nacionalidad = autorDto.Nacionalidad,
                FechaNacimiento = autorDto.FechaNacimiento,
                FechaFallecimiento = autorDto.FechaFallecimiento
            };

            var nuevo = await _autorService.CreateAutorAsync(autor);
            return CreatedAtAction(nameof(GetAutor), new { id = nuevo.AutorID }, nuevo);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAutor(int id, [FromBody] Autor autor)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            if (autor == null)
                return BadRequest("El cuerpo de la solicitud no puede estar vacío.");

            var autorExistente = await _autorService.GetAutorByIdAsync(id);
            if (autorExistente == null)
                return NotFound($"No se encontró el autor con ID {id}.");

            autor.AutorID = id;
            var actualizado = await _autorService.UpdateAutorAsync(autor);
            return Ok(actualizado);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAutor(int id)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            var autorExistente = await _autorService.GetAutorByIdAsync(id);
            if (autorExistente == null)
                return NotFound($"No se encontró el autor con ID {id}.");

            var result = await _autorService.DeleteAutorAsync(id);
            if (!result)
                return StatusCode(500, "Ocurrió un error al intentar eliminar el autor.");

            return NoContent();
        }
    }
}