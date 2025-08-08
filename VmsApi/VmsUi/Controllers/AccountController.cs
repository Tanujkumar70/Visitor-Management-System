
using Microsoft.AspNetCore.Mvc;
using Vms.Models.DTO; // This 'using' statement is still correct

namespace VmsUi.Controllers
{
    public class AccountController : Controller
    {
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
        public IActionResult Index(LoginRequestDto loginRequest)
        {
            // THIS IS THE CHANGED LOGIC
            // It now succeeds if the user provides any non-empty username and password.
            if (!string.IsNullOrEmpty(loginRequest.EmployeeId) && !string.IsNullOrEmpty(loginRequest.Password))
            {
                // On successful login, redirect to the Dashboard page.
                return RedirectToAction("Index", "Dashboard");
            }

            // If login fails (e.g., fields are empty), show an error.
            ViewData["ErrorMessage"] = "Please enter both a username and a password.";
            return View();
        }
    }
}