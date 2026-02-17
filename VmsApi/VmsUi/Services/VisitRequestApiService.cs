using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Vms.Helper;
using Vms.Models;
using Vms.Models.DTO;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace VmsUi.Services
{
    public class VisitRequestApiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiBaseUrl;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<VisitRequestApiService> _logger;

        public VisitRequestApiService(HttpClient httpClient, IConfiguration configuration, IHttpContextAccessor httpContextAccessor, ILogger<VisitRequestApiService> logger)
        {
            _httpClient = httpClient;
            _apiBaseUrl = configuration.GetValue<string>("ApiSettings:BaseUrl")?.TrimEnd('/');
            _httpClient.Timeout = TimeSpan.FromSeconds(300);
            _httpContextAccessor = httpContextAccessor;
            _logger= logger;
        }
        public async Task<T> PostAsync<T>(string endpoint, HttpContent content)
        {
            string tempUrl = $"{_apiBaseUrl}/{endpoint}";
            _logger.LogInformation("API Method: POST " + Environment.NewLine + tempUrl);
            var response = await _httpClient.PostAsync(tempUrl, content);
            await EnsureSuccessStatusCode(response);
            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<T> PutAsync<T>(string endpoint, HttpContent content)
        {
            string tempUrl = $"{_apiBaseUrl}/{endpoint}";
            _logger.LogInformation("API Method: PUT " + Environment.NewLine + tempUrl);
            //var response = await _httpClient.PutAsync($"{_apiBaseUrl.TrimEnd('/')}/{endpoint.TrimStart('/')}", content);
            var response = await _httpClient.PutAsync(tempUrl, content);
            await EnsureSuccessStatusCode(response);
            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }



        public async Task<T> GetAsync<T>(string endpoint)
        {
            string tempUrl = $"{_apiBaseUrl}/{endpoint}";
            _logger.LogInformation("API Method: GET " + Environment.NewLine + tempUrl);
            var response = await _httpClient.GetAsync(tempUrl);
            await EnsureSuccessStatusCode(response);
            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        private async Task EnsureSuccessStatusCode(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new ApiException(response.StatusCode, errorContent, $"API call failed with status code {response.StatusCode}. Error: {errorContent}");
            }
        }

        /// <summary>
        /// Adds the JWT token from session to the request headers
        /// </summary>
        private void AddAuthorizationHeader()
        {
            var token = _httpContextAccessor.HttpContext?.Session.GetString(ConstVariable.KeyToken); // ✅ use constant
            _httpClient.DefaultRequestHeaders.Authorization =
                string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
        }       

        public async Task<VisitRequestDetailsDto> CreateVisitRequestAsync(VisitRequestCreateDto requestDto)
        {
            AddAuthorizationHeader();

            var jsonContent = new StringContent(
                JsonSerializer.Serialize(requestDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );
            return await PostAsync<VisitRequestDetailsDto>("VisitRequests", jsonContent);                        
        }

        public async Task<VisitRequest> GetVisitRequestByIdAsync(int id)
        {
            AddAuthorizationHeader();
            return await GetAsync<VisitRequest>($"VisitRequests/{id}");            
        }

        public async Task<List<Employee>> GetEmployeesAsync()
        {
            AddAuthorizationHeader();
            return await GetAsync<List<Employee>>($"Employees");           
        }

        public async Task<List<Facility>> GetFacilitiesAsync()
        {
            AddAuthorizationHeader();
            return await GetAsync<List<Facility>>($"Facilities");            
        }

        public async Task<List<Employee>> SearchEmployeesAsync(string term)
        {
            AddAuthorizationHeader();
            return await GetAsync<List<Employee>>($"Employees/SearchEmployees?searchTerm={Uri.EscapeDataString(term)}");          
        }

        public async Task<LoginResponse> CheckLoginCredential(LoginRequestDto loginRequestDto)
        {           
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(loginRequestDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PostAsync<LoginResponse>("Auth/login", jsonContent);          
        }

        public async Task<List<VisitRequestDetailsDto>> GetMyRequestsAsync()
        {
            AddAuthorizationHeader();
            return await GetAsync<List<VisitRequestDetailsDto>>("VisitRequests/MyRequests");
        }


        /// <summary>
        /// Fetches full visit request details by ID (DTO version)
        /// </summary>
        public async Task<VisitRequestDetailsDto> GetVisitRequestDetailsAsync(int requestId)
        {
            AddAuthorizationHeader();
            return await GetAsync<VisitRequestDetailsDto>($"VisitRequests/{requestId}");
        }

        public async Task<List<VisitRequestSummaryDto>> GetHodInboxRequestsAsync()
        {
            AddAuthorizationHeader();
            return await GetAsync<List<VisitRequestSummaryDto>>("VisitRequests/dashboard/hod/pending");
        }

        // ✅ Facility Admin Inbox
        public async Task<List<VisitRequestSummaryDto>> GetFacilityAdminInboxRequestsAsync()
        {
            AddAuthorizationHeader();
            return await GetAsync<List<VisitRequestSummaryDto>>("VisitRequests/dashboard/facilityadmin/pending");
        }

        // ✅ Security Desk 1 Inbox
        public async Task<List<VisitRequestSummaryDto>> GetSecurityDesk1InboxRequestsAsync()
        {
            AddAuthorizationHeader();
            return await GetAsync<List<VisitRequestSummaryDto>>("VisitRequests/dashboard/securitydesk1/pending");
        }

        // ✅ Security Desk 2 Inbox
        public async Task<List<VisitRequestSummaryDto>> GetSecurityDesk2InboxRequestsAsync()
        {
            AddAuthorizationHeader();
            return await GetAsync<List<VisitRequestSummaryDto>>("VisitRequests/dashboard/securitydesk2/pending");
        }

        
        // ---------------- Approve ----------------
        public async Task<ApiMessageResponseDto> RequestApproveHod(ApprovalActionDto data)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PutAsync<ApiMessageResponseDto>("VisitRequests/approve/hod", jsonContent);
        }

        public async Task<ApiMessageResponseDto> RequestApproveFacilityAdmin(ApprovalActionDto data)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PutAsync<ApiMessageResponseDto>("VisitRequests/approve/facilityadmin", jsonContent);
        }

        public async Task<ApiMessageResponseDto> RequestApproveSecurityDesk1(ApprovalActionDto data)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PutAsync<ApiMessageResponseDto>("VisitRequests/approve/securitydesk1", jsonContent);
        }

        public async Task<ApiMessageResponseDto> RequestApproveSecurityDesk2(ApprovalActionDto data)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PutAsync<ApiMessageResponseDto>("VisitRequests/approve/securitydesk2", jsonContent);
        }

        // ---------------- Reject ----------------
        public async Task<ApiMessageResponseDto> RequestRejectHod(ApprovalActionDto data)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PutAsync<ApiMessageResponseDto>("VisitRequests/reject/hod", jsonContent);
        }

        public async Task<ApiMessageResponseDto> RequestRejectFacilityAdmin(ApprovalActionDto data)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PutAsync<ApiMessageResponseDto>("VisitRequests/reject/facilityadmin", jsonContent);
        }

        public async Task<ApiMessageResponseDto> RequestRejectSecurityDesk1(ApprovalActionDto data)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PutAsync<ApiMessageResponseDto>("VisitRequests/reject/securitydesk1", jsonContent);
        }

        public async Task<ApiMessageResponseDto> RequestRejectSecurityDesk2(ApprovalActionDto data)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PutAsync<ApiMessageResponseDto>("VisitRequests/reject/securitydesk2", jsonContent);
        }

        // ---------------- Clarify ----------------
        public async Task<string> RequestClarify(ApprovalActionDto data)
        {
            AddAuthorizationHeader();

            var jsonContent = new StringContent(
                JsonSerializer.Serialize(data, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            // Build absolute URL using _apiBaseUrl
            var url = $"{_apiBaseUrl}/VisitRequests/returnforclarification";

            var response = await _httpClient.PutAsync(url, jsonContent);

            var responseBody = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                // Show the exact API response message to debug
                throw new ApplicationException(
                    $"API call failed ({(int)response.StatusCode} {response.StatusCode}): {responseBody}"
                );
            }

            var jsonDoc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return jsonDoc.RootElement.GetProperty("message").GetString();
        }


        public async Task<ApiMessageResponseDto> ChangePasswordAsync(EmployeeUpdatePasswordDto employeeUpdatePasswordDto)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                 JsonSerializer.Serialize(employeeUpdatePasswordDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                 Encoding.UTF8,
                 "application/json"
             );

            return await PutAsync<ApiMessageResponseDto>("Employees/" + employeeUpdatePasswordDto.EmployeeId + "/updatepassword", jsonContent);
        }

        public async Task<ApiMessageResponseDto> ResetPasswordAsync(EmployeeResetPasswordDto employeeResetPasswordDto)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                 JsonSerializer.Serialize(employeeResetPasswordDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                 Encoding.UTF8,
                 "application/json"
             );

            return await PutAsync<ApiMessageResponseDto>("Employees/" + employeeResetPasswordDto.SystemGeneratedEmployeeId + "/resetpasswordbyfaciltyappadmin", jsonContent);
        }
        public async Task<List<VisitRequestDetailsDto>> GetReportRequestsAsync(DateTime? fromDate, DateTime? toDate)
        {
            AddAuthorizationHeader();
            var url = $"VisitRequests/Report?fromDate={fromDate:yyyy-MM-dd}&toDate={toDate:yyyy-MM-dd}";
            return await GetAsync<List<VisitRequestDetailsDto>>(url);
        }


        public async Task<EmployeeCreateDto> CreateEmployeeAsync(EmployeeCreateDto requestDto)
        {
            AddAuthorizationHeader();

            var jsonContent = new StringContent(
                JsonSerializer.Serialize(requestDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            return await PostAsync<EmployeeCreateDto>("Employees", jsonContent);
        }

        public async Task<List<DepartmentDetailsDto>> GetDepartmentsAsync()
        {
            AddAuthorizationHeader();
            return await GetAsync<List<DepartmentDetailsDto>>($"Departments");
        }

        public async Task<List<EmployeeDetailsDto>> GetCreatedEmployeesAsync()
        {
            AddAuthorizationHeader(); 
            return await GetAsync<List<EmployeeDetailsDto>>("Employees/createdbyme");
        }
        public async Task<EmployeeDetailsDto> GetEmployeeByIdAsync(string id)
        {
            AddAuthorizationHeader();
            // This calls the GET endpoint to fetch a single employee's data
            return await GetAsync<EmployeeDetailsDto>($"Employees/{id}");
        }
        public async Task<EmployeeUpdateDto> UpdateEmployeeAsync(EmployeeUpdateDto dto)
        {
            AddAuthorizationHeader();
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(dto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            // This calls the PUT endpoint to save changes
            // Note: Ensure your API endpoint path matches "Employees"
            return await PutAsync<EmployeeUpdateDto>("Employees", jsonContent);
        }


    }
}
