using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{
    public class EmployeeDetailsDto
    {
        public int SystemGeneratedEmployeeId { get; set; }
        public string EmployeeId { get; set; }
        public string Name { get; set; }
        public string Designation { get; set; }
        public string ContactInformation { get; set; }
        public string AlternateContactInformation { get; set; }
        public int FacilityId { get; set; }
        public bool IsActive { get; set; }
    }   
}
