namespace BookReader.Core.Abstract.Services.AI
{
    public interface IAIProvider
    {
        string ProviderName { get; }
        Task<T> GenerateAsync<T>(string prompt, CancellationToken token = default);
    }
}
