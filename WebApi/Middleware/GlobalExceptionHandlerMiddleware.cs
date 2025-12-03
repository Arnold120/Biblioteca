using System.Net.Mime;
using WebApi.Modelo;

namespace WebApi.Middlewares
{
    public sealed class GlobalExceptionHandlerMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;

        public GlobalExceptionHandlerMiddleware(
            RequestDelegate next,
            ILogger<GlobalExceptionHandlerMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no controlado");

                var error = HttpErrorResponse.From(ex);

                context.Response.ContentType = MediaTypeNames.Application.Json;
                context.Response.StatusCode = error.StatusCode;
                await context.Response.WriteAsJsonAsync(error);
            }
        }
    }
}
