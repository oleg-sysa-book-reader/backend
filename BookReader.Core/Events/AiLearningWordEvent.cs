using BookReader.Core.Abstract.Events;
using BookReader.Core.Enums;

namespace BookReader.Core.Events
{
    public sealed record AiLearningWordEvent(int LearningId, string SourceLang, string TargetLang) : IBusinessEvent
    {
        public EventTypes Type => EventTypes.AiLearningWordEvent;
    }
}
