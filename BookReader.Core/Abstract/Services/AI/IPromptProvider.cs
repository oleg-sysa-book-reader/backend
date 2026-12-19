namespace BookReader.Core.Abstract.Services.AI
{
    public interface IPromptProvider
    {
        Task<string> GetPromptAsync(string promptName,
            string version,
            Func<string, string>? enrichFunc,
            CancellationToken token);
    }
}
