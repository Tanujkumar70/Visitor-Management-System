using Enum;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Vms.Enum;
using Vms.Models;
using VmsApi.Repositories;

namespace VmsApi.Authorization
{
    public class CanManageVisitRequestRequirement : IAuthorizationRequirement
    {
        // No properties or methods are typically needed here unless
        // you want to pass specific configuration to the handler.
        // Property to store the role name passed to the requirement
        public string RequiredRole { get; }

        /// <summary>
        /// Constructor for CanManageVisitRequestRequirement.
        /// </summary>
        /// <param name="requiredRole">The role name that this requirement will check for.</param>
        public CanManageVisitRequestRequirement(string requiredRole)
        {
            RequiredRole = requiredRole;
        }
    }
    public class CanManageVisitRequestHandler : AuthorizationHandler<CanManageVisitRequestRequirement, VisitRequest>
    {
        private readonly IEmployeeRepository _employeeRepository;

        public CanManageVisitRequestHandler(IEmployeeRepository employeeRepository)
        {
            _employeeRepository = employeeRepository;
        }

        /// <summary>
        /// Handles the authorization requirement for a VisitRequest resource.
        /// This method contains the core logic to determine if the user is authorized.
        /// </summary>
        /// <param name="context">The authorization context containing the user, resource, and requirement.</param>
        /// <param name="requirement">The specific requirement (CanManageVisitRequestRequirement).</param>
        /// <param name="resource">The VisitRequest object being authorized.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        //protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, CanManageVisitRequestRequirement requirement, VisitRequest resource)
        //{
        //    // The context.User is the ClaimsPrincipal of the current authenticated user.
        //    var user = context.User;

        //    // --- Authorization Logic Examples ---

        //    // Example 1: Allow if the user has a specific role (e.g., "FacilityAdmin")
        //    if (user.IsInRole("FacilityAdmin"))
        //    {
        //        context.Succeed(requirement);
        //        return Task.CompletedTask;
        //    }

        //    // Example 2: Allow if the user is a Department Head AND the visit request is for their department.
        //    // This assumes you have a "DepartmentId" claim and the VisitRequest has a "DepartmentId" property.
        //    var userDepartmentIdClaim = user.FindFirst("DepartmentId");
        //    if (user.IsInRole("DepartmentHead") && userDepartmentIdClaim != null && int.TryParse(userDepartmentIdClaim.Value, out int userDeptId))
        //    {
        //        if (resource.DepartmentId == userDeptId)
        //        {
        //            context.Succeed(requirement);
        //            return Task.CompletedTask;
        //        }
        //    }

        //    // Example 3: Allow if the user is the creator of the visit request.
        //    // This assumes you store the creator's user ID (e.g., GUID) in the claims and in the VisitRequest.
        //    //var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier); // Often used for user ID
        //    //if (userIdClaim != null && resource.RequestId == userIdClaim.Value)
        //    //{
        //    //    context.Succeed(requirement);
        //    //    return Task.CompletedTask;
        //    //}

        //    // If none of the above conditions are met, the requirement is not met.
        //    // Do NOT call context.Fail() unless you want to explicitly log a failure reason.
        //    // If you don't call Succeed(), it implicitly fails if no other handler succeeds.
        //    // If you want to provide a specific reason for debugging/logging, you can:
        //    // context.Fail(new AuthorizationFailureReason(this, "User does not have sufficient permissions or roles to manage this visit request."));

        //    return Task.CompletedTask;
        //}


        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            CanManageVisitRequestRequirement requirement,
            VisitRequest visitRequestResource) // The 'resource' being passed to the authorization service
        {
            // 1. Get the authenticated employee's SystemGeneratedEmployeeId from claims
            var actingEmployeeSystemGeneratedIdClaim = context.User.FindFirst("SystemGeneratedEmployeeId")?.Value;
            if (string.IsNullOrEmpty(actingEmployeeSystemGeneratedIdClaim) || !int.TryParse(actingEmployeeSystemGeneratedIdClaim, out var actingEmployeeId))
            {
                context.Fail(new AuthorizationFailureReason(this, "Employee not found or invalid in claims."));
                return;
            }

            // 2. Fetch the acting employee's full details
            var actingEmployee = await _employeeRepository.GetEmployeeByIdAsync(actingEmployeeId);
            if (actingEmployee == null)
            {
                context.Fail(new AuthorizationFailureReason(this, "Acting employee record not found."));
                return;
            }

            // 3. Ensure the visitRequestResource is provided
            if (visitRequestResource == null)
            {
                context.Fail(new AuthorizationFailureReason(this, "Visit request resource not provided for authorization check."));
                return;
            }

            // 4. Common Validation: Check if the acting employee's facility matches the requesting employee's facility
            // This covers HOD, Facility Admin, Security Desk roles
            //if (visitRequestResource.RequestingEmployee == null || actingEmployee.FacilityId != visitRequestResource.RequestingEmployee.FacilityId)
            //{
            //    context.Fail(new AuthorizationFailureReason(this, $"Employee is not authorized to approve/reject requests for this facility."));
            //    return;
            //}

            // 5. Role-specific validation
            switch (requirement.RequiredRole)
            {
                case "HOD":
                    // Check if the employee is an HOD for the specific department of the visit request                  

                    if (actingEmployee != null && actingEmployee.EmployeeDepartments != null)
                    {
                        if (actingEmployee.FacilityId != visitRequestResource.RequestingEmployee.FacilityId)
                        {
                            context.Fail(new AuthorizationFailureReason(this, "Employee is not authorized to approve/reject requests for this facility."));
                            return;
                        }

                        if (!actingEmployee.EmployeeDepartments.Exists(x => x.DepartmentId == visitRequestResource.DepartmentId && x.IsHod == true))
                        {
                            context.Fail(new AuthorizationFailureReason(this, "Employee is not authorized to approve/reject requests for this department."));
                            return;
                        }
                    }
                    else
                    {
                        context.Fail(new AuthorizationFailureReason(this, "Acting employee department not found."));
                        return;
                    }
                    break;

                case "Facility Admin":                   
                    if (actingEmployee.FacilityId != visitRequestResource.FacilityId)
                    {
                        context.Fail(new AuthorizationFailureReason(this, "Employee is not authorized to approve/reject requests for this facility."));
                        return;
                    }                  
                    break;

                case "Security Desk 1":
                case "Security Desk 2":
                    if (actingEmployee.FacilityId != visitRequestResource.FacilityId)
                    {
                        context.Fail(new AuthorizationFailureReason(this, "Employee is not authorized to approve/reject requests for this facility."));
                        return;
                    }
                    break;

                default:
                    // Unknown or unsupported role
                    context.Fail(new AuthorizationFailureReason(this, $"Unsupported authorization role: {requirement.RequiredRole}."));
                    return;
            }

            // If all checks pass for the specific role, succeed the requirement
            context.Succeed(requirement);
        }
    }
}
