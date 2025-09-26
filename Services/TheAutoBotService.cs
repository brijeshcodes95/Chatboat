using System.Text;
using Amazon.BedrockAgentRuntime;
using Amazon.BedrockAgentRuntime.Model;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using BedrockMvcApp.Common;
using Newtonsoft.Json;
using BedrockMvcApp.Services;
public class TheAutoBotService
{
    private readonly AmazonBedrockRuntimeClient _runtimeClient;
    private readonly AmazonBedrockAgentRuntimeClient _agentClient;

    private readonly string _knowledgeBaseId = "7CTCSTMPGE";

    public TheAutoBotService(
        AmazonBedrockRuntimeClient runtimeClient,
        AmazonBedrockAgentRuntimeClient agentClient)
    {
        _runtimeClient = runtimeClient;
        _agentClient = agentClient;
    }

    // ✅ Decide flow based on extension
    public async Task<string> ProcessFileAndAskAsync(string prompt, string fileName, Stream fileStream)
    {
        string extension = Path.GetExtension(fileName).ToLower();

        if (extension == ".pdf" || extension == ".txt" || extension == ".docx")
        {
            // 🔹 Extract text then call Titan
            string text = await ExtractTextAsync(fileName, fileStream);
            return await InvokeModelAsync(prompt, "amazon.titan-text-express-v1", text);
        }
        else if (extension == ".jpg" || extension == ".jpeg" || extension == ".png")
        {
            // 🔹 Convert image to Base64 then call Claude Sonnet
            using var ms = new MemoryStream();
            await fileStream.CopyToAsync(ms);
            string base64Image = Convert.ToBase64String(ms.ToArray());

            return await InvokeVisionModelAsync(prompt, "anthropic.claude-3-sonnet-20240229-v1:0", base64Image);
        }

        return "Unsupported file type.";
    }

    private async Task<string> ExtractTextAsync(string fileName, Stream stream)
    {
        try
        {
            string ext = Path.GetExtension(fileName).ToLower();
            if (ext == ".pdf")
            {
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                return PdfExtractor.ExtractTextFromPdf(ms.ToArray());
            }
            else if (ext == ".txt")
            {
                using var reader = new StreamReader(stream);
                return await reader.ReadToEndAsync();
            }
            else if (ext == ".docx")
            {
                using var ms = new MemoryStream();
                await stream.CopyToAsync(ms);
                return WordExtractor.ExtractTextFromDocx(ms);
            }
            return "Unsupported file type.";
        }
        catch (Exception ex)
        {
            return $"Error extracting file: {ex.Message}";
        }
    }

    // ✅ Text model (Titan)
    public async Task<string> InvokeModelAsync(string prompt, string modelId, string extractedFileText = "")
    {
        if (!string.IsNullOrEmpty(extractedFileText))
        {
            prompt = $"Based on this file:\n{extractedFileText}\n\nAnswer this: {prompt}";
        }

        var requestBody = new
        {
            inputText = prompt,
            textGenerationConfig = new
            {
                temperature = 0.7,
                maxTokenCount = 512,
                topP = 0.9
            }
        };

        var bodyJson = JsonConvert.SerializeObject(requestBody);

        var request = new InvokeModelRequest
        {
            ModelId = modelId,
            ContentType = "application/json",
            Accept = "application/json",
            Body = new MemoryStream(Encoding.UTF8.GetBytes(bodyJson))
        };

        var response = await _runtimeClient.InvokeModelAsync(request);
        using var reader = new StreamReader(response.Body);
        var responseBody = await reader.ReadToEndAsync();
        try
        {
            dynamic modelResult = JsonConvert.DeserializeObject(responseBody);
            return modelResult?.results?[0]?.outputText ?? "No response from Titan.";
        }
        catch (Exception ex)
        {
            return $"Error parsing Titan response: {ex.Message}";
        }
    }

    // ✅ Vision model (Claude Sonnet)
    public async Task<string> InvokeVisionModelAsync(string prompt, string modelId, string base64Image)
    {
        var requestBody = new
        {
            anthropic_version = "bedrock-2023-05-31",
            messages = new object[]
            {
                new {
                    role = "user",
                    content = new object[]
                    {
                        new { type = "text", text = prompt },
                        new {
                            type = "image",
                            source = new {
                                type = "base64",
                                media_type = "image/png",
                                data = base64Image
                            }
                        }
                    }
                }
            },
            max_tokens = 512
        };

        var bodyJson = JsonConvert.SerializeObject(requestBody);

        var request = new InvokeModelRequest
        {
            ModelId = modelId,
            ContentType = "application/json",
            Accept = "application/json",
            Body = new MemoryStream(Encoding.UTF8.GetBytes(bodyJson))
        };

        var response = await _runtimeClient.InvokeModelAsync(request);
        using var reader = new StreamReader(response.Body);
        var responseBody = await reader.ReadToEndAsync();
        try
        {
            dynamic modelResult = JsonConvert.DeserializeObject(responseBody);
            return modelResult?.content?[0]?.text ?? "No response from vision model.";
        }
        catch (Exception ex)
        {
            return $"Error parsing vision model response: {ex.Message}";
        }
    }

    // ✅ Knowledge Base Query
    public async Task<string> QueryKnowledgeBaseAsync(string chatHistory, int repeatCount, string modelId)
    {
        string modelArn = $"arn:aws:bedrock:ca-central-1::foundation-model/{modelId}";

        var request = new RetrieveAndGenerateRequest
        {
            Input = new RetrieveAndGenerateInput { Text = chatHistory },
            RetrieveAndGenerateConfiguration = new RetrieveAndGenerateConfiguration
            {
                Type = "KNOWLEDGE_BASE",
                KnowledgeBaseConfiguration = new KnowledgeBaseRetrieveAndGenerateConfiguration
                {
                    KnowledgeBaseId = _knowledgeBaseId,
                    ModelArn = modelArn,
                    RetrievalConfiguration = new KnowledgeBaseRetrievalConfiguration
                    {
                        VectorSearchConfiguration = new KnowledgeBaseVectorSearchConfiguration
                        {
                            NumberOfResults = 5
                        }
                    }
                }
            }
        };

        var response = await _agentClient.RetrieveAndGenerateAsync(request);

        bool hasReferences = response.Citations != null &&
                             response.Citations.Any(c => c.RetrievedReferences?.Count > 0);

        if (hasReferences)
        {
            return response.Output?.Text ?? "No answer from KB.";
        }
        else if (repeatCount > 3)
        {
            // Create support ticket in Redmine only if repeatCount > 3
            var redmineUrl = "http://tfsserver:81/redmines";
            var apiKey = "78a07ed968ec0378556957dd75d3d5274f43d4f0";
            var redmineService = new RedmineSupportService(redmineUrl, apiKey);
            int projectId = 321; // Static project ID OF ALIS
            int userId = 796;    // Static UserId of Brijesh
            string subject = $"Support needed for chatbot query";
            var ticketResult = await redmineService.CreateSupportTicketAsync(subject, chatHistory, projectId, userId);
            if (ticketResult.Success)
            {
                return $"Sorry unable to answer. A support ticket has been created. Ticket No: {ticketResult.TicketId}";//, Description: {ticketResult.Description}";
            }
            else
            {
                return "Your question could not be answered, and there was an error creating a support ticket. Please contact administration at support@dyadtech.com.";
            }
        }
        else
        {
            return "Your question could not be answered. Please try rephrasing your question or contact support at support@dyadtech.com.";
        } 
    }
}
