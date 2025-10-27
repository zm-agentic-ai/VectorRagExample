using Microsoft.Extensions.Configuration;
using MongoDB.Driver.Core.Configuration;
using OpenAI;
using OpenAI.Chat;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
namespace VectorSearch.Service
{
    public class OpenAiService
    {
        private readonly OpenAIClient client;

        public OpenAiService() { }

        public async Task<string> GenerateResponseAsync(string prompt)
        {
            string apikey = GetConnectionString("OpenAIKey");
            var apiKey = apikey;
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");
            var body = new
            {
                model = "gpt-4",
                messages = new[]
                {
                    new { role = "user", content = prompt }
                }
            };
            var json = JsonSerializer.Serialize(body);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await client.PostAsync("https://api.openai.com/v1/chat/completions", content);
            var result = await response.Content.ReadAsStringAsync();

            return result;

        }
        public static string GetConnectionString(string name)
        {
            // Build configuration
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory) // Current directory
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            // Get connection string
            return configuration.GetConnectionString(name);
        }
    }



}
