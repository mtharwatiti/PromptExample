using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace PromptExample
{
    internal class Program
    {
        static string Provider = "huggingface";
        static string Model = "openai/gpt-oss-20b";
        static string OutDir = "sentiment_runs";
        static string ApiKey = "OpenAI key";
        static async Task Main(string[] args)
        {
            Directory.CreateDirectory(OutDir);

            string prompt = "Analyze the sentiment of these sentences (positive, negative, or neutral):\n" +
                            "1. I absolutely love this movie!\n" +
                            "2. The weather is okay today.\n" +
                            "3. This phone is terrible and keeps freezing.";

            string output = await RunAsync(prompt);

            LogResult("sentiment", "example", prompt, output);
            Console.WriteLine("\nOutput:\n" + output);
        }

        static async Task<string> RunAsync(string prompt)
        {
            if (Provider == "huggingface")
                return await LlmHuggingFace(prompt);
            else
                throw new NotImplementedException("Provider not supported.");
        }

        static async Task<string> LlmHuggingFace(string prompt)
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", ApiKey);

            var messages = new[]
            {
            new { role = "system", content = "You are an NLP assistant that performs sentiment analysis accurately and briefly." },
            new { role = "user", content = prompt }
            };

            var payload = new
            {
                messages,
                model = Model,
                stream = false
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync(
                "https://router.huggingface.co/v1/chat/completions",
                content
            );

            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync();
                throw new Exception($"API Error: {response.StatusCode}\n{err}");
            }

            var responseJson = await response.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(responseJson);
                var root = doc.RootElement;

                if (root.ValueKind == JsonValueKind.Object &&
                    root.TryGetProperty("choices", out var txt) &&
                    txt[0].TryGetProperty("message", out var r))
                {
                    return r.GetProperty("content").GetString();
                }

                if (root.TryGetProperty("error", out var err))
                    return "API Error: " + err.GetString();

                return responseJson;
            }
            catch
            {
                return responseJson;
            }
        }

        static void LogResult(string kind, string name, string prompt, string output)
        {
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string basePath = Path.Combine(OutDir, $"{kind}_{name}_{timestamp}");

            File.WriteAllText($"{basePath}.prompt.txt", prompt);
            File.WriteAllText($"{basePath}.output.txt", output);

            Console.WriteLine($"Logged → {OutDir}");
        }
    }
}
