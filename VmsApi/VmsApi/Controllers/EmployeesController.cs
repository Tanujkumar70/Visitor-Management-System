using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Vms.Models.DTO;
using VmsApi.Services; // Your Employee Management Service

namespace VmsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // All employee management endpoints require authentication
    public class EmployeesController : ControllerBase
    {
        private readonly IEmployeeManagementService _employeeManagementService;

        public EmployeesController(IEmployeeManagementService employeeManagementService)
        {
            _employeeManagementService = employeeManagementService;
        }

        private int GetCurrentEmployeeSystemGeneratedId()
        {
            var employeeIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(employeeIdClaim) || !int.TryParse(employeeIdClaim, out int employeeSystemGeneratedId))
            {
                throw new UnauthorizedAccessException("Employee ID claim not found or invalid.");
            }
            return employeeSystemGeneratedId;
        }

        /// <summary>
        /// Retrieves an employee by their system-generated ID.
        /// Requires 'CanViewEmployees' permission.
        /// </summary>
        /// <param name="id">The system-generated ID of the employee to retrieve.</param>
        /// <returns>An EmployeeDetailsDto object.</returns>
        [HttpGet("{id}")]
        //[Authorize(Policy = "CanViewEmployees")]
        [ProducesResponseType(typeof(EmployeeDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetEmployeeById(int id)
        {
            try
            {
                var employee = await _employeeManagementService.GetEmployeeDetailsByIdAsync(id);
                if (employee == null)
                {
                    return NotFound($"Employee with ID {id} not found.");                    
                }
                return Ok(employee);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving the employee.", details = ex.Message });
            }
        }

        /// <summary>
        /// Retrieves an employee by their user-defined Employee ID.
        /// Requires 'CanViewEmployees' permission.
        /// </summary>
        /// <param name="employeeId">The user-defined Employee ID of the employee to retrieve.</param>
        /// <returns>An EmployeeDetailsDto object.</returns>
        [HttpGet("by-empid/{employeeId}")]
        //[Authorize(Policy = "CanViewEmployees")]
        [ProducesResponseType(typeof(EmployeeDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetEmployeeByEmployeeId(string employeeId)
        {
            try
            {
                var employee = await _employeeManagementService.GetEmployeeByEmpIdAsync(employeeId);
                if (employee == null)
                {
                    return NotFound($"Employee with Employee ID '{employeeId}' not found.");
                }
                return Ok(employee);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving the employee.", details = ex.Message });
            }
        }

        /// <summary>
        /// Retrieves all employees.
        /// Requires 'CanViewEmployees' permission.
        /// </summary>
        /// <returns>A list of EmployeeDetailsDto objects.</returns>
        [HttpGet("Employees")]        
        [Authorize(Policy = "CanManageAllEmployees")]       
        [ProducesResponseType(typeof(IEnumerable<EmployeeDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllEmployees()
        {
            try
            {
                var employees = await _employeeManagementService.GetAllEmployeesAsync();
                return Ok(employees);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving employees.", details = ex.Message });
            }
        }

        /// <summary>
        /// Searches for employees by name or employee ID.
        /// Requires 'CanViewEmployees' permission.
        /// </summary>
        /// <param name="searchTerm">The term to search for (min 4 characters).</param>
        /// <returns>A list of matching EmployeeDetailsDto objects.</returns>
        [HttpGet("SearchEmployees")]
        //[Authorize(Policy = "CanViewEmployees")]
        [ProducesResponseType(typeof(IEnumerable<EmployeeDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> SearchEmployees([FromQuery] string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm) || searchTerm.Length < 4)
            {
                return BadRequest(new { message = "Search term must be at least 4 characters long." });
            }

            try
            {
                var employees = await _employeeManagementService.SearchEmployeesAsync(searchTerm);
                return Ok(employees);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while searching for employees.", details = ex.Message });
            }
        }


        /// <summary>
        /// Creates a new employee record along with initial department and role assignments.
        /// Requires 'CanManageEmployees' permission.
        /// </summary>
        /// <param name="employeeDto">The data for the new employee.</param>
        /// <returns>The newly created EmployeeDetailsDto.</returns>
        [HttpPost]
        //[Authorize(Policy = "RequireFacilityAppAdminRole")]
        [Authorize(Policy = "CanManageFacilityData")]
        [ProducesResponseType(typeof(EmployeeDetailsDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateEmployee([FromBody] EmployeeCreateDto employeeDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var newEmployee = await _employeeManagementService.CreateEmployeeAsync(employeeDto);
                return CreatedAtAction(nameof(GetEmployeeById), new { id = newEmployee.SystemGeneratedEmployeeId }, newEmployee);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while creating the employee.", details = ex.Message });
            }            
        }

        /// <summary>
        /// Updates an existing employee record along with their department and role assignments.
        /// Requires 'CanManageEmployees' permission.
        /// </summary>
        /// <param name="id">The system-generated ID of the employee to update.</param>
        /// <param name="employeeDto">The updated data for the employee.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{id}")]
        //[Authorize(Policy = "RequireFacilityAppAdminRole")]
        [Authorize(Policy = "CanManageFacilityData")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateEmployee(int id, [FromBody] EmployeeUpdateDto employeeDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _employeeManagementService.UpdateEmployeeAsync(id, employeeDto);
                return Ok(new { message = "Employee details updated." });
                //return NoContent();
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message }); // Could be 404 if not found during update check
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while updating the employee.", details = ex.Message });
            }
        }
        
        [HttpPut("{employeeId}/updatepassword")]
        //[Authorize(Policy = "CanManageFacilityData")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateEmployeePassword(int employeeId, [FromBody] EmployeeUpdatePasswordDto employeeUpdatePasswordDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _employeeManagementService.UpdateEmployeePasswordAsync(employeeId, employeeUpdatePasswordDto);
                return Ok(new { message = "Employee details updated." });
                //return NoContent();
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message }); // Could be 404 if not found during update check
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while updating the employee.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes an employee by their system-generated ID.
        /// Requires 'CanManageEmployees' permission.
        /// </summary>
        /// <param name="id">The system-generated ID of the employee to delete.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpDelete("{id}")]
        //[Authorize(Policy = "RequireFacilityAppAdminRole")]
        [Authorize(Policy = "CanManageFacilityData")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteEmployee(int id)
        {
            try
            {
                await _employeeManagementService.DeleteEmployeeAsync(id);
                return Ok(new { message = "Employee deleted." });
            }
            catch (ApplicationException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while deleting the employee.", details = ex.Message });
            }
        }

        /// <summary>
        /// Sets the department assignments for an employee. This replaces all existing assignments.
        /// Requires 'CanManageEmployeeAssignments' permission.
        /// </summary>
        /// <param name="employeeId">The system-generated ID of the employee.</param>
        /// <param name="assignmentDto">The new list of department assignments.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{employeeId}/departments")]
        //[Authorize(Policy = "RequireFacilityAppAdminRole")]
        [Authorize(Policy = "CanManageFacilityData")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> SetEmployeeDepartmentAssignments(int employeeId, [FromBody] EmployeeDepartmentAssignmentDto assignmentDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (assignmentDto.EmployeeId != employeeId)
            {
                return BadRequest(new { message = "Employee ID in route and body must match." });
            }

            try
            {
                await _employeeManagementService.SetEmployeeDepartmentAssignmentsAsync(employeeId, assignmentDto);
                return Ok(new { message = "Details updated." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while setting employee department assignments.", details = ex.Message });
            }
        }

        [HttpPut("{employeeId}/resetpasswordbyfaciltyappadmin")]
        [Authorize(Policy = "RequireFacilityAppAdminRole")]
        [Authorize(Policy = "CanManageFacilityData")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ResetEmployeePasswordByFacilityAppAdmin(int employeeId, [FromBody] EmployeeResetPasswordDto employeeResetPasswordDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _employeeManagementService.ResetEmployeePasswordAsync(employeeId, employeeResetPasswordDto);
                return Ok(new { message = "Employee details updated." });
                //return NoContent();
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message }); // Could be 404 if not found during update check
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while updating the employee.", details = ex.Message });
            }
        }

        [HttpPut("{employeeId}/resetpasswordbysuperadmin")]
        [Authorize(Policy = "RequireSuperAdminRole")]
        [Authorize(Policy = "CanManageUsersAndRoles")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ResetEmployeePasswordBySuperAdmin(int employeeId, [FromBody] EmployeeResetPasswordDto employeeResetPasswordDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _employeeManagementService.ResetEmployeePasswordAsync(employeeId, employeeResetPasswordDto);
                return Ok(new { message = "Employee details updated." });
                //return NoContent();
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message }); // Could be 404 if not found during update check
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while updating the employee.", details = ex.Message });
            }
        }

        /// <summary>
        /// Sets the role assignments for an employee. This replaces all existing assignments.
        /// Requires 'CanManageEmployeeAssignments' permission.
        /// </summary>
        /// <param name="employeeId">The system-generated ID of the employee.</param>
        /// <param name="assignmentDto">The new list of role IDs.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{employeeId}/roles")]
        [Authorize(Policy = "RequireSuperAdminRole")]
        [Authorize(Policy = "CanManageUsersAndRoles")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> SetEmployeeRoleAssignments(int employeeId, [FromBody] UserRoleAssignmentDto assignmentDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (assignmentDto.EmployeeId != employeeId)
            {
                return BadRequest(new { message = "Employee ID in route and body must match." });
            }

            try
            {
                await _employeeManagementService.SetEmployeeRoleAssignmentsAsync(employeeId, assignmentDto);
                return Ok(new { message = "Details updated." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while setting employee role assignments.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets employees created by the currently logged-in employee.
        /// </summary>
        [HttpGet("createdbyme")]
    //    [Authorize(Policy = "CanViewOwnCreatedEmployees")]
        [ProducesResponseType(typeof(IEnumerable<EmployeeDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetCreatedEmployees()
        {
            try
            {
                // 🔑 get current logged-in employee’s ID
                var creatorEmployeeId = GetCurrentEmployeeSystemGeneratedId();

                // 🔑 call service layer
                var employees = await _employeeManagementService.GetCreatedEmployeesAsync(creatorEmployeeId);

                return Ok(employees);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while fetching employees.", details = ex.Message });
            }
        }

    }
}
