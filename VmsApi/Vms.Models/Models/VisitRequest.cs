using System;
using System.Collections.Generic;

namespace Vms.Models
{
    public class VisitRequest
    {
        public int RequestId { get; set; }
        public int RequestingEmployeeId { get; set; }
        public string RequestingEmployeeSnapshot { get; set; }
        public string PurposeOfVisit { get; set; }
        public DateTime DateOfVisit { get; set; }
        public DateTime? TimeOfVisitStart { get; set; }
        public DateTime? TimeOfVisitEnd { get; set; }
        public DateTime? ActualExitDate { get; set; }
        public DateTime? ActualExitTime { get; set; }
        public int FacilityId { get; set; }
        public string CurrentStatus { get; set; }
        public int? LastUpdatedBy { get; set; }
        public DateTime? LastUpdatedTimestamp { get; set; }
        public string EmergencyContactInfo { get; set; }
        public string Remarks { get; set; }
        public int DepartmentId { get; set; }
        public string PlaceOfVisit { get; set; }

        public DateTime ApplicationDate { get; set; }

        // Navigation properties to hold related data once it is fetched.
        // Dapper will not auto-populate these; we must do it with our query.
        public Employee RequestingEmployee { get; set; }
        public Employee LastUpdatedByEmployee { get; set; }
        public Facility TargetFacility { get; set; }
        public List<Visitor> Visitors { get; set; } = new List<Visitor>();
        public EscortAssignment EscortAssignment { get; set; }
        public VehicleDetails VehicleDetails { get; set; }
        public List<ApprovalHistory> ApprovalHistory { get; set; } = new List<ApprovalHistory>();

      


    }

}