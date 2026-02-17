using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Vms.Helper;
using Vms.Models.DTO;
using VmsUi.Services;
using VmsUi.Filters;
using Enum;
using Vms.Enum;

namespace VmsUi.Controllers
{
    
    [Authorize] // ensures only logged-in users can access
    [NoCache]
    public class DashboardController : Controller
    {
        private readonly VisitRequestApiService _visitRequestApiService;

        public DashboardController(VisitRequestApiService visitRequestApiService)
        {
            _visitRequestApiService = visitRequestApiService;
        }

        public IActionResult Index()
        {
            return View();
        }

        // New action to display current employee's submitted visit requests
        public async Task<IActionResult> MyRequests()
        {
            // Get logged-in employee info from session
            var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
            if (string.IsNullOrEmpty(userJson))
            {
                return RedirectToAction("Login", "Account"); // redirect to login if not found
            }

            // no need to pass employeeSystemId, API uses JWT to identify the user
            var requests = await _visitRequestApiService.GetMyRequestsAsync();

            // Pass the list of requests to the view
            return View(requests);
        }

        // Inbox page - restricted to certain roles
        [Authorize(Roles = "HOD,Facility Admin,Security Desk 1,Security Desk 2")]
        public async Task<IActionResult> Inbox()
        {
            // 1. Get all roles the user possesses
            var userRoles = User.FindAll(ClaimTypes.Role).Select(r => r.Value).ToList();
            var inboxRequests = new List<VisitRequestSummaryDto>();

            // 2. Handle Multi-Role Roles (HOD & Facility Admin)
            // We check these independently so if a user has both, both data sets are added.            
            if (userRoles.Contains(EnumRole.HOD.GetDescription()))
            {
                var hodRequests = await _visitRequestApiService.GetHodInboxRequestsAsync();
                inboxRequests.AddRange(hodRequests);
            }

            if (userRoles.Contains(EnumRole.Facility_Admin.GetDescription()))
            {
                var adminRequests = await _visitRequestApiService.GetFacilityAdminInboxRequestsAsync();
                inboxRequests.AddRange(adminRequests);
            }

            // 3. Handle Single-Role Roles (Security Desks)
            // We only check these if the list is still empty, or as exclusive conditions 
            // if your business logic dictates that Security Desks are strictly separate.
            if (!userRoles.Contains(EnumRole.HOD.GetDescription()) && !userRoles.Contains(EnumRole.Facility_Admin.GetDescription()))
            {
                if (userRoles.Contains(EnumRole.Security_Desk1.GetDescription()))
                {
                    inboxRequests = await _visitRequestApiService.GetSecurityDesk1InboxRequestsAsync();
                }
                else if (userRoles.Contains(EnumRole.Security_Desk2.GetDescription()))
                {
                    inboxRequests = await _visitRequestApiService.GetSecurityDesk2InboxRequestsAsync();
                }
            }

            // 4. Remove duplicates
            // If a user is both HOD and Facility Admin, a request might be returned by both APIs.
            // This ensures the UI only shows the unique Request IDs.
            var distinctInbox = inboxRequests
                .GroupBy(r => r.RequestId)
                .Select(g => g.First())
                .ToList();

            //var role = User.FindFirstValue(ClaimTypes.Role);
            //List<VisitRequestSummaryDto> inboxRequests = new();
            
            //switch (role)
            //{
            //    case "HOD":
            //        inboxRequests = await _visitRequestApiService.GetHodInboxRequestsAsync();
            //        break;

            //    case "Facility Admin":
            //        inboxRequests = await _visitRequestApiService.GetFacilityAdminInboxRequestsAsync();
            //        break;

            //    case "Security Desk 1":
            //        inboxRequests = await _visitRequestApiService.GetSecurityDesk1InboxRequestsAsync();
            //        break;

            //    case "Security Desk 2":
            //        inboxRequests = await _visitRequestApiService.GetSecurityDesk2InboxRequestsAsync();
            //        break;

            //    default:
            //        // Optional: return empty list or 403
            //        inboxRequests = new List<VisitRequestSummaryDto>();
            //        break;
            //}

            return View(distinctInbox);
        }

        [Authorize(Roles = "HOD,Facility Admin,Security Desk 1,Security Desk 2,Super Administrator,Facility-based Application Administrator")]
        public async Task<IActionResult> Report(DateTime? startDate, DateTime? endDate)
        {
            if (!startDate.HasValue || !endDate.HasValue)
            {
                ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
                ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
                return View(Enumerable.Empty<VisitRequestDetailsDto>());
            }

            var requests = await _visitRequestApiService.GetReportRequestsAsync(startDate, endDate);

            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");

            return View(requests);
        }       

    }
}
