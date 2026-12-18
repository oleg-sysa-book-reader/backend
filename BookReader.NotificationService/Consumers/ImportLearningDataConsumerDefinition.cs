using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.NotificationService.Consumers
{
    internal class ImportLearningDataConsumerDefinition : ConsumerDefinition<ImportLearningDataConsumer>
    {
        public ImportLearningDataConsumerDefinition()
        {
            EndpointName = QueueNames.IMPORT_LEARNING_DATA_NOTIFICATION;
        }
    }
}
