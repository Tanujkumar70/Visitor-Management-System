// VmsApi/Controllers/AuthController.cs
using Microsoft.AspNetCore.Mvc;
using VmsApi.Repositories; // Ensure this namespace is correct for VmsRepository
using Vms.Models;     // Ensure this namespace is correct for Employee and Token models
using Vms.Models.DTO;
using Vms.Helper;

namespace VmsApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly IEmployeeRepository _repo;

        public AuthController(IEmployeeRepository repo)
        {
            _repo = repo;
        }

        /// <summary>
        /// Handles user login using EmployeeID and Password.
        /// In a real application, this would involve robust password hashing and verification.
        /// For this example, it checks if the EmployeeID exists and issues a token.
        /// </summary>
        /// <param name="request">Login credentials (EmployeeID and Password).</param>
        /// <returns>An authentication token if successful, or Unauthorized/BadRequest.</returns>
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequestDto request)
        {           
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // --- UPDATED: Use GetEmployeeByEmployeeIdAsync ---
            var employee = await _repo.GetEmployeeHashDetailsByEmpIdAsync(request.EmployeeId);

            if (employee == null || !employee.IsActive) // Check if employee exists and is active
            {
                return Unauthorized("Invalid credentials or inactive account.");
            }

            // --- IMPORTANT: Password Validation (Simulated) ---
            // In a real application:
            // 1. Hash the provided request.Password using the same hashing algorithm
            //    used when the employee's PasswordHash was stored.
            // 2. Compare the generated hash with employee.PasswordHash.
            //    DO NOT store or compare plain text passwords.
            if (employee.PasswordHash != request.Password) // This is a SIMPLIFIED check for demonstration
            {
                // You should use a secure password hashing library (e.g., BCrypt.NET)
                // if (PasswordHasher.VerifyPassword(request.Password, employee.PasswordHash))
                // { ... } else { return Unauthorized(); }
                return Unauthorized("Invalid credentials.");
            }
            // --- END Password Validation ---
            
            // If authentication is successful:
            var token = await _repo.CreateTokenAsync(employee.SystemGeneratedEmployeeId);
            var roles = (await _repo.GetEmployeeRolesAsync(employee.SystemGeneratedEmployeeId)).ToList();
            var permissions = (await _repo.GetEmployeePermissionsAsync(employee.SystemGeneratedEmployeeId)).ToList();
            
            var loginResponse = new LoginResponse
            {
                Token = token, // Return the simple Token object
                SystemGeneratedEmployeeId = employee.SystemGeneratedEmployeeId,
                EmployeeId = employee.EmployeeId,
                Name = employee.Name,
                Roles = roles,
                Permissions = permissions,
                EmployeeDepartments = employee.EmployeeDepartments,
            };

            return Ok(loginResponse);          
        }
        // DTO for change password request
        public class ChangePasswordDto
        {
            public string UserName { get; set; } // or EmployeeId
            public string OldPassword { get; set; }
            public string NewPassword { get; set; }
        }

        // Inside AuthController.cs
        [HttpPut("changepassword")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // 1. Find employee
            var employee = await _repo.GetEmployeeHashDetailsByEmpIdAsync(model.UserName);
            if (employee == null || !employee.IsActive)
                return Unauthorized("User not found or inactive.");

            // 2. Validate old password (⚠️ right now you are comparing plain text)
            if (employee.PasswordHash != model.OldPassword)
                return BadRequest("Old password is incorrect.");

            // 3. Update password
            var result = await _repo.UpdatePasswordAsync(employee.SystemGeneratedEmployeeId, model.NewPassword);
            if (!result)
                return StatusCode(500, "Error updating password.");

            return Ok("Password changed successfully.");
        }

    }
}
