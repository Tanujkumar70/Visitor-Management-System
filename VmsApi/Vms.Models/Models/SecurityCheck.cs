using System;

namespace Vms.Models
{
    public class SecurityCheck
    {
        public int CheckId { get; set; }
        public int VisitRequestId { get; set; }
        public int SecurityPersonnelId { get; set; }
        public string CheckType { get; set; }
        public bool? VerifiedIdProof { get; set; }
        public string CapturedPhoto { get; set; }
        public string Status { get; set; }
        public string Comments { get; set; }
        public DateTime? Timestamp { get; set; }
    }
}
