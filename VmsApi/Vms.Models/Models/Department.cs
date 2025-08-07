using System;

namespace Vms.Models
{
    public class Department
    {
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }

        // Potentially HODEmployeeId if you want a direct link, but can be derived from Employee.IsHod
        public int? HodEmployeeId { get; set; }
        public Employee HodEmployee { get; set; } // Navigation property
    }
}