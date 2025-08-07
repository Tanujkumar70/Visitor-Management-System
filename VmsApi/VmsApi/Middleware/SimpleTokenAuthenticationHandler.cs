using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using Vms.Models;
using VmsApi.Repositories;

namespace VmsApi.Middleware
{
    public class SimpleTokenAuthenticationHandler: AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly IEmployeeRepository _employeeRepository;

        public SimpleTokenAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            Microsoft.Extensions.Logging.ILoggerFactory logger,
            System.Text.Encodings.Web.UrlEncoder encoder,
            ISystemClock clock,
            IEmployeeRepository employeeRepository
            )
            : base(options, logger, encoder, clock)
        {
            _employeeRepository = employeeRepository;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            // 1. Check if the Authorization header exists and starts with "Bearer "
            if (!Request.Headers.ContainsKey("Authorization"))
            {
                return AuthenticateResult.Fail("Missing Authorization Header");
            }

            string authorizationHeader = Request.Headers["Authorization"];
            if (!authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return AuthenticateResult.Fail("Invalid Authorization Scheme. Expected Bearer.");
            }

            // 2. Extract the token (GUID) from the header
            string tokenString = authorizationHeader.Substring("Bearer ".Length).Trim();
            if (string.IsNullOrEmpty(tokenString))
            {
                return AuthenticateResult.Fail("Missing token.");
            }

            // 3. Validate the token against the database
            Token token = await _employeeRepository.GetValidTokenAsync(tokenString);

            if (token == null)
            {
                return AuthenticateResult.Fail("Invalid or expired token.");
            }

            // 4. Retrieve employee details, roles, and permissions using the employee ID from the token
            Employee employee = await _employeeRepository.GetEmployeeByIdAsync(token.EmployeeId);
            if (employee == null || !employee.IsActive)
            {
                return AuthenticateResult.Fail("Associated employee not found or inactive.");
            }

            IEnumerable<string> roles = await _employeeRepository.GetEmployeeRolesAsync(employee.SystemGeneratedEmployeeId);
            IEnumerable<string> permissions = await _employeeRepository.GetEmployeePermissionsAsync(employee.SystemGeneratedEmployeeId);

            // 5. Create claims identity
            var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, employee.SystemGeneratedEmployeeId.ToString()),
             new Claim("systemGeneratedEmployeeId", employee.SystemGeneratedEmployeeId.ToString()),
            new Claim("EmployeeId", employee.EmployeeId), // The human-readable EmployeeID
            new Claim("FullName", employee.Name) // Custom claim for full name
        };

            // Add roles as claims
            foreach (var role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            // Add permissions as custom claims
            foreach (var permission in permissions)
            {
                claims.Add(new Claim("Permission", permission)); // Custom claim for permissions
            }

            var identity = new ClaimsIdentity(claims, Scheme.Name);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);

            return AuthenticateResult.Success(ticket);
        }
    }
}
