using System;

namespace Vms.Models
{
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; }

        public List<Permission> Permissions { get; set; } = new List<Permission>();
    }
}