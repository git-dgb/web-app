using Microsoft.AspNetCore.Mvc;
using UnbelievableWebApp.Services;

namespace UnbelievableWebApp.Controllers
{
    public class ServerMonitorController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public IActionResult Snapshot()
        {
            var snapshot = ServerMonitorService.GetSnapshot();

            return Json(snapshot);
        }
    }
}