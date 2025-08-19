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

        /// <summary>
        /// Adds the JWT token from session to the request headers
        /// </summary>
        private void AddAuthorizationHeader()
        {
            var token = _httpContextAccessor.HttpContext?.Session.GetString(ConstVariable.KeyToken); // ✅ use constant
            _httpClient.DefaultRequestHeaders.Authorization =
                string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token);
        }


        public async Task<int?> CreateVisitRequestAsync(VisitRequestCreateDto requestDto)
        {
            AddAuthorizationHeader();

            var jsonContent = new StringContent(
                JsonSerializer.Serialize(requestDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync($"{_apiBaseUrl}/VisitRequests", jsonContent);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<int>(responseContent);
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            System.Console.WriteLine($"Error creating visit request: {response.StatusCode} - {errorContent}");
            return null;
        }

        public async Task<VisitRequest> GetVisitRequestByIdAsync(int id)
        {
            AddAuthorizationHeader();
            var response = await _httpClient.GetAsync($"{_apiBaseUrl}/VisitRequests/{id}");

            if (response.IsSuccessStatusCode)
            {
                var jsonContent = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<VisitRequest>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }

            System.Console.WriteLine($"Error fetching visit request: {response.StatusCode}");
            return null;
        }

        public async Task<List<Employee>> GetEmployeesAsync()
        {
            AddAuthorizationHeader();
            var response = await _httpClient.GetAsync($"{_apiBaseUrl}/Employees");
            response.EnsureSuccessStatusCode();

            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<Employee>>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<List<Facility>> GetFacilitiesAsync()
        {
            AddAuthorizationHeader();
            var response = await _httpClient.GetAsync($"{_apiBaseUrl}/Facilities");
            response.EnsureSuccessStatusCode();

            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<Facility>>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<List<Employee>> SearchEmployeesAsync(string term)
        {
            AddAuthorizationHeader();
            var url = $"{_apiBaseUrl}/Employees/SearchEmployees?searchTerm={Uri.EscapeDataString(term)}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<Employee>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        public async Task<LoginResponse> CheckLoginCredential(LoginRequestDto loginRequestDto)
        {
            // Login does not need token
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(loginRequestDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync($"{_apiBaseUrl}/Auth/login", jsonContent);

            var responseContent = await response.Content.ReadAsStringAsync();
            System.Console.WriteLine($"Login API response: {responseContent}");

            if (response.IsSuccessStatusCode)
            {
                var loginResponse = JsonSerializer.Deserialize<LoginResponse>(responseContent,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                // Store JWT token string in session
                if (loginResponse?.Token != null && !string.IsNullOrEmpty(loginResponse.Token.TokenId))
                {
                   _httpContextAccessor.HttpContext.Session.SetString(ConstVariable.KeyToken, loginResponse.Token.TokenId);
                }

                return loginResponse;
            }

            {
                System.Console.WriteLine($"Error validating login: {response.StatusCode} - {responseContent}");
                return null;
            }
        }
    }
}
