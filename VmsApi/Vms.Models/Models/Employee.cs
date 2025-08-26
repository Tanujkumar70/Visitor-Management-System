using System.Collections.Generic;

namespace Vms.Models
{
    public class Employee
    {
        public int SystemGeneratedEmployeeId { get; set; }
        public string EmployeeId { get; set; }
        public string Name { get; set; }
        public string Designation { get; set; }
        public string ContactInformation { get; set; }
        public string AlternateContactInformation { get; set; }
        public int FacilityId { get; set; }
        public string PasswordHash { get; set; }
        public bool IsActive { get; set; }

        // Navigation property to the Facility where the employee works.
        public Facility Facility { get; set; }

        // Navigation property for the one-to-many relationship with EmployeeDepartment.
        // This collection will be populated with all departments an employee is assigned to.
        public List<EmployeeDepartment> EmployeeDepartments { get; set; } = new List<EmployeeDepartment>();
        public List<string> Roles { get; set; } = new List<string>();
        public List<string> Permissions { get; set; } = new List<string>();
        public List<UserRole> UserRoles { get; set; } = new List<UserRole>();  
    }
}