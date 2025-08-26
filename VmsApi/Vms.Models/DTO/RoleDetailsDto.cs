using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{
    /// <summary>
    /// DTO for detailed role information, including assigned permissions.
    /// </summary>
    public class RoleDetailsDto
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public List<PermissionDetailsDto> Permissions { get; set; } = new List<PermissionDetailsDto>();
    }

    /// <summary>
    /// DTO for creating a new role.
    /// </summary>
    public class RoleCreateDto
    {
        [Required(ErrorMessage = "Role Name is required.")]
        [StringLength(100, ErrorMessage = "Role Name cannot exceed 100 characters.")]
        public string RoleName { get; set; }
        public List<string> PermissionIds { get; set; } = new List<string>(); // List of Permission IDs to assign
    }

    /// <summary>
    /// DTO for updating an existing role.
    /// </summary>
    public class RoleUpdateDto
    {
        [Required(ErrorMessage = "Role Name is required.")]
        [StringLength(100, ErrorMessage = "Role Name cannot exceed 100 characters.")]
        public string RoleName { get; set; }
        public List<string> PermissionIds { get; set; } = new List<string>(); // List of Permission IDs to assign
    }

    /// <summary>
    /// DTO for updating a role's permission assignments.
    /// </summary>
    public class RolePermissionAssignmentDto
    {
        [Required(ErrorMessage = "Role ID is required.")]
        public int RoleId { get; set; }
        public List<string> PermissionIds { get; set; } = new List<string>(); // List of Permission IDs to assign
    }
}
