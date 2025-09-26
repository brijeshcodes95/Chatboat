using Microsoft.AspNetCore.Mvc;
using BedrockMvcApp.Services;

namespace BedrockMvcApp.Controllers
{
    [Route("[controller]")]
    public class BedrockController : Controller
    {
        private readonly BedrockService _bedrockService;

        public BedrockController(BedrockService bedrockService)
        {
            _bedrockService = bedrockService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Index(string userPrompt)
        {
            var response = await _bedrockService.GenerateTextAsync(userPrompt);
            ViewBag.Response = response;
            return View();
        }

        [HttpGet("testbedrock")]
        public IActionResult Test()
        {
            return Content("Bedrock controller is reachable!");
        }
    }
}
