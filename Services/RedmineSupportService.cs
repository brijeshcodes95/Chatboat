using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace BedrockMvcApp.Services
{
    public class RedmineSupportService
    {
        private readonly string _redmineUrl;
        private readonly string _apiKey;

        public RedmineSupportService(string redmineUrl, string apiKey)
        {
            _redmineUrl = redmineUrl;
            _apiKey = apiKey;
        }

        public class RedmineTicketResult
        {
            public bool Success { get; set; }
            public int TicketId { get; set; }
            public string Description { get; set; }
        }

        public async Task<RedmineTicketResult> CreateSupportTicketAsync(string subject, string description, int projectId, int userId)
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("X-Redmine-API-Key", _apiKey);

            // Accept bugIssued, isGeneric, assignedToId, categoryId, parentIssueId as parameters (or set defaults here)
            int assignedToId = userId;
            int categoryId = 1053;
            int? parentIssueId = 178605; // null means omit from payload

            // Accept custom field IDs and values as parameters
           int bugIssuedFieldId = 10;
            int isGenericFieldId = 12;
            string bugIssuedValue = "1"; // or "2", "3" as needed
            string isGenericValue = "0"; // "0" for No, "1" for Yes

            var customFields = new[]
            {
                new { id = bugIssuedFieldId, value = bugIssuedValue },
                new { id = isGenericFieldId, value = isGenericValue }
            };

            var issueObj = new System.Dynamic.ExpandoObject() as IDictionary<string, object>;
            issueObj["project_id"] = projectId;
            issueObj["subject"] = subject;
            issueObj["description"] = description;
            issueObj["author_id"] = userId;
            issueObj["assigned_to_id"] = assignedToId;
            issueObj["category_id"] = categoryId;
            issueObj["custom_fields"] = customFields;
            if (parentIssueId.HasValue && parentIssueId.Value > 0)
            {
                issueObj["parent_issue_id"] = parentIssueId.Value;
            }

            var ticket = new { issue = issueObj };

            var json = JsonConvert.SerializeObject(ticket);
            var url = $"{_redmineUrl}/issues.json";
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // // Logging for debugging
            // System.Diagnostics.Debug.WriteLine($"Redmine URL: {url}");
            // System.Diagnostics.Debug.WriteLine($"Request Body: {json}");

            var response = await client.PostAsync(url, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"Redmine Error Response: {errorContent}");
                return new RedmineTicketResult {
                    Success = false,
                    Description = $"Redmine error: {errorContent}"
                };
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            System.Diagnostics.Debug.WriteLine($"Redmine Success Response: {responseContent}");
            dynamic result = JsonConvert.DeserializeObject(responseContent);
            int ticketId = result?.issue?.id ?? 0;
            string ticketDesc = result?.issue?.description ?? "";

            return new RedmineTicketResult
            {
                Success = true,
                TicketId = ticketId//,
               // Description = ticketDesc
            };
        }
    }
}
