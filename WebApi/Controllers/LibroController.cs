using Microsoft.AspNetCore.Mvc;
using WebApi.Interfaz;
using WebApi.Modelo;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LibrosController : ControllerBase
    {
        private readonly ILibroService _libroService;

        public LibrosController(ILibroService libroService)
        {
            _libroService = libroService;
        }

        [HttpGet]
        public async Task<IActionResult> GetLibros()
        {
            var libros = await _libroService.GetLibrosAsync();
            if (libros == null || !libros.Any())
                return NotFound("No se encontraron libros.");

            return Ok(libros);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetLibro(int id)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            var libro = await _libroService.GetLibroByIdAsync(id);
            if (libro == null)
                return NotFound($"No se encontró el libro con ID {id}.");

            return Ok(libro);
        }

        [HttpPost]
        public async Task<IActionResult> CreateLibro([FromBody] LibroDto libroDto)
        {
            if (libroDto == null)
                return BadRequest("El cuerpo de la solicitud no puede estar vacío.");

            if (string.IsNullOrWhiteSpace(libroDto.Titulo))
                return BadRequest("El título es obligatorio.");

            if (libroDto.CantidadTotal < 0 || libroDto.CantidadDisponible < 0)
                return BadRequest("Las cantidades no pueden ser negativas.");

            var libro = new Libro
            {
                AutorID = libroDto.AutorID,
                Titulo = libroDto.Titulo,
                ISBN = libroDto.ISBN,
                AnioPublicacion = libroDto.AnioPublicacion,
                Categoria = libroDto.Categoria,
                CantidadTotal = libroDto.CantidadTotal,
                CantidadDisponible = libroDto.CantidadDisponible
            };

            var nuevo = await _libroService.CreateLibroAsync(libro);
            return CreatedAtAction(nameof(GetLibro), new { id = nuevo.LibroID }, nuevo);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateLibro(int id, [FromBody] Libro libro)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            if (libro == null)
                return BadRequest("El cuerpo de la solicitud no puede estar vacío.");

            var libroExistente = await _libroService.GetLibroByIdAsync(id);
            if (libroExistente == null)
                return NotFound($"No se encontró el libro con ID {id}.");

            libro.LibroID = id;
            var actualizado = await _libroService.UpdateLibroAsync(libro);
            return Ok(actualizado);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteLibro(int id)
        {
            if (id <= 0)
                return BadRequest("El ID debe ser mayor que 0.");

            var libroExistente = await _libroService.GetLibroByIdAsync(id);
            if (libroExistente == null)
                return NotFound($"No se encontró el libro con ID {id}.");

            var result = await _libroService.DeleteLibroAsync(id);
            if (!result)
                return StatusCode(500, "Ocurrió un error al intentar eliminar el libro.");

            return NoContent();
        }
    }
}