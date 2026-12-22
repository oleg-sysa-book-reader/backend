using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.API.Consumers
{
    public class LearningWordNotificationConsumerDefinition : ConsumerDefinition<LearningWordNotificationConsumer>
    {
        public LearningWordNotificationConsumerDefinition()
        {
            EndpointName = QueueNames.API_LEARNING_WORD_NOTIFICATION;
        }
    }
}
