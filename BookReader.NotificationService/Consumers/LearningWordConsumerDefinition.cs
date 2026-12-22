using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.NotificationService.Consumers
{
    public class LearningWordConsumerDefinition : ConsumerDefinition<LearningWordConsumer>
    {
        public LearningWordConsumerDefinition()
        {
            EndpointName = QueueNames.LEARNING_WORD_NOTIFICATION;
        }
    }
}
