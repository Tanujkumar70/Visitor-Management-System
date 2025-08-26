// VmsApi/Controllers/EmployeesController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;
using Vms.Models;
using Vms.Models; // Using shared models
using Vms.Models.DTO;
using VmsApi.Repositories; // Using the repository directly

namespace VmsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class _EmployeesController : ControllerBase
    {
        private readonly IEmployeeRepository _employeeRepository;

        public _EmployeesController(IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        /// <summary>
        /// Retrieves a list of all active employees.
        /// </summary>
        /// <returns>A list of Employee objects.</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Employee>>> GetEmployees()
        {
            var employees = await _employeeRepository.GetAllEmployeesAsync();
            return Ok(employees);
        }

        [HttpGet("SearchEmployees")]
        [ProducesResponseType(typeof(IEnumerable<Employee>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<ActionResult<IEnumerable<Employee>>> SearchEmployees(string searchTerm)
        {            
            try
            {
                var employees = await _employeeRepository.SearchEmployeesAsync(searchTerm);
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
                return StatusCode(500, new { message = "An error occurred while cancelling the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Retrieves a single employee by their system-generated ID.
        /// </summary>
        /// <param name="id">The system-generated ID of the employee.</param>
        /// <returns>An Employee object if found, otherwise NotFound.</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<Employee>> GetEmployeeById(int id)
        {
            var employee = await _employeeRepository.GetEmployeeByIdAsync(id);
            if (employee == null)
            {
                return NotFound($"Employee with ID {id} not found.");
            }
            return Ok(employee);
        }

        // You can add more endpoints here for Create, Update, Delete if needed for employee management.
    }
}
