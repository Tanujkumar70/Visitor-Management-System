using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NToastNotify;
using System;
using System.Security.Claims;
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
        [Authorize(Roles = "Super Administrator, Facility-based Application Administrator")]
        public async Task<IActionResult> CreateEmployee()
        {
            try
            {
                var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                if (!string.IsNullOrEmpty(userJson))
                {
                    var userObj = System.Text.Json.JsonSerializer.Deserialize<LoginResponse>(userJson);
                    await PopulateFacilitiesAndDepartmentsAsync(userObj.EmployeeFacility.FacilityId);
                    return View(new EmployeeCreateDto());
                }
                return RedirectToAction("Index", "Account");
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

        // 1. GET: Display the Edit Page
        [HttpGet]
        [Authorize(Roles = "Super Administrator, Facility-based Application Administrator")]
        public async Task<IActionResult> Edit(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id)) return NotFound();

                // Decrypt the ID from the URL 
                var systemGeneratedId = EncryptionUtility.Decrypt(id);

                // Fetch employee from API (Ensure this method exists in your Service)  
                var employee = await _visitRequestApiService.GetEmployeeByIdAsync(systemGeneratedId);
                
                if (employee == null) return NotFound();

                // Map data to our DTO
                var updateDto = new EmployeeUpdateDto
                {
                    SystemGeneratedEmployeeId = employee.SystemGeneratedEmployeeId,
                    EmployeeId = employee.EmployeeId,
                    Name = employee.Name,
                    Designation = employee.Designation,
                    ContactInformation = employee.ContactInformation,
                    AlternateContactInformation = employee.AlternateContactInformation,
                    FacilityId = employee.FacilityId,
                    IsActive = employee.IsActive,
                    SelectedDepartmentIds = employee.EmployeeDepartments
                                        .Select(d => d.DepartmentId)
                                        .ToList(),
                    IsHod = employee.EmployeeDepartments != null && employee.EmployeeDepartments.Any(ed => ed.IsHod),
                    EncSystemGeneratedEmployeeId = EncryptionUtility.Encrypt(employee.SystemGeneratedEmployeeId.ToString())

                };

                // Load dropdowns for Facility/Departments
                var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                if (!string.IsNullOrEmpty(userJson))
                {
                    var userObj = System.Text.Json.JsonSerializer.Deserialize<LoginResponse>(userJson);
                    await PopulateFacilitiesAndDepartmentsAsync(userObj.EmployeeFacility.FacilityId);
                }

                return View(updateDto);
            }
            catch (Exception ex)
            {
                _toastNotification.AddErrorToastMessage("Error loading employee: " + ex.Message);
                return RedirectToAction("CreatedEmployees");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Administrator, Facility-based Application Administrator")]
        public async Task<IActionResult> Edit(EmployeeUpdateDto dto)
        {
            try
            {
                // 1. Decrypt values first
                if (!string.IsNullOrEmpty(dto.EncSystemGeneratedEmployeeId))
                {
                    var res = EncryptionUtility.Decrypt(dto.EncSystemGeneratedEmployeeId);

                    dto.SystemGeneratedEmployeeId = int.Parse(EncryptionUtility.Decrypt(dto.EncSystemGeneratedEmployeeId));
                }

                /* REQUIREMENT LOGIC: 
                   If the 'IsHod' checkbox is checked in the UI, we must ensure every 
                   department in the SelectedDepartmentIds list is marked as IsHod = true.
                */
                if (dto.SelectedDepartmentIds != null && dto.SelectedDepartmentIds.Any())
                {
                    dto.DepartmentAssignments = dto.SelectedDepartmentIds.Select(deptId => new EmployeeDepartmentAssignmentItemDto
                    {
                        DepartmentId = deptId,
                        IsHod = dto.IsHod // Apply the top-level UI flag to all selected departments
                    }).ToList();
                }
                var tempIds = dto.SelectedDepartmentIds;
                ModelState.Clear();
                // Re-apply the specific error if it existed
                if (tempIds == null || !tempIds.Any())
                {
                    ModelState.AddModelError("SelectedDepartmentIds", "At least one department assignment is required.");
                }

                if (!TryValidateModel(dto) || !ModelState.IsValid)
                {
                    _toastNotification.AddWarningToastMessage("Required fields are missing or invalid.");
                    // Re-populate dropdowns if validation fails
                    var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                    if (!string.IsNullOrEmpty(userJson))
                    {
                        var userObj = System.Text.Json.JsonSerializer.Deserialize<LoginResponse>(userJson);
                        await PopulateFacilitiesAndDepartmentsAsync(userObj.EmployeeFacility.FacilityId);
                    }
                    return View(dto);
                }



                // Call API to update
                var response = await _visitRequestApiService.UpdateEmployeeAsync(dto);

                if (response != null)
                {
                    _toastNotification.AddSuccessToastMessage("Employee updated successfully!");
                    return RedirectToAction("CreatedEmployees");
                }

                _toastNotification.AddErrorToastMessage("Failed to update employee.");
                return View(dto);
            }
            catch (ApiException ex)
            {               
                _toastNotification.AddErrorToastMessage("Update failed. Please try again." + ex.Message);
                return RedirectToAction("Index", "Dashboard");
            }           
        }        

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Administrator, Facility-based Application Administrator")]
        public async Task<IActionResult> CreateEmployee(EmployeeCreateDto dto)
        {
            LoginResponse userObj = null;
            try
            {
                var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                if (!string.IsNullOrEmpty(userJson))
                {
                    userObj = System.Text.Json.JsonSerializer.Deserialize<LoginResponse>(userJson);
                }

                if (!ModelState.IsValid)
                {
                    await PopulateFacilitiesAndDepartmentsAsync(userObj.EmployeeFacility.FacilityId);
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
                await PopulateFacilitiesAndDepartmentsAsync(userObj.EmployeeFacility.FacilityId);
                return View(dto);
            }
            catch (ApiException ex)
            {
                _toastNotification.AddErrorToastMessage(
                    $"API Error while creating employee: {ex.Message}\n{ex.ErrorContent?.ToString()}"
                );
                await PopulateFacilitiesAndDepartmentsAsync(userObj.EmployeeFacility.FacilityId);
                return View(dto);
            }
            catch (Exception ex)
            {
                _toastNotification.AddErrorToastMessage("Unexpected error while creating employee: " + ex.Message);
                await PopulateFacilitiesAndDepartmentsAsync(userObj.EmployeeFacility.FacilityId);
                return View(dto);
            }
        }

        /// <summary>
        /// Populates ViewBag with facilities and departments for dropdowns.
        /// </summary>
        private async Task PopulateFacilitiesAndDepartmentsAsync(int facilityId)
        {
            var facilities = await _visitRequestApiService.GetFacilitiesAsync();
            var departments = await _visitRequestApiService.GetDepartmentsAsync();

            // Map to DTOs if needed
            ViewBag.Facilities = facilities.Where(x => x.FacilityId == facilityId)?.Select(f => new FacilityDetailsDto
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
        [Authorize(Roles = "Super Administrator, Facility-based Application Administrator")]
        public async Task<IActionResult> CreatedEmployees()
        {
            try
            {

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

        [HttpGet]
        [Authorize(Roles = "Super Administrator, Facility-based Application Administrator")]
        public IActionResult ResetPassword(string id)
        {
            try
            {
                EmployeeResetPasswordDto employeeResetPasswordDto = new EmployeeResetPasswordDto();
                employeeResetPasswordDto.encSystemGeneratedEmployeeId = id;
                return View(employeeResetPasswordDto);
            }
            catch (ApiException ex)
            {
                _toastNotification.AddErrorToastMessage("Failed to load employee detail: " + ex.Message);
                return View(new EmployeeResetPasswordDto());
            }
            catch (Exception ex)
            {
                _toastNotification.AddErrorToastMessage("Unexpected error while loading employee detail: " + ex.Message);
                return View(new EmployeeResetPasswordDto());
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Super Administrator, Facility-based Application Administrator")]
        public async Task<IActionResult> RstPassword(EmployeeResetPasswordDto employeeResetPasswordDto)
        {
            try
            {
                if (string.IsNullOrEmpty(employeeResetPasswordDto.encSystemGeneratedEmployeeId))
                {
                    ModelState.AddModelError("Employee ID", "Employee is required.");
                }
                //if (!ModelState.IsValid)
                //    return View("ResetPassword",employeeResetPasswordDto);


                employeeResetPasswordDto.SystemGeneratedEmployeeId = EncryptionUtility.Decrypt(employeeResetPasswordDto.encSystemGeneratedEmployeeId);

                ModelState.Clear();
                TryValidateModel(employeeResetPasswordDto);

                if (!ModelState.IsValid)
                    return View(employeeResetPasswordDto);

                // TODO: validate old password from DB, then update with new password
                var res = await _visitRequestApiService.ResetPasswordAsync(employeeResetPasswordDto);
                _toastNotification.AddSuccessToastMessage(res.Message);
              
                return RedirectToAction("Index", "Dashboard");
            }
            catch (ApiException)
            {
                _toastNotification.AddErrorToastMessage("Failed. Please try again.");
                return RedirectToAction("Index", "Dashboard");
            }
        }

    }
}

