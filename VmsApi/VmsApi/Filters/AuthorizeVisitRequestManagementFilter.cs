using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Vms.Models.DTO;
using VmsApi.Repositories;

namespace VmsApi.Filters
{
    public class AuthorizeVisitRequestManagementFilter : IAsyncActionFilter
    {
        private readonly IAuthorizationService _authorizationService;
        private readonly IVisitRequestRepository _visitRequestRepository;
        private readonly string _policyName; // The policy name to apply for this filter instance

        // Constructor for DI. The policyName is passed via the TypeFilterAttribute.
        public AuthorizeVisitRequestManagementFilter(IAuthorizationService authorizationService,
                                        IVisitRequestRepository visitRequestRepository,
                                        string policyName)
        {
            _authorizationService = authorizationService;
            _visitRequestRepository = visitRequestRepository;
            _policyName = policyName;
        }
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Attempt to get the ApprovalActionDto from the action arguments.
            // This assumes the DTO is passed in the request body.
            if (!(context.ActionArguments.FirstOrDefault().Value is ApprovalActionDto actionDto))
            {
                context.Result = new BadRequestObjectResult(new { message = "Invalid request payload format or missing RequestId." });
                return;
            }

            // Fetch the VisitRequest resource based on its ID from the DTO
            var visitRequest = await _visitRequestRepository.GetVisitRequestByIdAsync(actionDto.RequestId);

            if (visitRequest == null)
            {
                // If the resource itself isn't found, return 404 Not Found
                context.Result = new NotFoundObjectResult(new { message = $"Visit request with ID {actionDto.RequestId} not found." });
                return;
            }

            // Perform resource-based authorization using the specified policy
            var authorizationResult = await _authorizationService.AuthorizeAsync(
                context.HttpContext.User, // The current authenticated user (ClaimsPrincipal)
                visitRequest,             // The resource being authorized against
                _policyName               // The name of the policy (e.g., "HODPolicy", "FacilityAdminPolicy")
            );

            if (!authorizationResult.Succeeded)
            {
                // Explicitly check if Failure is not null before accessing Reasons
                string forbiddenMessage = "Not authorized to perform this action.";
                if (authorizationResult.Failure != null)
                {
                    // Access the message from the first reason if available
                    forbiddenMessage = authorizationResult.Failure.FailureReasons.FirstOrDefault()?.Message ?? forbiddenMessage;
                }

                context.Result = new ObjectResult(
                    new ProblemDetails
                    {
                        Detail = forbiddenMessage,
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Authorization Required",
                        Type = "https://tools.ietf.org/html/rfc7231#section-6.5.3"
                    })
                { StatusCode = StatusCodes.Status403Forbidden };
                return;
            }

            // If authorization succeeds, continue to the action method execution
            await next();
        }
    }

    /// <summary>
    /// A custom attribute to apply the authorization filter with a specific policy name.
    /// </summary>
    public class AuthorizeVisitRequestManagementAttribute : TypeFilterAttribute
    {
        public AuthorizeVisitRequestManagementAttribute(string policyName) : base(typeof(AuthorizeVisitRequestManagementFilter))
        {
            // Pass the policy name to the filter's constructor via arguments
            Arguments = new object[] { policyName };
        }
    }
}
