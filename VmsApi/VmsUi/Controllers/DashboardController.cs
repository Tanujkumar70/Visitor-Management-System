using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VmsUi.Controllers
{
    [Authorize] // ensures only logged-in users can access
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
