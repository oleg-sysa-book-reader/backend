using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.API.Consumers
{
    public class LearningDataNotificationConsumerDefinition : ConsumerDefinition<LearningDataNotificationConsumer>
    {
        public LearningDataNotificationConsumerDefinition()
        {
            EndpointName = QueueNames.IMPORT_LEARNING_DATA_NOTIFICATION;
        }
    }
}
