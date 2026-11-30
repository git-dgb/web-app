using Microsoft.AspNetCore.Mvc;

namespace UnbelievableWebApp.Controllers
{
    public class ArticlesController : Controller
    {
        [HttpGet]
        public IActionResult MicrosoftRds()
        {
            return View();
        }

        [HttpGet]
        public IActionResult RdsGracePeriodExperiment()
        {
            return View();
        }
    }
}