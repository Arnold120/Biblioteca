namespace WebApi.Modelo
{
    public class HttpErrorResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; } = string.Empty;

        public HttpErrorResponse(int statusCode, string message)
        {
            StatusCode = statusCode;
            Message = message;
        }

        public static HttpErrorResponse From(Exception ex)
        {
            return ex switch
            {
                ArgumentException => new HttpErrorResponse(400, ex.Message),
                KeyNotFoundException => new HttpErrorResponse(404, ex.Message),
                UnauthorizedAccessException => new HttpErrorResponse(401, ex.Message),
                _ => new HttpErrorResponse(500, "Error interno del servidor")
            };
        }
    }
}
