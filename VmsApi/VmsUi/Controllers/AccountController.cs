
using AspNetCoreGeneratedDocument;
using Microsoft.AspNetCore.Mvc;
using Vms.Models.DTO;
using VmsUi.Services; // This 'using' statement is still correct

namespace VmsUi.Controllers
{
    public class AccountController : Controller
    {
      
        private readonly VisitRequestApiService _visitRequestApiService;

        public AccountController(VisitRequestApiService visitRequestApiService)
        {
            _visitRequestApiService = visitRequestApiService;
        }
        // This method shows the login page when the app starts.
        // It corresponds to the route: /Auth/Index
        [HttpGet]
        public IActionResult Index()
        {
            // This finds and returns /Views/Auth/index.cshtml
            return View();
        }

        // This method handles the form submission when the user clicks "Login".
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginRequestDto loginRequest)
        {
            // THIS IS THE CHANGED LOGIC
            // It now succeeds if the user provides any non-empty username and password.


            if (!string.IsNullOrEmpty(loginRequest.EmployeeId) && !string.IsNullOrEmpty(loginRequest.Password))
            {

                var request = await _visitRequestApiService.CheckLoginCredential(loginRequest);

                if (request!=null)
                {
                    return RedirectToAction("Index", "Dashboard");
                    //TempData["SuccessMessage"] = $"Visit request created successfully with ID: {requestId.Value}";
                    //return RedirectToAction("Details", new { id = requestId.Value });
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Failed to create visit request. Please try again.");
                    ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
                    return View(loginRequest);
                }
                // On successful login, redirect to the Dashboard page.
            }

            // If login fails (e.g., fields are empty), show an error.
            ViewData["ErrorMessage"] = "Please enter both a username and a password.";
            return View();
        }
    }
}