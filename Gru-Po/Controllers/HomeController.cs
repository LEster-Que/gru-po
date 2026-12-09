using gru_po.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace gru_po.Controllers
{
    public class HomeController : Controller
    {
        private readonly AboutOptions _about;

        public HomeController(IOptions<AboutOptions> about)
        {
            _about = about.Value;
        }

        public IActionResult Index() => View();

        // Details about the application and its author (text comes from appsettings.json)
        public IActionResult About() => View(_about);

        public IActionResult Contact() => View(_about);

        // Shown for 404 and other error codes
        public IActionResult Status(int code)
        {
            Response.StatusCode = code;
            return View(code);
        }

        public IActionResult Error() => View();
    }
}
