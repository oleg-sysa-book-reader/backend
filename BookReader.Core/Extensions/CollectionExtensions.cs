using System.Diagnostics.CodeAnalysis;

namespace BookReader.Core.Extensions
{
    public static class CollectionExtensions
    {

        public static bool IsNullOrEmpty<T>([NotNullWhen(false)] this ICollection<T>? collection)
        {
            return collection == null || collection.Count == 0;
        }
    }
}
