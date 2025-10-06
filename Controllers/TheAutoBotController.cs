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
            try
            {
                return View();
            }
            catch (Exception ex)
            {
                return View("Error", new ErrorViewModel { RequestId = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(string message, string requestType, IFormFile uploadedFile)
        {
            try
            {
                string response;
                // Retrieve chat history and repeated question count from session
                var chatHistory = HttpContext.Session.GetString("ChatHistory") ?? "";
                var lastQuestion = HttpContext.Session.GetString("LastUserQuestion") ?? "";
                int repeatCount = HttpContext.Session.GetInt32("RepeatUserQuestionCount") ?? 0;

                if (uploadedFile != null && uploadedFile.Length > 0)
                {
                    using var stream = uploadedFile.OpenReadStream();
                    response = await _theAutoBotService.ProcessFileAndAskAsync(message, uploadedFile.FileName, stream);
                }
                else
                {
                    // Normalize for repeat detection
                    var normalizedMessage = (message ?? "").Trim().ToLowerInvariant();
                    var normalizedLastQuestion = (lastQuestion ?? "").Trim().ToLowerInvariant();
                    if (normalizedMessage == normalizedLastQuestion)
                    {
                        repeatCount++;
                    }
                    else
                    {
                        repeatCount = 1;
                        lastQuestion = message;
                    }
                    HttpContext.Session.SetString("LastUserQuestion", message ?? "");
                    HttpContext.Session.SetInt32("RepeatUserQuestionCount", repeatCount);

                    // Append current user message to chat history
                    chatHistory += $"User: {message}\n";
                    response = await _theAutoBotService.QueryKnowledgeBaseAsync(message, chatHistory, repeatCount, "anthropic.claude-3-sonnet-20240229-v1:0");
                    // Append bot response to chat history
                    chatHistory += $"Bot: {response}\n";
                    // Save updated chat history to session
                    HttpContext.Session.SetString("ChatHistory", chatHistory);
                }

                return Json(new ChatMessage
                {
                    UserMessage = message,
                    BotResponse = response
                });
            }
            catch (Exception ex)
            {
                return Json(new ChatMessage
                {
                    UserMessage = message,
                    BotResponse = $"Error: {ex.Message}"
                });
            }
        }


        private async Task<string> ExtractFileTextAsync(string fileName, Stream stream)
        {
            try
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
                return "Unsupported file type.";
            }
            catch (Exception ex)
            {
                return $"Error extracting file: {ex.Message}";
            }
        }
    }
}
