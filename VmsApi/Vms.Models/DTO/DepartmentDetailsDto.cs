using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vms.Models.Filters;

namespace Vms.Models.DTO
{
    /// <summary>
    /// DTO for detailed department information.
    /// </summary>
    public class DepartmentDetailsDto
    {
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }
        public int? HodEmployeeId { get; set; } // System-generated ID of the HOD
        public string HodEmployeeName { get; set; } // Name of the HOD
    }

    /// <summary>
    /// DTO for creating a new department.
    /// </summary>
    public class DepartmentCreateDto
    {        
        [Required(ErrorMessage = "Department Name is required.")]
        [WhitelistedInput]
        [StringLength(100, ErrorMessage = "Department Name cannot exceed 100 characters.")]
        public string DepartmentName { get; set; }

        public int? HodEmployeeId { get; set; } // Optional: System-generated ID of the HOD
    }

    /// <summary>
    /// DTO for updating an existing department.
    /// </summary>
    public class DepartmentUpdateDto
    {
        [Required(ErrorMessage = "Department Name is required.")]
        [WhitelistedInput]
        [StringLength(100, ErrorMessage = "Department Name cannot exceed 100 characters.")]
        public string DepartmentName { get; set; }

        public int? HodEmployeeId { get; set; } // Optional: System-generated ID of the HOD
    }
}
