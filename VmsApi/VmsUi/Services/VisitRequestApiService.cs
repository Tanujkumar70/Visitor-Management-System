// VmsUi/Services/VisitRequestApiService.cs
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Vms.Models;
using Vms.Models.DTO;

namespace VmsUi.Services
{
    public class VisitRequestApiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiBaseUrl;

        public VisitRequestApiService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _apiBaseUrl = configuration.GetValue<string>("ApiSettings:BaseUrl");
            _httpClient.Timeout = TimeSpan.FromSeconds(300);
        }

        /// <summary>
        /// Calls the backend API to create a new visit request.
        /// </summary>
        /// <param name="requestDto">The DTO containing visit request data.</param>
        /// <returns>The RequestId of the newly created visit request, or null on failure.</returns>
        public async Task<int?> CreateVisitRequestAsync(VisitRequestCreateDto requestDto)
        {
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(requestDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync($"{_apiBaseUrl}/VisitRequests", jsonContent);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                // Assuming the backend returns the new RequestId directly
                return JsonSerializer.Deserialize<int>(responseContent);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                System.Console.WriteLine($"Error creating visit request: {response.StatusCode} - {errorContent}");
                return null;
            }
        }

        /// <summary>
        /// Calls the backend API to get a visit request by ID.
        /// </summary>
        /// <param name="id">The ID of the visit request to retrieve.</param>
        /// <returns>A VisitRequest object, or null if not found.</returns>
        public async Task<VisitRequest> GetVisitRequestByIdAsync(int id)
        {
            var response = await _httpClient.GetAsync($"{_apiBaseUrl}/VisitRequests/{id}");

            if (response.IsSuccessStatusCode)
            {
                var jsonContent = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<VisitRequest>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            else
            {
                System.Console.WriteLine($"Error fetching visit request: {response.StatusCode}");
                return null;
            }
        }

        /// <summary>
        /// Fetches employees from the API.
        /// </summary>
        public async Task<List<Employee>> GetEmployeesAsync()
        {
            var response = await _httpClient.GetAsync($"{_apiBaseUrl}/Employees"); // Assuming /api/Employees endpoint
            response.EnsureSuccessStatusCode();
            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<Employee>>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }

        /// <summary>
        /// Fetches facilities from the API.
        /// </summary>
        public async Task<List<Facility>> GetFacilitiesAsync()
        {
            var response = await _httpClient.GetAsync($"{_apiBaseUrl}/Facilities"); // Assuming /api/Facilities endpoint
            response.EnsureSuccessStatusCode();
            var jsonContent = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<Facility>>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        public async Task<List<Employee>> SearchEmployeesAsync(string term)
        {
            string url = $"{_apiBaseUrl}/Employees/SearchEmployees?searchTerm={Uri.EscapeDataString(term)}";

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<List<Employee>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }

        public async Task<LoginResponse> CheckLoginCredential(LoginRequestDto loginRequestDto)
        {
            var jsonContent = new StringContent(
                JsonSerializer.Serialize(loginRequestDto, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                Encoding.UTF8,
                "application/json"
            );

            var response = await _httpClient.PostAsync($"{_apiBaseUrl}/Auth/login", jsonContent);

            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();
                // Assuming the backend returns the new RequestId directly
                return JsonSerializer.Deserialize<LoginResponse>(responseContent);
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                System.Console.WriteLine($"Error validating login: {response.StatusCode} - {errorContent}");
                return null;
            }
        }







    }
}
