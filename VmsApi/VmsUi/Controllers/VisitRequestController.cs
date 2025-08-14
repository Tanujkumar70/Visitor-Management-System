using Microsoft.AspNetCore.Mvc;
using Vms.Models.DTO;
using VmsUi.Services;

namespace VmsUi.Controllers
{
    public class VisitRequestController : Controller
    {
        private readonly VisitRequestApiService _visitRequestApiService;

        public VisitRequestController(VisitRequestApiService visitRequestApiService)
        {
            _visitRequestApiService = visitRequestApiService;
        }
        public async Task<IActionResult> Create()
        {
            ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
            return View(new VisitRequestCreateDto());
        }
        [HttpGet]
        public async Task<IActionResult> SearchEmployees(string SearchTerm)
        {
            if (string.IsNullOrWhiteSpace(SearchTerm))
                return Json(new List<object>());

            var employees = await _visitRequestApiService.SearchEmployeesAsync(SearchTerm);

            var result = employees.Select(emp => new
            {
                label = emp.Name,
                value = emp.Name,
                employeeId = emp.EmployeeId,
                systemId = emp.SystemGeneratedEmployeeId
            });

            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VisitRequestCreateDto requestDto)
        {
            if (!ModelState.IsValid)
            {
                // Reload facilities so dropdown still works if there's a validation error
                ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
                return View(requestDto);
            }

            var requestId = await _visitRequestApiService.CreateVisitRequestAsync(requestDto);

            if (requestId.HasValue)
            {
                TempData["SuccessMessage"] = $"Visit request created successfully with ID: {requestId.Value}";
                return RedirectToAction("Details", new { id = requestId.Value });
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Failed to create visit request. Please try again.");
                ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
                return View(requestDto);
            }
        }








    }
}
