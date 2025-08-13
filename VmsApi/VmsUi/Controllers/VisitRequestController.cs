using Microsoft.AspNetCore.Mvc;

namespace VmsUi.Controllers
{
    public class VisitRequestController : Controller
    {
        public IActionResult Create()
        {
            return View();
        }
    }
}
