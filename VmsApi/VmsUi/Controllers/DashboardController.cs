using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Threading.Tasks;
using Vms.Helper;
using Vms.Models.DTO;
using VmsUi.Services;

namespace VmsUi.Controllers
{
    [Authorize] // ensures only logged-in users can access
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
    }
}
