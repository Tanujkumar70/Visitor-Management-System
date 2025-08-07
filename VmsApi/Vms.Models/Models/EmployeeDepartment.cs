using System;

namespace Vms.Models
{
    public class EmployeeDepartment
    {
        public int EmployeeId { get; set; }
        public int DepartmentId { get; set; }
        public bool IsHod { get; set; }

        // This property links back to the parent Employee, although it's not strictly
        // necessary for Dapper's multi-mapping, it helps with object-oriented design.
        public List<Employee> Employees { get; set; }
    }
}