using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.OpenApi.Models;
using Vms.Models;
using VmsApi.Middleware;
using VmsApi.Repositories;
using VmsApi.Services;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using VmsApi.Authorization;
using Enum;
using Vms.Enum;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/request-log-.txt", rollingInterval: RollingInterval.Day));

var connectionString = builder.Configuration.GetConnectionString("OracleConnection");

// Register the repositories and services.
// AddSingleton is used here for simplicity, ensuring a single instance is shared throughout the application's lifetime.
// For each repository, we bind the interface to its concrete class.
builder.Services.AddScoped<IVisitRequestRepository, VisitRequestRepository>(
    provider => new VisitRequestRepository(connectionString));

builder.Services.AddScoped<IVisitorRepository, VisitorRepository>(
    provider => new VisitorRepository(connectionString));

builder.Services.AddScoped<IEscortAssignmentRepository, EscortAssignmentRepository>(
    provider => new EscortAssignmentRepository(connectionString));

builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>(
    provider => new EmployeeRepository(connectionString));

builder.Services.AddScoped<IFacilityRepository, FacilityRepository>(
    provider => new FacilityRepository(connectionString));

builder.Services.AddScoped<IVehicleDetailsRepository, VehicleDetailsRepository>(
    provider => new VehicleDetailsRepository(connectionString));

builder.Services.AddScoped<IApprovalHistoryRepository, ApprovalHistoryRepository>(
    provider => new ApprovalHistoryRepository(connectionString));

//builder.Services.AddScoped<IFacilityRepository, FacilityRepository>(prov=> new FacilityRepository(connectionString));
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>(prov => new DepartmentRepository(connectionString));
builder.Services.AddScoped<IRoleRepository, RoleRepository>(prov => new RoleRepository(connectionString));
builder.Services.AddScoped<IPermissionRepository, PermissionRepository>(prov => new PermissionRepository(connectionString));

//services.AddTransient<IFacilityService, FacilityService>();
//services.AddTransient<IDepartmentService, DepartmentService>();
//services.AddTransient<IEmployeeManagementService, EmployeeManagementService>();
//services.AddTransient<IRoleService, RoleService>();
//services.AddTransient<IPermissionService, PermissionService>();

builder.Services.AddScoped<IFacilityService, FacilityService>(
    prov => new FacilityService(connectionString, prov.GetRequiredService<IFacilityRepository>()));

builder.Services.AddScoped<IDepartmentService, DepartmentService>(
    prov => new DepartmentService(connectionString, prov.GetRequiredService<IDepartmentRepository>(), 
    prov.GetRequiredService<IEmployeeRepository>()));

builder.Services.AddScoped<IRoleService, RoleService>(
    prov => new RoleService(connectionString, prov.GetRequiredService<IRoleRepository>(),
    prov.GetRequiredService<IPermissionRepository>()));

builder.Services.AddScoped<IPermissionService, PermissionService>(
    prov => new PermissionService(connectionString, prov.GetRequiredService<IPermissionRepository>(),
    prov.GetRequiredService<IRoleRepository>()));

builder.Services.AddScoped<IEmployeeManagementService, EmployeeManagementService>(
    prov => new EmployeeManagementService(
        connectionString, 
        prov.GetRequiredService<IEmployeeRepository>(),
        prov.GetRequiredService<IRoleRepository>(), 
        prov.GetRequiredService<IDepartmentRepository>(),
        prov.GetRequiredService<IFacilityRepository>()));

// Now, register the service layer. The container will automatically inject
// the concrete repositories we just configured into its constructor.
builder.Services.AddScoped<VisitRequestService>(
    provider => new VisitRequestService(
        connectionString,
        provider.GetRequiredService<IVisitRequestRepository>(),
        provider.GetRequiredService<IVisitorRepository>(),
        provider.GetRequiredService<IEscortAssignmentRepository>(),
        provider.GetRequiredService<IVehicleDetailsRepository>(),
        provider.GetRequiredService<IApprovalHistoryRepository>(),
        provider.GetRequiredService<IEmployeeRepository>()));

// Add services to the container.

builder.Services.AddScoped<IAuthorizationHandler, CanManageVisitRequestHandler>(
    provider => new CanManageVisitRequestHandler(
        provider.GetRequiredService<IEmployeeRepository>()
        ));

builder.Services.AddApiRateLimiter();
builder.Services.AddControllers();

// --- Custom Token Authentication Configuration ---
builder.Services.AddAuthentication("SimpleTokenScheme") // Define a custom scheme name
    .AddScheme<AuthenticationSchemeOptions, SimpleTokenAuthenticationHandler>(
        "SimpleTokenScheme", // Scheme name
        options => { }); // No specific options needed for this simple handler

