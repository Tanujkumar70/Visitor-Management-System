using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{
    /// <summary>
    /// DTO for basic permission details, used within RoleDetailsDto.
    /// </summary>
    public class PermissionDetailsDto
    {
        public string PermissionId { get; set; } // E.g., "ViewFacilities", "ManageEmployees"
        public string PermissionName { get; set; }
    }

    /// <summary>
    /// DTO for creating a new permission.
    /// </summary>
    public class PermissionCreateDto
    {
        [Required(ErrorMessage = "Permission ID is required.")]
        [StringLength(50, ErrorMessage = "Permission ID cannot exceed 50 characters.")]
        public string PermissionId { get; set; } // e.g., "ViewFacilities", "ManageEmployees"

        [Required(ErrorMessage = "Permission Name is required.")]
        [StringLength(100, ErrorMessage = "Permission Name cannot exceed 100 characters.")]
        public string PermissionName { get; set; }
    }

    /// <summary>
    /// DTO for updating an existing permission.
    /// </summary>
    public class PermissionUpdateDto
    {
        [Required(ErrorMessage = "Permission Name is required.")]
        [StringLength(100, ErrorMessage = "Permission Name cannot exceed 100 characters.")]
        public string PermissionName { get; set; }
    }
}
