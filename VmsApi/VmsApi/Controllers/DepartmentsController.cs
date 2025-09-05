using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Vms.Models.DTO;
using VmsApi.Services;

namespace VmsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // All department endpoints require authentication
    public class DepartmentsController : ControllerBase
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentsController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        /// <summary>
        /// Retrieves a department by its ID.
        /// Requires 'CanViewDepartments' permission.
        /// </summary>
        /// <param name="id">The ID of the department to retrieve.</param>
        /// <returns>A DepartmentDetailsDto object.</returns>
        [HttpGet("{id}")]
        [Authorize(Policy = "CanViewDepartments")]
        [ProducesResponseType(typeof(DepartmentDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetDepartment(int id)
        {
            try
            {
                var department = await _departmentService.GetDepartmentByIdAsync(id);
                if (department == null)
                {
                    return NotFound($"Department with ID {id} not found.");
                }
                return Ok(department);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving the department.", details = ex.Message });
            }
        }

        /// <summary>
        /// Retrieves all departments.
        /// Requires 'CanViewDepartments' permission.
        /// </summary>
        /// <returns>A list of DepartmentDetailsDto objects.</returns>
        [HttpGet]
   //     [Authorize(Policy = "CanViewDepartments")]
        [ProducesResponseType(typeof(IEnumerable<DepartmentDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllDepartments()
        {
            try
            {
                var departments = await _departmentService.GetAllDepartmentsAsync();
                return Ok(departments);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving departments.", details = ex.Message });
            }
        }

        /// <summary>
        /// Creates a new department.
        /// Requires 'CanManageDepartments' permission.
        /// </summary>
        /// <param name="departmentDto">The data for the new department.</param>
        /// <returns>The newly created DepartmentDetailsDto.</returns>
        [HttpPost]
        [Authorize(Policy = "CanManageDepartments")]
        [ProducesResponseType(typeof(DepartmentDetailsDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateDepartment([FromBody] DepartmentCreateDto departmentDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var newDepartment = await _departmentService.CreateDepartmentAsync(departmentDto);
                return CreatedAtAction(nameof(GetDepartment), new { id = newDepartment.DepartmentId }, newDepartment);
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
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while creating the department.", details = ex.Message });
            }
        }

        /// <summary>
        /// Updates an existing department.
        /// Requires 'CanManageDepartments' permission.
        /// </summary>
        /// <param name="id">The ID of the department to update.</param>
        /// <param name="departmentDto">The updated data for the department.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{id}")]
        [Authorize(Policy = "CanManageDepartments")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateDepartment(int id, [FromBody] DepartmentUpdateDto departmentDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _departmentService.UpdateDepartmentAsync(id, departmentDto);
                return NoContent();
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
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while updating the department.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes a department by its ID.
        /// Requires 'CanManageDepartments' permission.
        /// </summary>
        /// <param name="id">The ID of the department to delete.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpDelete("{id}")]
        [Authorize(Policy = "CanManageDepartments")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            try
            {
                await _departmentService.DeleteDepartmentAsync(id);
                return NoContent();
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
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while deleting the department.", details = ex.Message });
            }
        }

        /// <summary>
        /// Sets an employee as the Head of Department (HOD) for a specific department.
        /// Requires 'CanManageDepartments' permission.
        /// </summary>
        /// <param name="departmentId">The ID of the department.</param>
        /// <param name="employeeId">The ID of the employee to set as HOD.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{departmentId}/sethod/{employeeId}")]
        [Authorize(Policy = "CanManageDepartments")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> SetDepartmentHod(int departmentId, int employeeId)
        {
            try
            {
                await _departmentService.SetDepartmentHodAsync(departmentId, employeeId);
                return NoContent();
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message }); // Could be 404 for department/employee not found
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while setting the HOD.", details = ex.Message });
            }
        }

        /// <summary>
        /// Removes the Head of Department (HOD) assignment for a specific department.
        /// Requires 'CanManageDepartments' permission.
        /// </summary>
        /// <param name="departmentId">The ID of the department.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{departmentId}/removehod")]
        [Authorize(Policy = "CanManageDepartments")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> RemoveDepartmentHod(int departmentId)
        {
            try
            {
                await _departmentService.RemoveDepartmentHodAsync(departmentId);
                return NoContent();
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
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while removing the HOD.", details = ex.Message });
            }
        }
    }
}
