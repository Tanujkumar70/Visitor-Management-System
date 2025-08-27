using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Vms.Helper;
using Vms.Models.DTO;
using VmsUi.Services;
using VmsUi.Filters;
using Vms.Models.ViewModels;


namespace VmsUi.Controllers
{
    [NoCache]
    public class AccountController : Controller
    {
        private readonly VisitRequestApiService _visitRequestApiService;

        public AccountController(VisitRequestApiService visitRequestApiService)
        {
            _visitRequestApiService = visitRequestApiService;
        }

        // ✅ Login page - allow anonymous access
        // ✅ Login page - allow anonymous access
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Index(string returnUrl = null)
        {
            // 🔒 If user is already logged in, don't show login page again
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            ViewData["returnUrl"] = returnUrl;
            return View();
        }

        // ✅ Login submit - allow anonymous access
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginRequestDto loginRequest, string returnUrl = null)
        {
            if (string.IsNullOrEmpty(loginRequest.EmployeeId) || string.IsNullOrEmpty(loginRequest.Password))
            {
                ViewData["ErrorMessage"] = "Please enter both a username and a password.";
                return View(loginRequest);
            }

            var loginResponse = await _visitRequestApiService.CheckLoginCredential(loginRequest);

            if (loginResponse?.Token != null && !string.IsNullOrEmpty(loginResponse.Token.TokenId))
            {

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, loginResponse.SystemGeneratedEmployeeId.ToString() ?? ""),
                    new Claim(ClaimTypes.Name, loginResponse.Name ?? ""),
                    new Claim(ConstVariable.KeyToken, loginResponse.Token.TokenId)
                };
                if (loginResponse.Roles != null && loginResponse.Roles.Any())
                {
                    foreach (var role in loginResponse.Roles)
                    {
                        claims.Add(new Claim(ClaimTypes.Role, role));
                    }
                }

                var claimsIdentity = new ClaimsIdentity(
                    claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                };
               
                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);
              
                HttpContext.Session.SetString(ConstVariable.userInfo, JsonSerializer.Serialize(loginResponse));
                HttpContext.Session.SetString(ConstVariable.KeyToken, loginResponse.Token.TokenId);
                // Redirect to returnUrl if provided
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Dashboard");
            }

            ViewBag.Facilities = await _visitRequestApiService.GetFacilitiesAsync();

            ModelState.AddModelError(string.Empty, "Invalid username or password. Please try again.");
            return View(loginRequest);
        }

        // ✅ Logout - allow anonymous so redirect always works
        [HttpGet]
        [AllowAnonymous]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            // Clear cookie + session
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();

            return RedirectToAction("Index", "Account");
        }

        // ✅ AccessDenied - allow anonymous
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return Redirect("/Error/403");
        }


        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var userName = User.Identity.Name;

            // TODO: validate old password from DB, then update with new password
            var isPasswordChanged = await _visitRequestApiService.ChangePasswordAsync(userName, model.OldPassword, model.NewPassword);

            if (isPasswordChanged)
            {
                TempData["SuccessMessage"] = "Password changed successfully.";
                return RedirectToAction("Index", "Dashboard");
            }
            else
            {
                ModelState.AddModelError("", "Old password is incorrect.");
                return View(model);
            }
        }

    }
}
