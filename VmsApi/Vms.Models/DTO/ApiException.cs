using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{
    public class ApiException : Exception
    {
        public HttpStatusCode StatusCode { get; }
        public string ErrorContent { get; }

        public ApiException(HttpStatusCode statusCode, string errorContent, string message) : base(message)
        {
            StatusCode = statusCode;
            ErrorContent = errorContent;
        }
    }
    public class ApiMessageResponseDto
    {
        public string Message { get; set; }
    }
}
