using BookReader.Core.Abstract.Services.Translations;
using BookReader.Core.Events;
using MassTransit;

namespace BookReader.API.Consumers
{
    public class APIImportLearningDataNotificationConsumer : IConsumer<ExcelImportNotificationEvent>
    {
        private readonly IApiLearningService _apiLearningService;
        public APIImportLearningDataNotificationConsumer(IApiLearningService apiLearningService)
        {
            _apiLearningService = apiLearningService;
        }
        public async Task Consume(ConsumeContext<ExcelImportNotificationEvent> context)
        {
            using (Serilog.Context.LogContext.PushProperty("CorrelationId", context.CorrelationId))
            {
                await _apiLearningService.RemoveLearningDataInCacheAsync(context.Message.UserId);
            }
        }
    }
}
