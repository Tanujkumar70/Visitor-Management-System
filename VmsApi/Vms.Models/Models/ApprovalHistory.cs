using System;

namespace Vms.Models
{
    public class ApprovalHistory
    {
        public int HistoryId { get; set; }
        public int VisitRequestId { get; set; }       
        public int ApproverEmployeeId { get; set; }
        public string ApproverSnapshot { get; set; }
        public string Action { get; set; }
        public string Comments { get; set; }
        public DateTime Timestamp { get; set; }
        public string AdditionalComments { get; set; }
        public string PreviousStatus { get; set; }
        public string NewStatus { get; set; }
        public Employee ApproverEmployee { get; set; } // Navigation property
    }
}