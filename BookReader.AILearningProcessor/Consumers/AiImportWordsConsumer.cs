using BookReader.AILearningProcessor.Abstract;
using BookReader.Core.Events;
using MassTransit;

namespace BookReader.AILearningProcessor.Consumers
{
    public class AiImportWordsConsumer : IConsumer<AiImportWordsEvent>
    {
        private readonly ILogger<AiLearningConsumer> _logger;
        private readonly IAiLearningService _aiLearningService;
        public AiImportWordsConsumer(IAiLearningService aiLerningService, ILogger<AiLearningConsumer> logger)
        {
            _aiLearningService = aiLerningService;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<AiImportWordsEvent> context)
        {
            _logger.LogInformation("Received message. MessageId: {MessageId}, CorrelationId: {CorrelationId}",
                context.MessageId,
                context.CorrelationId);
            var correlationId = context.CorrelationId.ToString();
            using (Serilog.Context.LogContext.PushProperty("CorrelationId", context.CorrelationId))
            {
                await _aiLearningService.ImportUserLearningWordsAsync(context.Message.UserId,
                    context.Message.FilePath,
                    correlationId,
                    context.CancellationToken);
            }
        }
    }
}
