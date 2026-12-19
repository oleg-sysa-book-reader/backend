using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.API.Consumers
{
    public class APIImportLearningDataNotificationConsumerDefinition : ConsumerDefinition<APIImportLearningDataNotificationConsumer>
    {
        public APIImportLearningDataNotificationConsumerDefinition()
        {
            EndpointName = QueueNames.IMPORT_LEARNING_DATA_NOTIFICATION;
        }
    }
}
