using BookReader.Core.Abstract.Events;
using BookReader.Core.Enums;

namespace BookReader.Core.Events
{
    public sealed record AiImportWordsEvent(int UserId, string FilePath) : IBusinessEvent
    {
        public EventTypes Type => EventTypes.AiImportWordsEvent;
    }
}
