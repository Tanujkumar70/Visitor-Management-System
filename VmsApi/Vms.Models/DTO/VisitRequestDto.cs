using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vms.Helper;
using Vms.Models.Filters;
using VmsUi.Filters;

namespace Vms.Models.DTO
{
    public abstract class VisitRequestBasePropertiesDto
    {
        [Required(ErrorMessage = "Purpose of visit is required.")]        
        [MinLength(5, ErrorMessage = "Minimum 5 Characters required")]
        [WhitelistedInputAttribute]
        [RegularExpression(@"^[A-Za-z\s]+$", ErrorMessage = "Purpose of visit can contain only letters, or space.")]
        public string PurposeOfVisit { get; set; }
        public DateTime DateOfVisit { get; set; }
        public DateTime? TimeOfVisitStart { get; set; }
        public DateTime? TimeOfVisitEnd { get; set; }

        // [Required(ErrorMessage = " EmergencyContactInfo Number is required.")]
        [WhitelistedInputAttribute]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Invalid Emergency Contact Number.")]
        [Display(Name = "Mobile Number")]
        public string? EmergencyContactInfo { get; set; }

        [WhitelistedInputAttribute]
        public string? Remarks { get; set; }
        public int DepartmentId { get; set; }
        public int FacilityId { get; set; } // Moved here as it's common to both input and output
        
        [WhitelistedInputAttribute]
        public string PlaceOfVisit { get; set; }
        public DateTime ApplicationDate { get; set; }



    }

    // --- Input DTOs (for creating/updating data) ---




    /// <summary>
    /// DTO for creating a new visit request. Contains all necessary input fields.
    /// </summary>
    public class VisitRequestCreateDto : VisitRequestBasePropertiesDto
    {
        [Required]
        [MinLength(1, ErrorMessage = "At least one visitor is required.")]
        public List<VisitorInputDto?>Visitors { get; set; } = new List<VisitorInputDto>();

        // Escort assignment might be optional on creation, or mandatory based on business rules.
        // If optional, it can be null.
        public EscortAssignmentInputDto EscortAssignment { get; set; }


        // Vehicle details might be optional on creation.
        public VehicleDetailsDto? VehicleDetails { get; set; } // Reusable for input/output if structure is same
    }

    /// <summary>
    /// DTO for updating an existing visit request. Includes RequestId and potentially
    /// makes properties nullable if partial updates are allowed.
    /// </summary>
    public class VisitRequestUpdateDto : VisitRequestBasePropertiesDto
    {
        [Required]
        public int RequestId { get; set; } // Required for updates

        // For updates, you might allow partial updates, making properties nullable.
        // For simplicity, keeping them non-nullable here, assuming full update.
        // If partial updates are needed, change string to string?, int to int?, etc.

        public List<VisitorInputDto> Visitors { get; set; } = new List<VisitorInputDto>();
        public EscortAssignmentInputDto EscortAssignment { get; set; }
        public VehicleDetailsDto VehicleDetails { get; set; }
    }

    // --- Output DTOs (for retrieving and displaying data) ---

    /// <summary>
    /// DTO for comprehensive details of a single visit request.
    /// </summary>
    public class VisitRequestDetailsDto : VisitRequestBasePropertiesDto
    {
        public int RequestId { get; set; }
        public DateTime? ActualExitDate { get; set; }
        public DateTime? ActualExitTime { get; set; }
        public string CurrentStatus { get; set; }

        // Nested DTOs for related entities (output versions)
        public EmployeeDetailsDto RequestingEmployee { get; set; }
        public EmployeeDetailsDto LastUpdatedByEmployee { get; set; }
        public FacilityDetailsDto TargetFacility { get; set; }
        public List<VisitorDetailsDto> Visitors { get; set; } = new List<VisitorDetailsDto>();
        public EscortAssignmentDetailsDto EscortAssignment { get; set; }
        public VehicleDetailsDto VehicleDetails { get; set; } // Reusable for input/output
        public List<ApprovalHistoryDto> ApprovalHistory { get; set; } = new List<ApprovalHistoryDto>();

        public string EncRequestId
        {
            get
            {
                return EncryptionUtility.Encrypt(RequestId.ToString());
            }
        }

        //public string DecRequestId
        //{
        //    get
        //    {
        //        return EncryptionUtility.Decrypt(EncRequestId);
        //    }
        //}
    }

    /// <summary>
    /// DTO for summarized visit request information, suitable for dashboards or lists.
    /// </summary>
    public class VisitRequestSummaryDto : VisitRequestBasePropertiesDto
    {
        public int RequestId { get; set; }
        public string CurrentStatus { get; set; }

        // Only include essential details for summary views
        public EmployeeDetailsDto RequestingEmployee { get; set; }
        public FacilityDetailsDto TargetFacility { get; set; }
        // For summaries, you might want a simpler visitor list or just a count
        public List<VisitorDetailsDto> Visitors { get; set; } = new List<VisitorDetailsDto>();
        public VehicleDetailsDto VehicleDetails { get; set; }

        public string EncRequestId
        {
            get
            {
                return EncryptionUtility.Encrypt(RequestId.ToString());
            }
        }
    }
}