using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace VmsApi.Middleware
{
    public class RequestResponseLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestResponseLoggingMiddleware> _logger;
        private readonly bool _isEnabled;

        public RequestResponseLoggingMiddleware(
            RequestDelegate next,
            ILogger<RequestResponseLoggingMiddleware> logger,
            IConfiguration configuration)
        {
            _next = next;
            _logger = logger;
            // Read the configuration setting during middleware initialization
            _isEnabled = configuration.GetValue<bool>("RequestLogging:Enabled");
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (_isEnabled)
            {
                // Log the incoming request
                await LogRequest(context.Request);

                // Capture the response
                var originalBodyStream = context.Response.Body;
                await using var responseBody = new MemoryStream();
                context.Response.Body = responseBody;

                // Pass the request to the next middleware
                await _next(context);

                // Log the outgoing response
                await LogResponse(context.Response);

                // Restore the original response body stream
                responseBody.Seek(0, SeekOrigin.Begin);
                await responseBody.CopyToAsync(originalBodyStream);
                context.Response.Body = originalBodyStream;
            }
            else
            {
                // If logging is disabled, just pass the request to the next middleware without logging
                await _next(context);
            }
        }

        private async Task LogRequest(HttpRequest request)
        {
            request.EnableBuffering();
            var requestBody = await new StreamReader(request.Body, Encoding.UTF8).ReadToEndAsync();
            request.Body.Seek(0, SeekOrigin.Begin);
            _logger.LogInformation($"Incoming Request: {request.Scheme} {request.Host}{request.Path} {request.QueryString} | Payload: {requestBody}");
        }

        private async Task LogResponse(HttpResponse response)
        {
            response.Body.Seek(0, SeekOrigin.Begin);
            var responseBody = await new StreamReader(response.Body).ReadToEndAsync();
            _logger.LogInformation($"Outgoing Response: Status Code {response.StatusCode} | Body: {responseBody}");
        }
    }
}



