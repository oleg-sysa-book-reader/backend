using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.BookProcessor.Consumers
{
    public class UploadBookConsumerDefinition : ConsumerDefinition<UploadBookConsumer>
    {
        public UploadBookConsumerDefinition()
        {
            EndpointName = QueueNames.BOOK_PROCESSING;
        }
    }
}
