using System;

namespace Vms.Models
{
    public class UserRole
    {
        public int EmployeeId { get; set; }
        public int RoleId { get; set; }
        public Role Role { get; set; }  

    }
}