// VmsUi/Controllers/HomeController.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Vms.Models;
using Vms.Models;
using Vms.Models.DTO;
using VmsUi.Services; // Using the UI-specific service

namespace VmsUi.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly VisitRequestApiService _visitRequestApiService;

        public HomeController(VisitRequestApiService visitRequestApiService)
        {
            _visitRequestApiService = visitRequestApiService;
        }

        // Action to display the form
        public async Task<IActionResult> Index()
        {
            // Fetch initial data for dropdowns
            ViewBag.Employees = await _visitRequestApiService.GetEmployeesAsync();
            ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
            return View(new VisitRequestCreateDto()); // Pass an empty DTO to the view
        }

        // Action to handle form submission
        [HttpPost]
        public async Task<IActionResult> CreateVisitRequest(VisitRequestCreateDto model)
        {
            // Re-fetch dropdown data in case of validation errors
            ViewBag.Employees = await _visitRequestApiService.GetEmployeesAsync();
            ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();

            if (ModelState.IsValid)
            {
                var newRequestId = await _visitRequestApiService.CreateVisitRequestAsync(model);

                //if (newRequestId.HasValue)
                //{
                //    ViewBag.Message = $"Visit request created successfully! ID: {newRequestId.Value}";
                //    ModelState.Clear(); // Clear form data after successful submission
                //    return View("Index", new VisitRequestCreateDto()); // Return to a fresh form
                //}
                //else
                //{
                //    ViewBag.Message = "Failed to create visit request. Please check API logs.";
                //}
            }
            else
            {
                ViewBag.Message = "Please correct the form errors.";
            }

            return View("Index", model); // Return to the same view with messages and existing data
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]       
        public IActionResult Error()
        {
            // Retrieve the exception details (optional, but good for logging)
            var exceptionDetails = HttpContext.Features.Get<IExceptionHandlerPathFeature>();

            //_logger.LogError(exceptionDetails?.Error, "An unhandled exception occurred.");

            // Return the shared error view
            return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

    // Define ErrorViewModel if it's not in Vms.SharedModels
    public class ErrorViewModel
    {
        public string RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    }
}
