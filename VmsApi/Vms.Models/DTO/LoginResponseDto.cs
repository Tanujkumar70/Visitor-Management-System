using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{
    public class LoginResponse
    {
        public Token Token { get; set; } // Now returning the Token object directly
        public int SystemGeneratedEmployeeId { get; set; }
        public string EmployeeId { get; set; } // The human-readable ID
        public string Name { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
        public List<string> Permissions { get; set; } = new List<string>();
        public List<EmployeeDepartment> EmployeeDepartments { get; set; } = new List<EmployeeDepartment>();

        public Facility EmployeeFacility { get; set; }
    }
}
