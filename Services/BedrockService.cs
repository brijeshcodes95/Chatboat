using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using System.Text;
using Newtonsoft.Json;

namespace BedrockMvcApp.Services
{
    public class BedrockService
    {
        private readonly AmazonBedrockRuntimeClient _client;

        public BedrockService()
        {
            var config = new AmazonBedrockRuntimeConfig
            {
                RegionEndpoint = Amazon.RegionEndpoint.USEast1 // use the correct region
            };

            _client = new AmazonBedrockRuntimeClient(config);
        }

        public async Task<string> GenerateTextAsync(string prompt)
        {
            var body = new
            {
                prompt = prompt,
                maxTokens = 200,
                temperature = 0.7
            };

            var bodyJson = JsonConvert.SerializeObject(body);

            var request = new InvokeModelRequest
            {
                ModelId = "ai21.j2-mid-v1", // ✅ or "amazon.nova-pro-v1:0" if you're using Nova Pro
                ContentType = "application/json",
                Accept = "application/json",
                Body = new MemoryStream(Encoding.UTF8.GetBytes(bodyJson))
            };

            try
            {
                var response = await _client.InvokeModelAsync(request);

                using var reader = new StreamReader(response.Body);
                var responseBody = await reader.ReadToEndAsync();

                // Adjust the parsing based on actual Bedrock model response format
                dynamic result = JsonConvert.DeserializeObject(responseBody);
                return result.completions?[0]?.data?.text ?? "No response from model.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }
    }
}
