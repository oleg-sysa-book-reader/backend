using System.Net.Http.Json;
using System.Text.Json;
using BookReader.Core.Abstract.Services.AI;

namespace BookReader.Infrastructure.Services.Translations.Providers
{
    public class GeminiAIProvider : IAIProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ITranslationProviderConfiguration _translationProviderConfiguration;

        public string ProviderName => "Gemini";

        public GeminiAIProvider(HttpClient httpClient,
             ITranslationProviderConfiguration translationProviderConfiguration)
        {
            _httpClient = httpClient;
            _translationProviderConfiguration = translationProviderConfiguration;
        }

        public async Task<T> GenerateAsync<T>(string prompt, CancellationToken token = default)
        {
            var settings = _translationProviderConfiguration.GetActiveSettings(ProviderName);
            var url = $"{settings.BaseUrl.TrimEnd('/')}/{settings.ModelName}:generateContent";
            using var request = new HttpRequestMessage(
                HttpMethod.Post, url);

            request.Headers.Add("x-goog-api-key", settings.SecretKey);
            request.Content = JsonContent.Create(new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json",
                    maxOutputTokens = 8192,
                    temperature = 0.2
                }
            });

            using var response = await _httpClient.SendAsync(request, token);
            var content = await response.Content.ReadAsStringAsync(token);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"AI API error: {content}", null, response.StatusCode);
            }

            using var document = JsonDocument.Parse(content);

            var output = document.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            if(string.IsNullOrEmpty(output))
                throw new InvalidOperationException("AI API returned empty content.");

            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(output));
            var result = await JsonSerializer.DeserializeAsync<T>(stream,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    AllowTrailingCommas = true,
                    ReadCommentHandling = JsonCommentHandling.Skip
                });

            if(result == null)
                throw new InvalidOperationException("Failed to deserialize AI API response.");
            return result;
        }
    }
}

