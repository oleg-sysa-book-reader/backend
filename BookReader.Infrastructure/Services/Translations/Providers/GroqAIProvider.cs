using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BookReader.Core.Abstract.Services.AI;

namespace BookReader.Infrastructure.Services.Translations.Providers
{
    public class GroqAIProvider : IAIProvider
    {
        public string ProviderName => "Groq";
        private readonly HttpClient _httpClient;
        private readonly ITranslationProviderConfiguration _translationProviderConfiguration;
        public GroqAIProvider(HttpClient httpClient,
             ITranslationProviderConfiguration translationProviderConfiguration)
        {
            _httpClient = httpClient;
            _translationProviderConfiguration = translationProviderConfiguration;
        }

        public async Task<T> GenerateAsync<T>(string prompt, CancellationToken token = default)
        {
            var settings = _translationProviderConfiguration.GetActiveSettings(ProviderName);
            var url = $"{settings.BaseUrl.TrimEnd('/')}/chat/completions";
            using var request = new HttpRequestMessage(
                HttpMethod.Post, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.SecretKey);
            request.Content = JsonContent.Create(new
            {
                model = settings.ModelName,
                messages = new[] {
                    new
                    {
                        role = "user",
                        content = prompt
                    }
                },
                temperature = 0.2,
                max_completion_tokens = 4000
            });

            using var response = await _httpClient.SendAsync(request, token);
            var content = await response.Content.ReadAsStringAsync(token);

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException($"AI API error: {content}", null, response.StatusCode);
            }

            using var document = JsonDocument.Parse(content);

            var output = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrEmpty(output))
                throw new InvalidOperationException("AI API returned empty content.");

            using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(output));
            var desializedMeanings = await JsonSerializer.DeserializeAsync<T>(stream,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (desializedMeanings == null)
                throw new InvalidOperationException("Failed to deserialize AI API response.");

            return desializedMeanings;
        }
    }
}
