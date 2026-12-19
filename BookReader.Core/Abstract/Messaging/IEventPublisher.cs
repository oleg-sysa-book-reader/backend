namespace BookReader.Core.Abstract.Events
{
    public interface IEventPublisher
    {
        Task SendQueueAsync<TEvent>(string queueName,
            TEvent e,
            string? correlationId,
            CancellationToken cancellationToken)
            where TEvent : class, IBusinessEvent;

        Task PublishTopicAsync<TEvent>(TEvent e,
            string? correlationId,
            CancellationToken cancellationToken)
            where TEvent : class, IBusinessEvent;
    }
}
