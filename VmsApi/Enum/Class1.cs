using System.ComponentModel;

namespace Enum
{
    public class Class1
    {

    }

    public enum EnumVisitRequestStatus
    {
        [Description("Draft")]
        Draft,

        [Description("Pending HOD Approval")]
        Pending_HOD_Approval,

        [Description("Pending Facility Admin Approval")]
        Pending_Facility_Admin_Approval,

        [Description("Rejected by HOD")]
        Rejected_by_HOD,

        [Description("Rejected by Facility Admin")]
        Rejected_by_Facility_Admin,

        [Description("Rejected by Security Desk 1")]
        Rejected_by_SecurityDesk1,

        [Description("Pending Security Desk 1 Approval")]
        Pending_SecurityDesk1_Approval,

        [Description("Pending Security Desk 2 Approval")]
        Pending_SecurityDesk2_Approval,

        [Description("Rejected by Security Desk 2")]
        Rejected_by_SecurityDesk2,

        [Description("Returned for Clarification")]
        Returned_for_Clarification,

        [Description("Approved")]
        Approved,

        [Description("Cancelled")]
        Cancelled
    }
    public enum EnumVisitRequestAction
    {
        [Description("Submitted")]
        Submitted,

        [Description("Approved by HOD")]
        Approved_by_HOD,

        [Description("Rejected by HOD")]
        Rejected_by_HOD,

        [Description("Rejected by Facility Admin")]
        Rejected_by_Facility_Admin,

        [Description("Rejected by Security Desk 1")]
        Rejected_by_SecurityDesk1,

        [Description("Rejected by Security Desk 2")]
        Rejected_by_SecurityDesk2,

        [Description("Forwarded to Security Desk 1")]
        Forwarded_to_SecurityDesk1,

        [Description("Forwarded to Security Desk 2")]
        Forwarded_to_SecurityDesk2,

        [Description("Approved by Security Desk 2")]
        Approved_by_SecurityDesk2,

        [Description("Returned for Clarification")]
        Returned_for_Clarification,

        [Description("Resubmitted")]
        Resubmitted,

        [Description("Cancelled")]
        Cancelled
    }


    public enum EnumRole
    {
        [Description("Employee")]
        Employee,
        [Description("HOD")]
        HOD,
        [Description("Employee")]
        Resubmitted,
        [Description("Facility Admin")]
        Facility_Admin,
        [Description("Security Desk 1")]
        Security_Desk1,
        [Description("Security Desk 2")]
        Security_Desk2,
        [Description("Super Administrator")]
        Super_Administrator,
        [Description("Facility-based Application Administrator")]
        Facility_based_Application_Administrator
    }
}
