using Microsoft.AspNetCore.Mvc;

namespace BedrockMvcApp.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return Content("Home controller is working!");
        }
    }
}
