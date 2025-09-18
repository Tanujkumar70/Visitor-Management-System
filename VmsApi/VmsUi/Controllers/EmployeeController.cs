using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NToastNotify;
using System;
using System.Threading.Tasks;
using Vms.Helper;
using Vms.Models.DTO;
using VmsUi.Services;

namespace VmsUi.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private readonly VisitRequestApiService _visitRequestApiService;
        private readonly IToastNotification _toastNotification;

        public EmployeeController(VisitRequestApiService visitRequestApiService, IToastNotification toastNotification)
        {
            _visitRequestApiService = visitRequestApiService;
            _toastNotification = toastNotification;
        }

        [HttpGet]
        public async Task<IActionResult> CreateEmployee()
        {
            try
            {
                await PopulateFacilitiesAndDepartmentsAsync();
                return View(new EmployeeCreateDto());
            }
            catch (ApiException ex)
            {
                _toastNotification.AddErrorToastMessage("Failed to load form data: " + ex.Message);
                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception ex)
            {
                _toastNotification.AddErrorToastMessage("Unexpected error while loading form: " + ex.Message);
                return RedirectToAction("Index", "Dashboard");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEmployee(EmployeeCreateDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    await PopulateFacilitiesAndDepartmentsAsync();
                    return View(dto);
                }

                if (dto.IsHodForAllDepartments && dto.DepartmentAssignments != null)
                {
                    foreach (var dept in dto.DepartmentAssignments)
                    {
                        dept.IsHod = true;
                    }
                }
                // Call API to create employee
                var response = await _visitRequestApiService.CreateEmployeeAsync(dto);

                if (response != null && !string.IsNullOrEmpty(response.EmployeeId))
                {
                    _toastNotification.AddSuccessToastMessage($"Employee {response.Name} created successfully!");
                    return RedirectToAction("Index", "Dashboard");
                }

                _toastNotification.AddErrorToastMessage("Failed to create employee. Please try again.");
                await PopulateFacilitiesAndDepartmentsAsync();
                return View(dto);
            }
            catch (ApiException ex)
            {
                _toastNotification.AddErrorToastMessage(
                    $"API Error while creating employee: {ex.Message}\n{ex.ErrorContent?.ToString()}"
                );
                await PopulateFacilitiesAndDepartmentsAsync();
                return View(dto);
            }
            catch (Exception ex)
            {
                _toastNotification.AddErrorToastMessage("Unexpected error while creating employee: " + ex.Message);
                await PopulateFacilitiesAndDepartmentsAsync();
                return View(dto);
            }
        }

        /// <summary>
        /// Populates ViewBag with facilities and departments for dropdowns.
        /// </summary>
        private async Task PopulateFacilitiesAndDepartmentsAsync()
        {
            var facilities = await _visitRequestApiService.GetFacilitiesAsync();
            var departments = await _visitRequestApiService.GetDepartmentsAsync();

            // Map to DTOs if needed
            ViewBag.Facilities = facilities?.Select(f => new FacilityDetailsDto
            {
                FacilityId = f.FacilityId,
                FacilityName = f.FacilityName,
                FacilityAddress = f.FacilityAddress
            }).ToList() ?? new List<FacilityDetailsDto>();

            ViewBag.Departments = departments?.Select(d => new DepartmentDetailsDto
            {
                DepartmentId = d.DepartmentId,
                DepartmentName = d.DepartmentName,
                HodEmployeeId = d.HodEmployeeId,
                HodEmployeeName = d.HodEmployeeName
            }).ToList() ?? new List<DepartmentDetailsDto>();
        }

        [HttpGet]
        public async Task<IActionResult> CreatedEmployees()
        {
            try
            {
                // ✅ Call API service to get employees created by logged-in user
                var employees = await _visitRequestApiService.GetCreatedEmployeesAsync();

                return View(employees); // Will bind to CreatedEmployees.cshtml
            }
            catch (ApiException ex)
            {
                _toastNotification.AddErrorToastMessage("Failed to load created employees: " + ex.Message);
                return View(new List<EmployeeDetailsDto>());
            }
            catch (Exception ex)
            {
                _toastNotification.AddErrorToastMessage("Unexpected error while loading employees: " + ex.Message);
                return View(new List<EmployeeDetailsDto>());
            }
        }




    }
}

