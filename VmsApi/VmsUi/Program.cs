using Microsoft.AspNetCore.Authentication.Cookies;
using NToastNotify;
using Serilog;
using VmsUi.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/request-log-.txt", rollingInterval: RollingInterval.Day));

// Add services to the container
builder.Services.AddControllersWithViews();

// Add IHttpContextAccessor for accessing HttpContext in services
builder.Services.AddHttpContextAccessor();

// Add session support
//builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add services to the container.
builder.Services.AddControllersWithViews().AddNToastNotifyToastr(
    new ToastrOptions()
    {
        ProgressBar = false,
        PositionClass = ToastPositions.TopRight
    }); ;

// ? Add cookie authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Index";            // Redirect if not logged in
        options.LogoutPath = "/Account/Logout";          // Explicit logout path
        options.AccessDeniedPath = "/Account/AccessDenied"; // Redirect if forbidden
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = true;
    });

// ? Add authorization
builder.Services.AddAuthorization();

// Register your API service with HttpClient
builder.Services.AddHttpClient<VmsUi.Services.VisitRequestApiService>();

var app = builder.Build();

app.UseMiddleware<RequestResponseLoggingMiddleware>();
// Configure middleware
if (app.Environment.IsDevelopment())
{
    // Detailed exception page for developers
    app.UseDeveloperExceptionPage();
}
else
{
    // Use a custom error handling page for production
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();

app.UseRouting();

// ? Session middleware must come before authentication/authorization
app.UseSession();

// ? Authentication before Authorization
app.UseAuthentication();
app.UseAuthorization();

// Default route -> login page first
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Index}/{id?}");

app.Run();
