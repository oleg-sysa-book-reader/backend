using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Events;
using MassTransit;

namespace BookReader.API.Consumers
{
    public class LearningWordNotificationConsumer : IConsumer<LearningWordNotificationEvent>
    {
        private readonly IApiLearningService _apiLearningService;
        public LearningWordNotificationConsumer(IApiLearningService apiLearningService)
        {
            _apiLearningService = apiLearningService;
        }
        public async Task Consume(ConsumeContext<LearningWordNotificationEvent> context)
        {
            using (Serilog.Context.LogContext.PushProperty("CorrelationId", context.CorrelationId))
            {
                await _apiLearningService.RemoveLearningDataInCacheAsync(context.Message.UserId);
            }
        }
    }
}
