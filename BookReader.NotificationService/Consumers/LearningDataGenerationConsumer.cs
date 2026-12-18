using BookReader.Core.Events;
using BookReader.NotificationService.Abstract;
using MassTransit;

namespace BookReader.NotificationService.Consumers
{
    public class LearningDataGenerationConsumer : IConsumer<LearningWordNotificationEvent>
    {
        private readonly INotificationManager _notificationManager;
        public LearningDataGenerationConsumer(INotificationManager notificationManager)
        {
            _notificationManager = notificationManager;
        }
        public async Task Consume(ConsumeContext<LearningWordNotificationEvent> context)
        {
            using (Serilog.Context.LogContext.PushProperty("CorrelationId", context.CorrelationId))
            {
                await _notificationManager.SendAsync(context.Message.UserId, context.Message);
            }
        }
    }
}
