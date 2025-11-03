using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Newtonsoft.Json.Linq;
using NToastNotify;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Vms.Helper;
using Vms.Models.DTO;
using VmsUi.Filters;
using VmsUi.Services;


namespace VmsUi.Controllers
{
    [NoCache]
    public class AccountController : Controller
    {
        private readonly VisitRequestApiService _visitRequestApiService;
        private readonly IToastNotification _toastNotification;

        public AccountController(VisitRequestApiService visitRequestApiService, IToastNotification toastNotification)
        {
            _visitRequestApiService = visitRequestApiService;
            _toastNotification = toastNotification;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(string returnUrl = null)
        {
            // 🔒 If user is already logged in, don't show login page again
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                if (string.IsNullOrEmpty(userJson))
                {
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    HttpContext.Session.Clear();
                    return RedirectToAction("Index", "Account");
                }
                return RedirectToAction("Index", "Dashboard");
            }

            ViewData["returnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginRequestDto loginRequest, string returnUrl = null)
        {
            try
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
            catch (ApiException ex) when (ex.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                ModelState.AddModelError(string.Empty, "Login failed. Please check your Employee ID and Password.");
                //_toastNotification.AddErrorToastMessage("Login failed. Please check your Employee ID and Password.");
                return View(loginRequest);
                
            }
            catch (ApiException)
            {
                _toastNotification.AddErrorToastMessage("Failed to process. Please try again.");
                return RedirectToAction("Index", "Account");
            }
        }

        // ✅ Logout - allow anonymous so redirect always works
        [HttpGet]
        //[AllowAnonymous]
        [Authorize]
        //[ValidateAntiForgeryToken]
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
        public async Task<IActionResult> ChangePassword(EmployeeUpdatePasswordDto employeeUpdatePasswordDto)
        {
            try
            {
                if (employeeUpdatePasswordDto.ConfirmPassword != employeeUpdatePasswordDto.NewPassword)
                {
                    ModelState.AddModelError("NewPassMatch", "New Password not match with confirm password.");
                }


                var userJson = HttpContext.Session.GetString(ConstVariable.userInfo);
                if (!string.IsNullOrEmpty(userJson))
                {
                    var userObj = System.Text.Json.JsonSerializer.Deserialize<LoginResponse>(userJson);
                    employeeUpdatePasswordDto.EmployeeId = userObj.SystemGeneratedEmployeeId.ToString();
                }

                ModelState.Clear();
                TryValidateModel(employeeUpdatePasswordDto);

                if (!ModelState.IsValid)
                    return View(employeeUpdatePasswordDto);

                // TODO: validate old password from DB, then update with new password
                var res = await _visitRequestApiService.ChangePasswordAsync(employeeUpdatePasswordDto);
                _toastNotification.AddSuccessToastMessage(res.Message);


                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                HttpContext.Session.Clear();

                return RedirectToAction("Index", "Account");
            }
            catch (ApiException)
            {
                _toastNotification.AddErrorToastMessage("Failed to load visit request details. Please try again.");
                return RedirectToAction("Index", "Dashboard");
            }

        }

    }
}
