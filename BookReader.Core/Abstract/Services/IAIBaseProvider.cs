namespace BookReader.Core.Abstract.Services
{
    public interface IAIBaseProvider : ITranslationProvider
    {
        string ModelName { get; }
        string PromptVersion { get; }
    }
}
