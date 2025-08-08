using Microsoft.AspNetCore.Mvc;

namespace VmsUi.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}