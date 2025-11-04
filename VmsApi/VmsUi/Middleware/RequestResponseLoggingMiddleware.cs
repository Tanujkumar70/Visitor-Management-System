using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace VmsUi.Middleware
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

                // 1. Log Request and get the body string for correlation
                var requestBodyText = await LogRequest(context.Request);

                // 2. Wrap the Response Stream
                // We capture the original stream to replace it with a seekable MemoryStream
                var originalBodyStream = context.Response.Body;
                using (var responseBody = new MemoryStream())
                {
                    // Set the temp stream as the actual response body
                    context.Response.Body = responseBody;

                    // 3. Continue the request pipeline
                    await _next(context);

                    // 4. Log Response
                    await LogResponse(context.Response, requestBodyText);

                    // 5. Copy the response back to the original stream
                    responseBody.Seek(0, SeekOrigin.Begin);
                    await responseBody.CopyToAsync(originalBodyStream);
                }
            }
            else
            {
                // If logging is disabled, just pass the request to the next middleware without logging
                await _next(context);
            }
        }

        //private async Task LogRequest(HttpRequest request)
        //{
        //    request.EnableBuffering();
        //    var requestBody = await new StreamReader(request.Body, Encoding.UTF8).ReadToEndAsync();
        //    request.Body.Seek(0, SeekOrigin.Begin);
        //    _logger.LogInformation($"Incoming Request: {request.Scheme} {request.Host}{request.Path} {request.QueryString} | Payload: {requestBody}");
        //}

        //private async Task LogResponse(HttpResponse response)
        //{
        //    response.Body.Seek(0, SeekOrigin.Begin);
        //    var responseBody = await new StreamReader(response.Body).ReadToEndAsync();
        //    _logger.LogInformation($"Outgoing Response: Status Code {response.StatusCode} | Body: {responseBody}");
        //}

        private async Task<string> LogRequest(HttpRequest request)
        {
            // Must enable buffering to allow multiple reads of the request stream
            request.EnableBuffering();

            // Read the request body
            var requestBody = await new StreamReader(request.Body, Encoding.UTF8).ReadToEndAsync();

            // Important: Reset the stream position to 0 so the controller/action can read it
            request.Body.Seek(0, SeekOrigin.Begin);

            var logMessage = new StringBuilder();
            logMessage.AppendLine("--- INCOMING REQUEST ---");
            logMessage.AppendLine($"URL: {request.Scheme}://{request.Host}{request.Path}{request.QueryString}");
            logMessage.AppendLine($"Method: {request.Method}");
            logMessage.AppendLine($"Controller/Action (Detected in Pipeline): {request.HttpContext.GetEndpoint()?.DisplayName ?? "N/A"}");
            logMessage.AppendLine($"Payload: {requestBody}");

            _logger.LogInformation(logMessage.ToString());
            return requestBody; // Return the body for correlation/context
        }

        private async Task LogResponse(HttpResponse response, string requestBody)
        {
            // We can now safely seek the temporary stream created in Invoke()
            response.Body.Seek(0, SeekOrigin.Begin);

            // Read the response body
            using var reader = new StreamReader(response.Body, Encoding.UTF8, leaveOpen: true);
            var responseBody = await reader.ReadToEndAsync();

            var logMessage = new StringBuilder();
            logMessage.AppendLine("--- OUTGOING RESPONSE ---");
            logMessage.AppendLine($"Status: {response.StatusCode}");
                        
            logMessage.AppendLine($"Request Payload Present:{(!string.IsNullOrEmpty(requestBody) ? "Yes" : "No")}");

            //logMessage.AppendLine($"Response Body: {responseBody}");

            // Log at a level that indicates success/failure based on status code
            if (response.StatusCode >= 200 && response.StatusCode < 300)
            {
                _logger.LogInformation(logMessage.ToString());
            }
            else
            {
                // Log 4xx and 5xx status codes as errors
                _logger.LogError(logMessage.ToString());
            }
        }
    }
}



