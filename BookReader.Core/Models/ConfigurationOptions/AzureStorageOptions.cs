namespace BookReader.Core.Models.ConfigurationOptions
{
    public class AzureStorageOptions
    {
        public string ConnectionString { get; set; } = string.Empty;
        public string BooksContainer { get; set; } = string.Empty;
        public string ParsedBooksContainer { get; set; } = string.Empty;
        public string ImportWordsFilesContainer { get; set; } = string.Empty;
    }
}
