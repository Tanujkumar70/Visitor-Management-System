using Enum;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vms.Enum;
using Vms.Helper;
using Vms.Models.Filters;

namespace Vms.Models.DTO
{
    public class EmployeeDetailsDto
    {
        public int SystemGeneratedEmployeeId { get; set; }

        [WhitelistedInput]
        public string EmployeeId { get; set; }

        [WhitelistedInput]
        public string Name { get; set; }

        [WhitelistedInput]
        public string Designation { get; set; }

        [WhitelistedInput]
        public string ContactInformation { get; set; }

        [WhitelistedInput]
        public string AlternateContactInformation { get; set; }
        public int FacilityId { get; set; }
        public bool IsActive { get; set; }
        public string EncSystemGeneratedEmployeeId
        {
            get
            {
                return EncryptionUtility.Encrypt(SystemGeneratedEmployeeId.ToString());
            }
        }
    }
    /// <summary>
    /// DTO for creating a new employee.
    /// </summary>
    public class EmployeeCreateDto
    {
        [WhitelistedInput]
        [Required(ErrorMessage = "Employee ID is required.")]
        [StringLength(10, ErrorMessage = "Employee ID cannot exceed 10 characters.")]
        public string EmployeeId { get; set; } // User-defined employee ID (e.g., HR-assigned)

        [WhitelistedInput]
        [Required(ErrorMessage = "Employee Name is required.")]
        [StringLength(100, ErrorMessage = "Employee Name cannot exceed 100 characters.")]
        public string Name { get; set; }

        [WhitelistedInput]
        [Required(ErrorMessage = "Designation is required.")]
        [StringLength(100, ErrorMessage = "Designation cannot exceed 100 characters.")]
        public string Designation { get; set; }

        [WhitelistedInput]
        [Required(ErrorMessage = "Contact Information is required.")]
        [StringLength(100, ErrorMessage = "Contact Information cannot exceed 100 characters.")]
        public string ContactInformation { get; set; }

        [WhitelistedInput]
        [StringLength(100, ErrorMessage = "Alternate Contact Information cannot exceed 100 characters.")]
        public string AlternateContactInformation { get; set; }

        [Required(ErrorMessage = "Facility ID is required.")]
        public int FacilityId { get; set; }

        public bool IsHodForAllDepartments { get; set; } = false;


        //[Required(ErrorMessage = "Password is required.")]
        //[StringLength(50, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 50 characters.")]
        public string Password { get { return "hash_" + Name; } }  // Will be hashed in service

        public bool IsActive { get { return true; } }

        // Nested DTOs for initial assignments
        public List<EmployeeDepartmentAssignmentItemDto> DepartmentAssignments { get; set; }
        public List<int> RoleIds { get { return new List<int> { 1 }; } } // default employee role
    }

    /// <summary>
    /// DTO for updating an existing employee.
    /// </summary>
    public class EmployeeUpdateDto
    {
        public int SystemGeneratedEmployeeId { get; set; }
        public string? EncSystemGeneratedEmployeeId { get; set; }

        [Required(ErrorMessage = "Employee ID is required.")]
        [WhitelistedInput]        
        [StringLength(10, ErrorMessage = "Employee ID cannot exceed 10 characters.")]
        public string EmployeeId { get; set; }

        [Required(ErrorMessage = "Employee Name is required.")]
        [WhitelistedInput]       
        [StringLength(100, ErrorMessage = "Employee Name cannot exceed 100 characters.")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Designation is required.")]
        [WhitelistedInput]       
        [StringLength(100, ErrorMessage = "Designation cannot exceed 100 characters.")]
        public string Designation { get; set; }

        [Required(ErrorMessage = "Contact Information is required.")]
        [WhitelistedInput]
        [StringLength(100, ErrorMessage = "Contact Information cannot exceed 100 characters.")]
        public string ContactInformation { get; set; }

        [WhitelistedInput]
        [StringLength(100, ErrorMessage = "Alternate Contact Information cannot exceed 100 characters.")]
        public string? AlternateContactInformation { get; set; }

        [Required(ErrorMessage = "Facility ID is required.")]
        public int FacilityId { get; set; }

        [StringLength(50, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 50 characters.")]
        public string? Password { get; set; } // Optional for update, only hash if provided

        public bool IsActive { get; set; }

        // Nested DTOs for updating assignments (will overwrite existing ones)
        public List<EmployeeDepartmentAssignmentItemDto> DepartmentAssignments { get; set; }
        public List<int>? RoleIds { get; set; } // List of Role IDs to assign

        // Helper property for UI Binding
        [Required(ErrorMessage = "Please select at least one department.")]
        public List<int> SelectedDepartmentIds { get; set; } = new List<int>();

        public bool IsHod { get; set; }
    }
    public class EmployeeUpdatePasswordDto
    {
        [Required(ErrorMessage = "Employee ID is required.")]
        [WhitelistedInput]
        [StringLength(10, ErrorMessage = "Employee ID cannot exceed 10 characters.")]
        public string? EmployeeId { get; set; }

        [StringLength(50, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 50 characters.")]
        public string ExistingPassword { get; set; } // Optional for update, only hash if provided

        [StringLength(50, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 50 characters.")]
        public string NewPassword { get; set; } // Optional for update, only hash if provided

        [StringLength(50, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 50 characters.")]
        public string ConfirmPassword { get; set; }
    }

    public class EmployeeResetPasswordDto
    {       
        public string encSystemGeneratedEmployeeId { get; set; }

        [Required(ErrorMessage = "Employee ID is required.")]
        [StringLength(10, ErrorMessage = "Employee ID cannot exceed 10 characters.")]
        public string SystemGeneratedEmployeeId { get; set; }

        [StringLength(50, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 50 characters.")]
        public string NewPassword { get; set; } // Optional for update, only hash if provided
    }

    /// <summary>
    /// DTO for assigning an employee to a department.
    /// </summary>
    public class EmployeeDepartmentAssignmentItemDto
    {
        [Required(ErrorMessage = "Department ID is required.")]
        public int DepartmentId { get; set; }
        public bool IsHod { get; set; } = false; // Is this employee HOD for this department?
    }

    /// <summary>
    /// DTO for updating an employee's department assignments.
    /// </summary>
    public class EmployeeDepartmentAssignmentDto
    {
        [Required(ErrorMessage = "Employee ID is required.")]
        public int EmployeeId { get; set; } // System generated Employee ID
        public List<EmployeeDepartmentAssignmentItemDto> DepartmentAssignments { get; set; } = new List<EmployeeDepartmentAssignmentItemDto>();
    }

    /// <summary>
    /// DTO for updating an employee's role assignments.
    /// </summary>
    public class UserRoleAssignmentDto
    {
        [Required(ErrorMessage = "Employee ID is required.")]
        public int EmployeeId { get; set; } // System generated Employee ID
        public List<int> RoleIds { get; set; } = new List<int>(); // List of Role IDs to assign
    }
}
