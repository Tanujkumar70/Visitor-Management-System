using System;
using Vms.Models.DTO;

namespace Vms.Models
{
    public class EscortAssignment
    {
        public int AssignmentId { get; set; }
        public int VisitRequestId { get; set; }
        public int EscortEmployeeId { get; set; }

        // Navigation property for the Employee assigned as the escort.
        public Employee EscortEmployee { get; set; }

        // Navigation property back to the VisitRequest this assignment belongs to.
        public VisitRequest VisitRequest { get; set; }
    }
}