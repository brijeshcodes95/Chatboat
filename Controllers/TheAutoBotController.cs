using Microsoft.AspNetCore.Mvc;
using BedrockMvcApp.Services;
using BedrockMvcApp.Models;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using BedrockMvcApp.Common;

namespace BedrockMvcApp.Controllers
{
    public class TheAutoBotController : Controller
    {
        private readonly TheAutoBotService _theAutoBotService;

        public TheAutoBotController(TheAutoBotService theAutoBotService)
        {
            _theAutoBotService = theAutoBotService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(string message, string requestType, IFormFile uploadedFile)
        {
            string response;

            if (uploadedFile != null && uploadedFile.Length > 0)
            {
                using var stream = uploadedFile.OpenReadStream();
                response = await _theAutoBotService.ProcessFileAndAskAsync(message, uploadedFile.FileName, stream);
            }
            else
            {
                // No file → query Knowledge Base
                response = await _theAutoBotService.QueryKnowledgeBaseAsync(message, "anthropic.claude-3-sonnet-20240229-v1:0");
            }

            return Json(new ChatMessage
            {
                UserMessage = message,
                BotResponse = response
            });
        }


        private async Task<string> ExtractFileTextAsync(string fileName, Stream stream)
        {
            string extension = Path.GetExtension(fileName).ToLower();

            if (extension == ".pdf")
            {
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                return PdfExtractor.ExtractTextFromPdf(ms.ToArray());
            }
            else if (extension == ".txt")
            {
                using var reader = new StreamReader(stream);
                return await reader.ReadToEndAsync();
            }
            else if (extension == ".docx")
            {
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                return WordExtractor.ExtractTextFromDocx(ms);
            }
            else if (extension == ".jpg" || extension == ".jpeg" || extension == ".png")
            {
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                var base64Image = Convert.ToBase64String(ms.ToArray());
                return $"[IMAGE_BASE64]{base64Image}";
            }

            return string.Empty;
        }
    }
}
