using BookReader.Core.Abstract.Services.AI;

namespace BookReader.Infrastructure.Services.Translations.Providers
{
    public class PromptProvider : IPromptProvider
    {
        public PromptProvider()
        {
        }

        public async Task<string> GetPromptAsync(string promptName,
            string version,
            Func<string, string>? enrichFunc,
            CancellationToken token)
        {
            var prompt = await File.ReadAllTextAsync($"Prompts/{promptName}/{version}.txt", token);
            if (enrichFunc is not null)
                prompt = enrichFunc(prompt);

            return prompt;
        }
    }
}
