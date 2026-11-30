
using Microsoft.AspNetCore.Mvc;
using UnbelievableWebApp.Models;
using UnbelievableWebApp.Services;

namespace UnbelievableWebApp.Controllers
{
    public class IpCalculatorController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View(new IpCalculatorViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(IpCalculatorViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            bool success = Ipv4CalculatorService.TryCalculate(
                model.IpAddress,
                model.PrefixLength,
                out Ipv4CalculationResult? result,
                out string error);

            if (!success)
            {
                ModelState.AddModelError(nameof(model.IpAddress), error);
                return View(model);
            }

            model.IpAddress = result!.IpAddress;
            model.Result = result;

            return View(model);
        }
    }
}
