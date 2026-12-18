using BookReader.AILearningProcessor.Abstract;
using BookReader.Core.Events;
using MassTransit;

namespace BookReader.AILearningProcessor.Consumers
{
    public class AiLearningConsumer: IConsumer<AiLearningWordEvent>
    {
        private readonly ILogger<AiLearningConsumer> _logger;
        private readonly IAiLearningService _aiLearningService;
        public AiLearningConsumer(IAiLearningService aiLerningService, ILogger<AiLearningConsumer> logger)
        {
            _aiLearningService = aiLerningService;
            _logger = logger;
        }
        public async Task Consume(ConsumeContext<AiLearningWordEvent> context)
        {
            _logger.LogInformation("Received message. MessageId: {MessageId}, CorrelationId: {CorrelationId}",
                context.MessageId,
                context.CorrelationId);
            var correlationId = context.CorrelationId.ToString();
            using (Serilog.Context.LogContext.PushProperty("CorrelationId", context.CorrelationId))
            {
                await _aiLearningService.BuildLearningData(
                    context.Message.LearningId,
                    context.Message.SourceLang,
                    context.Message.TargetLang,
                    context.Message.UserId,
                    correlationId,
                    context.CancellationToken);
            }
        }
    }
}
