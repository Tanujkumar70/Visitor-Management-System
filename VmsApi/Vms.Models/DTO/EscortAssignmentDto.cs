using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{   

    /// /// <summary>
    /// DTO for escort assignment data received as input.
    /// </summary>
    public class EscortAssignmentInputDto
    {
        public int EscortEmployeeID { get; set; }
        // Add any other input-specific properties for escort assignment
    }

    /// <summary>
    /// DTO for detailed escort assignment information sent as output.
    /// </summary>
    public class EscortAssignmentDetailsDto : EscortAssignmentInputDto
    {
        public int AssignmentID { get; set; }
        public EmployeeDetailsDto EscortEmployee { get; set; }
    }
}