// --- Authorization Policies Configuration ---
builder.Services.AddAuthorization(options =>
{
    // --- Role-based Policies ---
    options.AddPolicy("RequireEmployeeRole", policy => policy.RequireRole(EnumRole.Employee.GetDescription()));
    options.AddPolicy("RequireHodRole", policy => policy.RequireRole(EnumRole.HOD.GetDescription()));
    options.AddPolicy("RequireFacilityAdminRole", policy => policy.RequireRole(EnumRole.Facility_Admin.GetDescription()));
    options.AddPolicy("RequireSecurityDesk1Role", policy => policy.RequireRole(EnumRole.Security_Desk1.GetDescription()));
    options.AddPolicy("RequireSecurityDesk2Role", policy => policy.RequireRole(EnumRole.Security_Desk2.GetDescription()));
    options.AddPolicy("RequireSuperAdminRole", policy => policy.RequireRole(EnumRole.Super_Administrator.GetDescription()));
    options.AddPolicy("RequireFacilityAppAdminRole", policy => policy.RequireRole(EnumRole.Facility_based_Application_Administrator.GetDescription()));

    // --- Permission-based Policies (using custom "Permission" claim) ---
    options.AddPolicy("CanCreateVisitRequest", policy => policy.RequireClaim("Permission", "CREATE_VISIT_REQUEST"));
    options.AddPolicy("CanViewOwnVisitRequests", policy => policy.RequireClaim("Permission", "VIEW_OWN_VISIT_REQUESTS"));
    options.AddPolicy("CanResubmitVisitRequest", policy => policy.RequireClaim("Permission", "RESUBMIT_VISIT_REQUEST"));
    options.AddPolicy("CanCancelOwnVisitRequest", policy => policy.RequireClaim("Permission", "CANCEL_OWN_VISIT_REQUEST"));
    options.AddPolicy("CanViewApprovalHistory", policy => policy.RequireClaim("Permission", "VIEW_APPROVAL_HISTORY"));
    options.AddPolicy("CanViewSecurityCheckStatus", policy => policy.RequireClaim("Permission", "VIEW_SECURITY_CHECK_STATUS"));
    options.AddPolicy("CanApproveVisitRequest", policy => policy.RequireClaim("Permission", "APPROVE_VISIT_REQUEST"));
    options.AddPolicy("CanRejectVisitRequest", policy => policy.RequireClaim("Permission", "REJECT_VISIT_REQUEST"));
    options.AddPolicy("CanReturnVisitRequestForClarification", policy => policy.RequireClaim("Permission", "RETURN_VISIT_REQUEST_FOR_CLARIFICATION"));
    options.AddPolicy("CanViewDepartmentVisitRequests", policy => policy.RequireClaim("Permission", "VIEW_DEPARTMENT_VISIT_REQUESTS"));
    options.AddPolicy("CanViewFacilityVisitRequests", policy => policy.RequireClaim("Permission", "VIEW_FACILITY_VISIT_REQUESTS"));
    options.AddPolicy("CanManageFacilityEmployees", policy => policy.RequireClaim("Permission", "MANAGE_FACILITY_EMPLOYEES"));
    options.AddPolicy("CanManageEscortAssignments", policy => policy.RequireClaim("Permission", "MANAGE_ESCORT_ASSIGNMENTS"));
    options.AddPolicy("CanPerformInitialSecurityCheck", policy => policy.RequireClaim("Permission", "PERFORM_INITIAL_SECURITY_CHECK"));
    options.AddPolicy("CanCheckInVisitor", policy => policy.RequireClaim("Permission", "CHECK_IN_VISITOR"));
    options.AddPolicy("CanCheckOutVisitor", policy => policy.RequireClaim("Permission", "CHECK_OUT_VISITOR"));
    options.AddPolicy("CanRecordNoShow", policy => policy.RequireClaim("Permission", "RECORD_NO_SHOW"));
    options.AddPolicy("CanManageSecurityChecks", policy => policy.RequireClaim("Permission", "MANAGE_SECURITY_CHECKS"));
    options.AddPolicy("CanManageVehicleDetails", policy => policy.RequireClaim("Permission", "MANAGE_VEHICLE_DETAILS"));
    options.AddPolicy("CanViewSecurityLogs", policy => policy.RequireClaim("Permission", "VIEW_SECURITY_LOGS"));
    options.AddPolicy("CanPerformFinalSecurityApproval", policy => policy.RequireClaim("Permission", "PERFORM_FINAL_SECURITY_APPROVAL"));
    options.AddPolicy("CanViewAllSystemData", policy => policy.RequireClaim("Permission", "VIEW_ALL_SYSTEM_DATA"));
    options.AddPolicy("CanManageUsersAndRoles", policy => policy.RequireClaim("Permission", "MANAGE_USERS_AND_ROLES"));
    options.AddPolicy("CanManageAllEmployees", policy => policy.RequireClaim("Permission", "MANAGE_ALL_EMPLOYEES"));
    options.AddPolicy("CanManageAllFacilities", policy => policy.RequireClaim("Permission", "MANAGE_ALL_FACILITIES"));
    options.AddPolicy("CanManageDepartments", policy => policy.RequireClaim("Permission", "MANAGE_DEPARTMENTS"));
    options.AddPolicy("CanOverrideVisitStatus", policy => policy.RequireClaim("Permission", "OVERRIDE_VISIT_STATUS"));
    options.AddPolicy("CanManageFacilityData", policy => policy.RequireClaim("Permission", "MANAGE_FACILITY_DATA"));

    // Policy for HOD
    options.AddPolicy("HODPolicy", policy =>
    {
        policy.Requirements.Add(new CanManageVisitRequestRequirement(EnumRole.HOD.GetDescription()));
    });

    // Policy for Facility Admin
    options.AddPolicy("FacilityAdminPolicy", policy =>
    {
        policy.Requirements.Add(new CanManageVisitRequestRequirement(EnumRole.Facility_Admin.GetDescription()));
    });

    // Policy for Security Desk 1
    options.AddPolicy("SecurityDesk1Policy", policy =>
    {
        policy.Requirements.Add(new CanManageVisitRequestRequirement(EnumRole.Security_Desk1.GetDescription()));
    });

    // Policy for Security Desk 2
    options.AddPolicy("SecurityDesk2Policy", policy =>
    {
        policy.Requirements.Add(new CanManageVisitRequestRequirement(EnumRole.Security_Desk2.GetDescription()));
    });

});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{    

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Enter token as: Bearer {your_token}",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] { }
        }
    });
});


var app = builder.Build();

app.UseMiddleware<RequestResponseLoggingMiddleware>();

// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
    app.UseSwagger();
    app.UseSwaggerUI();
//}

app.UseHttpsRedirection();

app.UseApiRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
