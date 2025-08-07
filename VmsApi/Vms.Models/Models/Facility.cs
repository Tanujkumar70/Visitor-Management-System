using System;

namespace Vms.Models
{
    public class Facility
    {
        public int FacilityId { get; set; }
        public string FacilityName { get; set; }
        public string FacilityAddress { get; set; }

        // Navigation property for the one-to-many relationship with Employee.
        // This collection allows loading all employees belonging to a facility.
        public List<Employee> Employees { get; set; } = new List<Employee>();

    }

   
}
