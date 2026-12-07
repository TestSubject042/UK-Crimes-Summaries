using CrimeSearch.Business.Exceptions;
using CrimeSearch.Business.Models.Request;
using CrimeSearch.Business.Services.Interfaces;
using CrimeSearch.Models.Home;
using CrimeSearch.Models.Shared;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace CrimeSearch.Controllers
{
    public class HomeController : Controller
    {
        private readonly ICrimeSearchService _crimeService;

        public HomeController(ICrimeSearchService crimeService)
        {
            _crimeService = crimeService;
        }

        public IActionResult Index()
        {
            return View(new CrimeSearchViewModel());
        }

        public IActionResult About()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Search(CrimeSearchViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return View("Index", model);

            try
            {
                CrimeSummaryRequest request = new CrimeSummaryRequest
                {
                    Latitude = model.Latitude!.Value,
                    Longitude = model.Longitude!.Value,
                    Month = model.Month!
                };
                model.Results = (await _crimeService.GetCrimeSummaryAsync(request, cancellationToken)).ToList();
            }
            catch (CrimeSearchApiException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }

            return View("Index", model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
