using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vms.Models.Filters;

namespace Vms.Models.DTO
{

    public class ApprovalActionDto
    {
        [Required]
        public int RequestId { get; set; }
        public string Comments { get; set; }

        // For Security Desk 1 photo capture
        public int? VisitorId { get; set; }

        [LocalPathWhitelist]
        public string? VisitorPhotoUrl { get; set; }
    }

    public class ApprovalHistoryDto
    {
        public int HistoryId { get; set; }
        public int VisitRequestId { get; set; }
        public EmployeeDetailsDto ApproverEmployee { get; set; }
        public string Action { get; set; }
        public string Comments { get; set; }
        public DateTime Timestamp { get; set; }
        public string PreviousStatus { get; set; }
        public string NewStatus { get; set; }
    }
}
