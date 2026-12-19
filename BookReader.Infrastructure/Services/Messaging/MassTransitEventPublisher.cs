using BookReader.Core.Abstract.Events;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace BookReader.Infrastructure.Services.Messaging;

public class MassTransitEventPublisher : IEventPublisher
{
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ISendEndpointProvider _sendEndpointProvider;
    private readonly ILogger<MassTransitEventPublisher> _logger;

    public MassTransitEventPublisher(
        ISendEndpointProvider sendEndpointProvider,
        IPublishEndpoint publishEndpoint,
        ILogger<MassTransitEventPublisher> logger)
    {
        _sendEndpointProvider = sendEndpointProvider;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task SendQueueAsync<TEvent>(
        string queueName,
        TEvent e,
        string? correlationId,
        CancellationToken cancellationToken)
        where TEvent : class, IBusinessEvent
    {
        _logger.LogInformation(
            "Sending message to queue {QueueName}. CorrelationId: {CorrelationId}",
            queueName,
            correlationId);

        var endpoint = await _sendEndpointProvider.GetSendEndpoint(
            new Uri($"queue:{queueName}"));

        await endpoint.Send(e, context =>
        {
            if (!string.IsNullOrEmpty(correlationId))
                context.CorrelationId = Guid.Parse(correlationId);

        }, cancellationToken);
    }

    public async Task PublishTopicAsync<TEvent>(
        TEvent e,
        string? correlationId,
        CancellationToken cancellationToken)
        where TEvent : class, IBusinessEvent
    {
        _logger.LogInformation(
            "Publishing event. CorrelationId: {CorrelationId}",
            correlationId);

        await _publishEndpoint.Publish(e, context =>
        {
            if (!string.IsNullOrEmpty(correlationId))
                context.CorrelationId = Guid.Parse(correlationId);

        }, cancellationToken);
    }
}
