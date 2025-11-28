using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Vms.Helper;
using Vms.Models;
using Vms.Models.DTO;
using VmsApi.Filters;
using VmsApi.Services;

namespace VmsApi.Controllers
{
    // The [ApiController] attribute is essential for modern web API features like
    // automatic model state validation and binding source inference.
    [ApiController]
    [Route("api/[controller]")]
    //[Authorize]
    public class VisitRequestsController : ControllerBase
    {
        private readonly VisitRequestService _visitRequestService;

        /// <summary>
        /// Constructor for dependency injection. The framework will automatically
        /// provide an instance of VisitRequestService at runtime.
        /// </summary>
        public VisitRequestsController(VisitRequestService visitRequestService)
        {
            _visitRequestService = visitRequestService;
        }

        private int GetCurrentEmployeeSystemGeneratedId()
        {
            // This assumes your authentication handler correctly sets the NameIdentifier claim
            var employeeIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(employeeIdClaim) || !int.TryParse(employeeIdClaim, out int employeeSystemGeneratedId))
            {
                throw new UnauthorizedAccessException("Employee ID claim not found or invalid.");
            }
            return employeeSystemGeneratedId;
        }

        /// <summary>
        /// Creates a new visit request along with its associated visitors and escort assignment.
        /// This is the primary API endpoint to call the service layer.
        /// </summary>
        /// <param name="visitRequestDto">The data transfer object containing all visit request details.</param>
        /// <returns>An IActionResult representing the result of the creation operation.</returns>
        [HttpPost]
        [Authorize(Policy = "CanCreateVisitRequest")]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(VisitRequestDetailsDto))] // Document the successful response type
        [ProducesResponseType(404)]
        [ProducesResponseType(500)]
        public async Task<IActionResult> CreateVisitRequest([FromBody] VisitRequestCreateDto visitRequestDto)
        {
            // You can add additional business logic or validation here before calling the service.
            // The [ApiController] attribute will automatically handle basic model validation
            // and return a 400 Bad Request if the DTO is invalid.
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            if (visitRequestDto==null || visitRequestDto.Visitors.Count==0 || visitRequestDto.EscortAssignment==null)
            {
                return BadRequest(ModelState);
            }
            try
            {
                var allowedMimeTypes = new[] { ".pdf", ".jpeg", ".jpg", ".png" };
                foreach (var visitor in visitRequestDto.Visitors)
                {
                    // Conditional Validation:
                    if (visitor.IsIDProofProvided && string.IsNullOrEmpty(visitor.IDPhotoPDF))
                    {
                        return BadRequest(new { message = $"ID proof is required for visitor '{visitor.Name}' but no file was provided." });
                    }
                         
                    if (visitor.IsIDProofProvided && (!string.IsNullOrEmpty(visitor.IDPhotoPDF)))
                    {                       
                        // IMPORTANT: Validate file type here
                        if (!allowedMimeTypes.Contains(Path.GetExtension(visitor.IDPhotoPDF)))
                        {
                            //var allowedExtensions = string.Join(", ", allowedMimeTypes.Select(m => m.Split('/').Last()));
                            return BadRequest(new { message = $"Invalid file type for visitor '{visitor.Name}'. Only PDF, JPG, JPEG, and PNG files are allowed." });
                        }                        
                    }
                }
                // Call the service method to create the complete visit request.
                var requestingEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                var newRequestId = await _visitRequestService.CreateVisitRequestAsync(visitRequestDto, requestingEmployeeId);
                var visitRequestDetailsDto = await _visitRequestService.GetVisitRequestDetailsAsync(newRequestId);

                return CreatedAtAction(nameof(GetVisitRequest), new { id = newRequestId }, visitRequestDetailsDto);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while creating the visit request.", details = ex.Message });
            }                     
        }

        // --- UPDATED GET ENDPOINT FOR RETRIEVAL ---
        /// <summary>
        /// Retrieves the complete details of a visit request by its ID,
        /// returning a DTO optimized for UI consumption.
        /// </summary>
        /// <param name="id">The ID of the visit request to retrieve.</param>
        /// <returns>A VisitRequestDetailsDto object with all populated related data.</returns>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(VisitRequestDetailsDto), 200)] // Document the successful response type
        [ProducesResponseType(404)] // Document not found response
        [ProducesResponseType(500)] // Document server error
        public async Task<IActionResult> GetVisitRequest(int id)
        {
            try
            {
                // The service now returns the DTO directly
                var visitRequestDto = await _visitRequestService.GetVisitRequestDetailsAsync(id);

                if (visitRequestDto == null)
                {
                    return NotFound($"Visit Request with ID {id} not found.");
                }

                return Ok(visitRequestDto);
            }
            catch (System.Exception ex)
            {
                // Log the exception details here
                return StatusCode(500, $"An error occurred while retrieving visit request {id}: {ex.Message}");
            }
        }

        /// <summary>
        /// HOD approves a visit request.
        /// </summary>
        /// <param name="actionDto">Action details including remarks.</param>
        /// <returns>Confirmation of approval.</returns>
        [HttpPut("approve/hod")]
        [Authorize(Policy = "CanApproveVisitRequest")] // Policy for approval
        [Authorize(Policy = "RequireHodRole")] // Ensure only HODs can call this
        [AuthorizeVisitRequestManagement("HODPolicy")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)] 
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))] 
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))] 
        [ProducesResponseType(500)]
        public async Task<IActionResult> ApproveVisitRequestByHod([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var hodEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.ApproveVisitRequestByHodAsync(actionDto, hodEmployeeId);
                if (success)
                {
                    return Ok(new { message = "Visit request approved by HOD and forwarded to Facility Admin." });
                }
                return BadRequest(new { message = "Failed to approve visit request." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while approving the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// HOD rejects a visit request.
        /// </summary>
        /// <param name="actionDto">Action details including remarks.</param>
        /// <returns>Confirmation of rejection.</returns>
        [HttpPut("reject/hod")]
        [Authorize(Policy = "CanRejectVisitRequest")] // Policy for rejection
        [Authorize(Policy = "RequireHodRole")]
        [AuthorizeVisitRequestManagement("HODPolicy")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> RejectVisitRequestByHod([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var hodEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.RejectVisitRequestByHodAsync(actionDto, hodEmployeeId);
                if (success)
                {
                    return Ok(new { message = "Visit request rejected by HOD." });
                }
                return BadRequest(new { message = "Failed to reject visit request." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while rejecting the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Facility Admin forwards a visit request to Security Desk 1.
        /// </summary>
        /// <param name="actionDto">Action details including remarks.</param>
        /// <returns>Confirmation of forwarding.</returns>
        [HttpPut("approve/facilityadmin")]
        [Authorize(Policy = "CanApproveVisitRequest")] // Or a more specific policy like CanForwardToSecurity
        [Authorize(Policy = "RequireFacilityAdminRole")]
        [AuthorizeVisitRequestManagement("FacilityAdminPolicy")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> ApproveVisitRequestByFacilityAdmin([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var facilityAdminId = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.ApproveVisitRequestByFacilityAdminAsync(actionDto, facilityAdminId);
                if (success)
                {
                    return Ok(new { message = "Visit request forwarded to Security Desk 1." });
                }
                return BadRequest(new { message = "Failed to forward visit request to Security Desk 1." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while forwarding the visit request.", details = ex.Message });
            }
        }

        [HttpPut("reject/facilityadmin")]
        [Authorize(Policy = "CanRejectVisitRequest")] // Policy for rejection
        [Authorize(Policy = "RequireFacilityAdminRole")]
        [AuthorizeVisitRequestManagement("FacilityAdminPolicy")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> RejectVisitRequestByFacilityAdmin([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var facilityAdminId = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.RejectVisitRequestByFacilityAdminAsync(actionDto, facilityAdminId);
                if (success)
                {
                    return Ok(new { message = "Visit request rejected by Facility Admin." });
                }
                return BadRequest(new { message = "Failed to reject visit request." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while rejecting the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Security Desk 1 captures visitor photo and forwards to Security Desk 2.
        /// </summary>
        /// <param name="actionDto">Action details including visitor ID and photo URL.</param>
        /// <returns>Confirmation of action.</returns>
        [HttpPut("approve/securitydesk1")]
        [Authorize(Policy = "CanPerformInitialSecurityCheck")] // Policy for Security Desk 1
        [Authorize(Policy = "RequireSecurityDesk1Role")]
        [AuthorizeVisitRequestManagement("SecurityDesk1Policy")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> CaptureVisitorPhotoAndForwardToSecurityDesk2([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var securityDesk1Id = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.CaptureVisitorPhotoAndForwardToSecurityDesk2Async(actionDto, securityDesk1Id);
                if (success)
                {
                    return Ok(new { message = "Visitor photo captured and request forwarded to Security Desk 2." });
                }
                return BadRequest(new { message = "Failed to capture visitor photo and forward." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while processing visitor photo and forwarding.", details = ex.Message });
            }
        }

        [HttpPut("reject/securitydesk1")]
        [Authorize(Policy = "CanPerformInitialSecurityCheck")] // Policy for rejection
        [Authorize(Policy = "RequireSecurityDesk1Role")]
        [AuthorizeVisitRequestManagement("SecurityDesk1Policy")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> RejectVisitRequestBySecurityDesk1([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var securityDesk1Id = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.RejectVisitRequestBySecurityDesk1Async(actionDto, securityDesk1Id);
                if (success)
                {
                    return Ok(new { message = "Visit request rejected by security Desk 1." });
                }
                return BadRequest(new { message = "Failed to reject visit request." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while rejecting the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Security Desk 2 approves a visit request.
        /// </summary>
        /// <param name="actionDto">Action details including remarks.</param>
        /// <returns>Confirmation of approval.</returns>
        [HttpPut("approve/securitydesk2")]
        [Authorize(Policy = "CanPerformFinalSecurityApproval")] // Policy for Security Desk 2
        [Authorize(Policy = "RequireSecurityDesk2Role")]
        [AuthorizeVisitRequestManagement("SecurityDesk2Policy")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> ApproveVisitRequestBySecurityDesk2([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var securityDesk2Id = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.ApproveVisitRequestBySecurityDesk2Async(actionDto, securityDesk2Id);
                if (success)
                {
                    return Ok(new { message = "Visit request approved by Security Desk 2." });
                }
                return BadRequest(new { message = "Failed to approve visit request." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while approving the visit request.", details = ex.Message });
            }
        }

        [HttpPut("reject/securitydesk2")]
        [Authorize(Policy = "CanPerformFinalSecurityApproval")] // Policy for Security Desk 2
        [Authorize(Policy = "RequireSecurityDesk2Role")]
        [AuthorizeVisitRequestManagement("SecurityDesk2Policy")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> RejectVisitRequestBySecurityDesk2([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var securityDesk2Id = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.RejectVisitRequestBySecurityDesk2Async(actionDto, securityDesk2Id);
                if (success)
                {
                    return Ok(new { message = "Visit request rejected by security Desk 2." });
                }
                return BadRequest(new { message = "Failed to reject visit request." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while rejecting the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Returns a visit request to the requesting employee for clarification.
        /// Can be initiated by HOD, Facility Admin, Security Desk 1 or 2.
        /// </summary>
        /// <param name="actionDto">Action details including remarks.</param>
        /// <returns>Confirmation of action.</returns>
        [HttpPut("returnforclarification")]
        [Authorize(Policy = "CanReturnVisitRequestForClarification")] // Generic policy for returning        
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> ReturnVisitRequestForClarification([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var approverEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.ReturnVisitRequestForClarificationAsync(actionDto, approverEmployeeId);
                if (success)
                {
                    return Ok(new { message = "Visit request returned for clarification." });
                }
                return BadRequest(new { message = "Failed to return visit request for clarification." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while returning the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Employee resubmits a visit request after clarification.
        /// </summary>
        /// <param name="id">The ID of the request to resubmit.</param>
        /// <param name="updatedRequestDto">The updated visit request details.</param>
        /// <returns>Confirmation of resubmission.</returns>
        [HttpPut("resubmit")]
        [Authorize(Policy = "CanResubmitVisitRequest")] // Policy for resubmission
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> ResubmitVisitRequest(int id, [FromBody] VisitRequestCreateDto updatedRequestDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var requestingEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                //var success = await _visitRequestService.ResubmitVisitRequestAsync(id, updatedRequestDto, requestingEmployeeId);
                //if (success)
                //{
                //    return Ok(new { message = "Visit request resubmitted successfully." });
                //}
                return BadRequest(new { message = "Failed to resubmit visit request." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while resubmitting the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Employee cancels their own visit request.
        /// </summary>
        /// <param name="actionDto">Action details including remarks.</param>
        /// <returns>Confirmation of cancellation.</returns>
        [HttpPut("cancel")]
        [Authorize(Policy = "CanCancelOwnVisitRequest")] // Policy for cancellation
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> CancelVisitRequest([FromBody] ApprovalActionDto actionDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }
                var requestingEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                var success = await _visitRequestService.CancelVisitRequestAsync(actionDto, requestingEmployeeId);
                if (success)
                {
                    return Ok(new { message = "Visit request cancelled successfully." });
                }
                return BadRequest(new { message = "Failed to cancel visit request." });
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while cancelling the visit request.", details = ex.Message });
            }            
        }

        // --- Dashboard Endpoints ---

        /// <summary>
        /// Gets pending visit requests for the HOD dashboard.
        /// </summary>
        /// <returns>List of pending visit requests.</returns>
        [HttpGet("dashboard/hod/pending")]
        [Authorize(Policy = "RequireHodRole")]
        [ProducesResponseType(typeof(IEnumerable<VisitRequestSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetPendingRequestsForHodDashboard()
        {
            try
            {
                var hodEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                var requests = await _visitRequestService.GetPendingRequestsForHodDashboardAsync(hodEmployeeId);
                return Ok(requests);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while cancelling the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets pending visit requests for the Facility Admin dashboard.
        /// </summary>
        /// <returns>List of pending visit requests.</returns>
        [HttpGet("dashboard/facilityadmin/pending")]
        [Authorize(Policy = "RequireFacilityAdminRole")]
        [ProducesResponseType(typeof(IEnumerable<VisitRequestSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetPendingRequestsForFacilityAdminDashboard()
        {
            try
            {
                var facilityAdminId = GetCurrentEmployeeSystemGeneratedId();
                var requests = await _visitRequestService.GetPendingRequestsForFacilityAdminDashboardAsync(facilityAdminId);
                return Ok(requests);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while cancelling the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets pending visit requests for the Security Desk 1 dashboard.
        /// </summary>
        /// <returns>List of pending visit requests.</returns>
        [HttpGet("dashboard/securitydesk1/pending")]
        [Authorize(Policy = "RequireSecurityDesk1Role")]
        [ProducesResponseType(typeof(IEnumerable<VisitRequestSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetPendingRequestsForSecurityDesk1Dashboard()
        {
            try
            {
                var securityDesk1Id = GetCurrentEmployeeSystemGeneratedId();
                var requests = await _visitRequestService.GetPendingRequestsForSecurityDesk1DashboardAsync(securityDesk1Id);
                return Ok(requests);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while cancelling the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets pending visit requests for the Security Desk 2 dashboard.
        /// </summary>
        /// <returns>List of pending visit requests.</returns>
        [HttpGet("dashboard/securitydesk2/pending")]
        [Authorize(Policy = "RequireSecurityDesk2Role")]
        [ProducesResponseType(typeof(IEnumerable<VisitRequestSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetPendingRequestsForSecurityDesk2Dashboard()
        {
            try
            {
                var securityDesk2Id = GetCurrentEmployeeSystemGeneratedId();
                var requests = await _visitRequestService.GetPendingRequestsForSecurityDesk2DashboardAsync(securityDesk2Id);
                return Ok(requests);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while cancelling the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets visit requests initiated by the current employee.
        /// </summary>
        /// <returns>List of own visit requests.</returns>
        [HttpGet("myrequests")]
        [Authorize(Policy = "CanViewOwnVisitRequests")]
        [ProducesResponseType(typeof(IEnumerable<VisitRequestSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetOwnVisitRequests()
        {
            try
            {
                var requestingEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                var requests = await _visitRequestService.GetOwnVisitRequestsAsync(requestingEmployeeId);
                return Ok(requests);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while cancelling the visit request.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets the approval history for a specific visit request.
        /// </summary>
        /// <param name="id">The ID of the visit request.</param>
        /// <returns>List of approval history entries.</returns>
        [HttpGet("{id}/history")]
        [Authorize(Policy = "CanViewApprovalHistory")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetApprovalHistoryForRequest(int id)
        {
            try
            {
                var history = await _visitRequestService.GetApprovalHistoryForRequestAsync(id);
                if (history == null || !history.Any())
                {
                    return NotFound($"Approval history for request ID {id} not found.");
                }
                return Ok(history);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while cancelling the visit request.", details = ex.Message });
            }
        }
        [HttpGet("Report")]
        [Authorize]
        [ProducesResponseType(typeof(IEnumerable<VisitRequestSummaryDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
        [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(ProblemDetails))]
        [ProducesResponseType(500)]
        public async Task<IActionResult> GetReportRequests(DateTime? fromDate, DateTime? toDate)
        {
            try
            {
                if (!fromDate.HasValue || !toDate.HasValue)
                    return BadRequest("Both fromDate and toDate are required.");

                var currentEmployeeId = GetCurrentEmployeeSystemGeneratedId();
                var requests = await _visitRequestService.GetReportRequestsAsync(currentEmployeeId, fromDate.Value, toDate.Value);

                return Ok(requests);
            }
            catch (ApplicationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Problem(detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message, details = ex.InnerException?.Message });
            }
        }





    }
}