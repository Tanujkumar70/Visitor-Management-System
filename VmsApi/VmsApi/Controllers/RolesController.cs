using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Vms.Models.DTO;
using VmsApi.Services; // Your Role Service

namespace VmsApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // All role endpoints require authentication
    public class RolesController : ControllerBase
    {
        private readonly IRoleService _roleService;

        public RolesController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        /// <summary>
        /// Retrieves a role by its ID, including its permissions.
        /// Requires 'CanViewRoles' permission.
        /// </summary>
        /// <param name="id">The ID of the role to retrieve.</param>
        /// <returns>A RoleDetailsDto object.</returns>
        [HttpGet("{id}")]
        [Authorize(Policy = "CanViewRoles")]
        [ProducesResponseType(typeof(RoleDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetRole(int id)
        {
            try
            {
                var role = await _roleService.GetRoleByIdAsync(id);
                if (role == null)
                {
                    return NotFound($"Role with ID {id} not found.");
                }
                return Ok(role);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving the role.", details = ex.Message });
            }
        }

        /// <summary>
        /// Retrieves all roles, including their permissions.
        /// Requires 'CanViewRoles' permission.
        /// </summary>
        /// <returns>A list of RoleDetailsDto objects.</returns>
        [HttpGet]
        [Authorize(Policy = "CanViewRoles")]
        [ProducesResponseType(typeof(IEnumerable<RoleDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllRoles()
        {
            try
            {
                var roles = await _roleService.GetAllRolesAsync();
                return Ok(roles);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while retrieving roles.", details = ex.Message });
            }
        }

        /// <summary>
        /// Creates a new role.
        /// Requires 'CanManageRoles' permission.
        /// </summary>
        /// <param name="roleDto">The data for the new role.</param>
        /// <returns>The newly created RoleDetailsDto.</returns>
        [HttpPost]
        [Authorize(Policy = "CanManageRoles")]
        [ProducesResponseType(typeof(RoleDetailsDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateRole([FromBody] RoleCreateDto roleDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                var newRole = await _roleService.CreateRoleAsync(roleDto);
                return CreatedAtAction(nameof(GetRole), new { id = newRole.RoleId }, newRole);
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
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while creating the role.", details = ex.Message });
            }
        }

        /// <summary>
        /// Updates an existing role.
        /// Requires 'CanManageRoles' permission.
        /// </summary>
        /// <param name="id">The ID of the role to update.</param>
        /// <param name="roleDto">The updated data for the role.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{id}")]
        [Authorize(Policy = "CanManageRoles")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] RoleUpdateDto roleDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            try
            {
                await _roleService.UpdateRoleAsync(id, roleDto);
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
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while updating the role.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes a role by its ID.
        /// Requires 'CanManageRoles' permission.
        /// </summary>
        /// <param name="id">The ID of the role to delete.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpDelete("{id}")]
        [Authorize(Policy = "CanManageRoles")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteRole(int id)
        {
            try
            {
                await _roleService.DeleteRoleAsync(id);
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
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while deleting the role.", details = ex.Message });
            }
        }

        /// <summary>
        /// Sets the permissions for a role. This replaces all existing permissions for the role.
        /// Requires 'CanManageRolePermissions' permission.
        /// </summary>
        /// <param name="roleId">The ID of the role.</param>
        /// <param name="assignmentDto">The new list of permission IDs.</param>
        /// <returns>A 204 No Content response if successful.</returns>
        [HttpPut("{roleId}/permissions")]
        [Authorize(Policy = "CanManageRolePermissions")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> SetRolePermissions(int roleId, [FromBody] RolePermissionAssignmentDto assignmentDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (assignmentDto.RoleId != roleId)
            {
                return BadRequest(new { message = "Role ID in route and body must match." });
            }

            try
            {
                await _roleService.SetRolePermissionsAsync(roleId, assignmentDto);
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
                return StatusCode(StatusCodes.Status500InternalServerError, new { message = "An error occurred while setting role permissions.", details = ex.Message });
            }
        }
    }
}
