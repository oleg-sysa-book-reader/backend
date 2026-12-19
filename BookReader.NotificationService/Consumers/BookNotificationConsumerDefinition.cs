using BookReader.Core.Constants;
using MassTransit;

namespace BookReader.NotificationService.Consumers
{
    public class BookNotificationConsumerDefinition : ConsumerDefinition<BookNotificationConsumer>
    {
        public BookNotificationConsumerDefinition()
        {
            EndpointName = QueueNames.BOOK_NOTIFICATIONS;
        }
    }
}
