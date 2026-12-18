using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.NotificationService.Consumers
{
    public class LearningDataGenerationConsumerDefinition : ConsumerDefinition<LearningDataGenerationConsumer>
    {
        public LearningDataGenerationConsumerDefinition()
        {
            EndpointName = QueueNames.LEARNING_DATA_GENERATION_NOTIFICATION;
        }
    }
}
