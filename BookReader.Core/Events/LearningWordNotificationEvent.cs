using BookReader.Core.Abstract.Events;
using BookReader.Core.Enums;

namespace BookReader.Core.Events
{
    public record LearningWordNotificationEvent(int UserId, LearningDataGenerationStatus status, string? error = null) : IBusinessEvent
    {
        public EventTypes Type => EventTypes.LearningDataGenerationNotification;
    }
}
