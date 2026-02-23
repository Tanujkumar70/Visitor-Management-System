using Enum;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NToastNotify;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Web;
using Vms.Enum;
using Vms.Helper;
using Vms.Models;
using Vms.Models.DTO;
using Vms.Models.DTO;
using VmsUi.Services;


namespace VmsUi.Controllers
{
    [Authorize]
    public class VisitRequestController : Controller
    {
        private readonly VisitRequestApiService _visitRequestApiService;
        private readonly IToastNotification _toastNotification;

        public VisitRequestController(VisitRequestApiService visitRequestApiService, IToastNotification toastNotification)
        {
            _visitRequestApiService = visitRequestApiService;
            _toastNotification = toastNotification;
        }

        public async Task<IActionResult> Create()
        {
            ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
            return View(new VisitRequestCreateDto());
        }

        [HttpGet]
        public async Task<IActionResult> SearchEmployees(string SearchTerm)
        {
            try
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
            catch (ApiException ex)
            {
                _toastNotification.AddErrorToastMessage("Failed to search employee. Please try again." + Environment.NewLine + ex.Message + Environment.NewLine + ex.ErrorContent.ToString());
                return Json(new List<object>()); ;
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VisitRequestCreateDto requestDto)
        {
            try
            {
                if (requestDto.Visitors.Count < 1)
                {
                    ModelState.AddModelError("VisitorRequired", "Atleast One Visitor required");
                }

                if (!requestDto.Visitors.Exists(x => x.IsIDProofProvided))
                {
                    ModelState.AddModelError("VisitorRequired", "Atleast one Visitor must provide id proof.");
                }

                if (!ModelState.IsValid)
                {
                    ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
                    return View(requestDto);
                }



                // ---------------- FILE UPLOAD HANDLING ----------------
                // ---- Root inside wwwroot ----
                string uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");


                // Get employee name from session
                string empsysgenid = "0";
                var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                if (!string.IsNullOrEmpty(userJson))
                {
                    var userObj = System.Text.Json.JsonSerializer.Deserialize<LoginResponse>(userJson);
                    empsysgenid = userObj.SystemGeneratedEmployeeId.ToString();
                    requestDto.DepartmentId = userObj.EmployeeDepartments.FirstOrDefault().DepartmentId;
                }
                // Sanitize employee name for folder path
                empsysgenid = string.Concat(empsysgenid.Split(Path.GetInvalidFileNameChars()));

                string folderName = $"{empsysgenid}_VisitRequest_{DateTime.Now:yyyyMMdd_HHmmss}";
                string employeeFolderPath = Path.Combine(uploadsRoot, folderName);

                if (!Directory.Exists(employeeFolderPath))
                    Directory.CreateDirectory(employeeFolderPath);

                // --- Visitor Files ---
                if (requestDto.Visitors != null)
                {
                    for (int i = 0; i < requestDto.Visitors.Count; i++)
                    {
                        var visitor = requestDto.Visitors[i];
                        var visitorFile = Request.Form.Files[$"Visitors[{i}].IDPhotoPDF"];
                        if (visitorFile != null && visitorFile.Length > 0)
                        {
                            try
                            {
                                string safeVisitorName = string.Concat(visitor.Name.Split(Path.GetInvalidFileNameChars()));
                                string filePath = Path.Combine(employeeFolderPath,
                                    $"Visitor_{safeVisitorName}_ID_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(visitorFile.FileName)}");

                                using (var stream = new FileStream(filePath, FileMode.Create))
                                {
                                    await visitorFile.CopyToAsync(stream);
                                }

                                visitor.IDPhotoPDF = $"/Uploads/{folderName}/{Path.GetFileName(filePath)}";
                                //visitor.IsIDProofProvided = true;
                            }
                            catch (Exception ex)
                            {
                                ModelState.AddModelError("", $"Failed to upload visitor ID for {visitor.Name}: {ex.Message}");
                                return View(requestDto);
                            }
                        }
                    }
                }

                // --- Vehicle Files ---
                var vehicle = requestDto.VehicleDetails;
                if (vehicle != null)
                {
                    var vehicleFiles = new Dictionary<string, string?>()
                {
                    { "VehicleDetails.DrivingLicense", null },
                    { "VehicleDetails.VehicleRC", null },
                    { "VehicleDetails.OtherDocs", null },
                    { "VehicleDetails.TaxiDriverIDProof", null }
                };

                    foreach (var key in vehicleFiles.Keys.ToList())
                    {
                        var file = Request.Form.Files[key];
                        if (file != null && file.Length > 0)
                        {
                            try
                            {
                                string filePath = Path.Combine(employeeFolderPath,
                                    $"{key.Replace("VehicleDetails.", "")}_{DateTime.Now:yyyyMMdd_HHmmss}{Path.GetExtension(file.FileName)}");

                                using (var stream = new FileStream(filePath, FileMode.Create))
                                {
                                    await file.CopyToAsync(stream);
                                }

                                vehicleFiles[key] = $"/Uploads/{folderName}/{Path.GetFileName(filePath)}";
                            }
                            catch (Exception ex)
                            {
                                ModelState.AddModelError("", $"Failed to upload {key}: {ex.Message}");
                                return View(requestDto);
                            }
                        }
                    }

                    vehicle.DrivingLicense = vehicleFiles["VehicleDetails.DrivingLicense"];
                    vehicle.VehicleRC = vehicleFiles["VehicleDetails.VehicleRC"];
                    vehicle.OtherDocs = vehicleFiles["VehicleDetails.OtherDocs"];
                    vehicle.TaxiDriverIDProof = vehicleFiles["VehicleDetails.TaxiDriverIDProof"];
                }
                // ---------------- END FILE UPLOAD HANDLING ----------------

                // ---------------- END FILE UPLOAD HANDLING ----------------

                // Call API to save the visit request
              


                var request = await _visitRequestApiService.CreateVisitRequestAsync(requestDto);

                if (request != null && request.RequestId > 0)
                {
                    _toastNotification.AddSuccessToastMessage($"Visit request created successfully with ID: {request.RequestId}");
                    //TempData["SuccessMessage"] = $"Visit request created successfully with ID: {request.RequestId}";
                    //return RedirectToAction("Details", new { id = request.RequestId.ToString() });
                    return RedirectToAction("Index", "Dashboard");
                }
                else
                {
                    _toastNotification.AddErrorToastMessage("Failed to create visit request. Please try again.");
                    //ModelState.AddModelError(string.Empty, "Failed to create visit request. Please try again.");
                    ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
                    return View(requestDto);
                }
            }
            catch (ApiException ex)
            {
                _toastNotification.AddErrorToastMessage("Failed to create visit request. Please try again." + Environment.NewLine + ex.Message+ Environment.NewLine + ex.ErrorContent.ToString());
                ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();
                return View(requestDto);
            }
        }
        [HttpGet]
        public async Task<IActionResult> ViewRequestDetails(string id, string source)
        {
            try
            {

                var res = EncryptionUtility.Decrypt(id);


                // Call the API service to get visit request details "/Uploads/1_VisitRequest_20250820_145529/Visitor_mayank_ID_20250820_145529.pdf"
                var requestDetails = await _visitRequestApiService.GetVisitRequestDetailsAsync(int.Parse(res));

                if (requestDetails == null)
                {
                    _toastNotification.AddErrorToastMessage($"Visit Request with ID {id} not found.");
                    return RedirectToAction("Index", "Dashboard");
                }

                // pass source information to view
                ViewBag.Source = source;

                return View(requestDetails); // Will use ViewRequestDetails.cshtml
            }
            catch (ApiException)
            {
                _toastNotification.AddErrorToastMessage("Failed to load visit request details. Please try again.");
                return RedirectToAction("Index", "Dashboard");
            }
        }
        [HttpPost]
        [Authorize] // make sure only logged-in users can hit this
        public async Task<IActionResult> ProcessRequest(string id, int visitorId, string actionType, string comments)
        {
            try
            {

                var re = EncryptionUtility.Decrypt(id);
                var dto = new ApprovalActionDto
                {
                    RequestId =int.Parse(re),
                    Comments = comments,
                };
               
                // get user role
                var role = User.FindFirstValue(ClaimTypes.Role);
                var userRoles = User.FindAll(ClaimTypes.Role).Select(r => r.Value).ToList();
                var requestDetails = await _visitRequestApiService.GetVisitRequestDetailsAsync(dto.RequestId);

                if (requestDetails == null)
                {
                    _toastNotification.AddErrorToastMessage($"Visit Request with ID {id} not found.");
                    return RedirectToAction("Index", "Dashboard");
                }
                //int userDepartmentId=0;
                var userDepartmentId = new List<int>();
                var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                if (!string.IsNullOrEmpty(userJson))
                {
                    var userObj = System.Text.Json.JsonSerializer.Deserialize<LoginResponse>(userJson);
                    //userDepartmentId = userObj.EmployeeDepartments.FirstOrDefault().DepartmentId;
                    userDepartmentId = userObj.EmployeeDepartments?
                .Where(x => x.IsHod == true)
                .Select(x => x.DepartmentId)
                .ToList();
                }

                if (userDepartmentId != null && userDepartmentId.Contains(requestDetails.DepartmentId))
                {
                    if (userRoles.Contains(EnumRole.HOD.GetDescription()) && userRoles.Contains(EnumRole.Facility_Admin.GetDescription()))
                    {
                        switch (actionType.ToLower())
                        {
                            case "approve":
                                {
                                    var res = await _visitRequestApiService.RequestApproveHod(dto);
                                    _toastNotification.AddSuccessToastMessage(res.Message);

                                    res = await _visitRequestApiService.RequestApproveFacilityAdmin(dto);
                                    _toastNotification.AddSuccessToastMessage(res.Message);
                                    break;
                                }
                            case "reject":
                                {
                                    var res = await _visitRequestApiService.RequestRejectHod(dto);
                                    _toastNotification.AddSuccessToastMessage(res.Message);
                                    break;
                                }
                            case "clarify":
                                string clarificationMessage = await _visitRequestApiService.RequestClarify(dto);
                                _toastNotification.AddInfoToastMessage(clarificationMessage);
                                break;

                            default:
                                _toastNotification.AddErrorToastMessage("Invalid action.");
                                return RedirectToAction("Inbox");
                        }
                    }
                    else
                    {
                        switch (actionType.ToLower())
                        {
                            case "approve":
                                if (userRoles.Contains(EnumRole.Facility_Admin.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestApproveFacilityAdmin(dto);                                
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else if (userRoles.Contains(EnumRole.HOD.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestApproveHod(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else if (userRoles.Contains(EnumRole.Security_Desk1.GetDescription()))
                            {
                                var photoPath = HttpContext.Session.GetString($"VisitorPhotoPath_{visitorId}");
                                if (!string.IsNullOrEmpty(photoPath))
                                {
                                    dto.VisitorPhotoUrl = photoPath;
                                    dto.VisitorId = visitorId;
                                }
                                var res = await _visitRequestApiService.RequestApproveSecurityDesk1(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);

                            }
                            else if (userRoles.Contains(EnumRole.Security_Desk2.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestApproveSecurityDesk2(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else
                            {
                                _toastNotification.AddErrorToastMessage("Role not authorized to approve.");
                            }
                            break;

                            case "reject":
                                if (userRoles.Contains(EnumRole.Facility_Admin.GetDescription()))
                                {
                                    var res = await _visitRequestApiService.RequestRejectFacilityAdmin(dto);
                                    _toastNotification.AddSuccessToastMessage(res.Message);
                                }
                                else if (userRoles.Contains(EnumRole.HOD.GetDescription()))
                                {
                                    var res = await _visitRequestApiService.RequestRejectHod(dto);
                                    _toastNotification.AddSuccessToastMessage(res.Message);
                                }
                                else if (userRoles.Contains(EnumRole.Security_Desk1.GetDescription()))
                                {
                                    var res = await _visitRequestApiService.RequestRejectSecurityDesk1(dto);
                                    _toastNotification.AddSuccessToastMessage(res.Message);
                                }
                                else if (userRoles.Contains(EnumRole.Security_Desk2.GetDescription()))
                                {
                                    var res = await _visitRequestApiService.RequestRejectSecurityDesk2(dto);
                                    _toastNotification.AddSuccessToastMessage(res.Message);
                                }
                                else
                                {
                                    _toastNotification.AddErrorToastMessage("Role not authorized to reject.");
                                }
                                break;

                            case "clarify":
                                string clarificationMessage = await _visitRequestApiService.RequestClarify(dto);
                                _toastNotification.AddInfoToastMessage(clarificationMessage);
                                break;

                            default:
                                _toastNotification.AddErrorToastMessage("Invalid action.");
                                return RedirectToAction("Inbox");
                        }

                    }
                }               
                else
                {
                    switch (actionType.ToLower())
                    {
                        case "approve":
                            if (userRoles.Contains(EnumRole.Facility_Admin.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestApproveFacilityAdmin(dto);                                
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else if (userRoles.Contains(EnumRole.HOD.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestApproveHod(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else if (userRoles.Contains(EnumRole.Security_Desk1.GetDescription()))
                            {
                                var photoPath = HttpContext.Session.GetString($"VisitorPhotoPath_{visitorId}");
                                if (!string.IsNullOrEmpty(photoPath))
                                {
                                    dto.VisitorPhotoUrl = photoPath;
                                    dto.VisitorId = visitorId;
                                }
                                var res = await _visitRequestApiService.RequestApproveSecurityDesk1(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);

                            }
                            else if (userRoles.Contains(EnumRole.Security_Desk2.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestApproveSecurityDesk2(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else
                            {
                                _toastNotification.AddErrorToastMessage("Role not authorized to approve.");
                            }
                            break;

                        case "reject":
                            if (userRoles.Contains(EnumRole.Facility_Admin.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestRejectFacilityAdmin(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);                                
                            }
                            else if (userRoles.Contains(EnumRole.HOD.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestRejectHod(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else if (userRoles.Contains(EnumRole.Security_Desk1.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestRejectSecurityDesk1(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else if (userRoles.Contains(EnumRole.Security_Desk2.GetDescription()))
                            {
                                var res = await _visitRequestApiService.RequestRejectSecurityDesk2(dto);
                                _toastNotification.AddSuccessToastMessage(res.Message);
                            }
                            else
                            {
                                _toastNotification.AddErrorToastMessage("Role not authorized to reject.");
                            }
                            break;

                        case "clarify":
                            string clarificationMessage = await _visitRequestApiService.RequestClarify(dto);
                            _toastNotification.AddInfoToastMessage(clarificationMessage);
                            break;

                        default:
                            _toastNotification.AddErrorToastMessage("Invalid action.");
                            return RedirectToAction("Inbox");
                    }
                }

                if (actionType.ToLower() != "clarify")
                    _toastNotification.AddSuccessToastMessage($"Request {actionType}d successfully.");
            }
            catch (Exception ex)
            {
                _toastNotification.AddErrorToastMessage($"Failed to {actionType} request: {ex.Message}");
            }

            return RedirectToAction("Inbox", "Dashboard");
        }

        [HttpPost]
        [Authorize(Roles = "Security Desk 1")]
        public async Task<IActionResult> UploadVisitorPhoto([FromBody] UploadPhotoDto dto)
        {
            try
            {
                var base64Data = dto.PhotoBase64.Split(',')[1];
                var bytes = Convert.FromBase64String(base64Data);

             
                // ---- Root inside wwwroot ----
                string uploadsRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "VisitorPhoto");


                //Get logged-in employee from session
                string empsysgenid = "0";
                var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                if (!string.IsNullOrEmpty(userJson))
                {
                    var userObj = System.Text.Json.JsonSerializer.Deserialize<LoginResponse>(userJson);
                    empsysgenid = userObj.SystemGeneratedEmployeeId.ToString();
                }

                //Sanitize employee id
                empsysgenid = string.Concat(empsysgenid.Split(Path.GetInvalidFileNameChars()));

                //Create a unique folder for this visit request
                string folderName = $"{empsysgenid}_VisitRequest_{DateTime.Now:yyyyMMdd_HHmmss}";
                string employeeFolderPath = Path.Combine(uploadsRoot, folderName);

                if (!Directory.Exists(employeeFolderPath))
                    Directory.CreateDirectory(employeeFolderPath);

                //File name for this visitor
                string fileName = $"Visitor_{dto.VisitorId}_Photo_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";
                string filePath = Path.Combine(employeeFolderPath, fileName);

                //Save file physically
                await System.IO.File.WriteAllBytesAsync(filePath, bytes);

                string relativePath = Path.Combine("/uploads/VisitorPhoto", folderName, fileName).Replace("\\", "/");

                //Store relative path in session (per visitor)
                HttpContext.Session.SetString($"VisitorPhotoPath_{dto.VisitorId}", relativePath);

                //Return relativePath instead of full system path
                return Ok(new { success = true, message = "Photo uploaded successfully.", photoPath = relativePath });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = $"Failed to upload photo: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> PrintRequestDetails(string id)
        {
            try
            {
                var decryptedId = EncryptionUtility.Decrypt(id);

                var requestDetails = await _visitRequestApiService.GetVisitRequestDetailsAsync(int.Parse(decryptedId));

                if (requestDetails == null)
                {
                    _toastNotification.AddErrorToastMessage("Request not found.");
                    return RedirectToAction("Index", "Dashboard");
                }

                // This will render Views/VisitRequest/PrintRequestDetails.cshtml
                return View("PrintRequestDetails", requestDetails);
            }
            catch (Exception ex)
            {
                _toastNotification.AddErrorToastMessage("Failed to load printable request details: " + ex.Message);
                return RedirectToAction("Index", "Dashboard");
            }
        }


        



    }
}
