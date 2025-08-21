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

namespace VmsUi.Services
{
    public class VisitRequestApiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiBaseUrl;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VisitRequestApiService(HttpClient httpClient, IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClient;
            _apiBaseUrl = configuration.GetValue<string>("ApiSettings:BaseUrl");
            _httpClient.Timeout = TimeSpan.FromSeconds(300);
            _httpContextAccessor = httpContextAccessor;
        }
        public async Task<T> PostAsync<T>(string endpoint, HttpContent content)
        {           
            var response = await _httpClient.PostAsync($"{_apiBaseUrl}/{endpoint}", content);
            await EnsureSuccessStatusCode(response);
            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<T> GetAsync<T>(string endpoint)
        {            
            var response = await _httpClient.GetAsync($"{_apiBaseUrl}/{endpoint}");
            await EnsureSuccessStatusCode(response);
            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<T>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        private async Task EnsureSuccessStatusCode(HttpResponseMessage response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                throw new ApiException(response.StatusCode, errorContent, $"API call failed with status code {response.StatusCode}.");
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

    }
}
