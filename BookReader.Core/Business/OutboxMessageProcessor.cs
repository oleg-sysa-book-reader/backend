using BookReader.Core.Abstract.Repositories;
using BookReader.Core.Abstract.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BookReader.Core.Business
{
    public class OutboxMessageProcessor : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<OutboxMessageProcessor> _logger;

        public OutboxMessageProcessor(
            IServiceScopeFactory scopeFactory,

            ILogger<OutboxMessageProcessor> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Started Outbox scanning.");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var handlers = scope.ServiceProvider.GetServices<IOutboxMessageHandler>().ToDictionary(h => h.Type);
                    var repo = scope.ServiceProvider.GetRequiredService<IOutboxMessageRepository>();
                    var messagesForProcessing = await repo.GetMessagesForProcessingAsync(stoppingToken);
                    var messageGroups = messagesForProcessing.GroupBy(m => m.EventType).ToDictionary(g=> g.Key, g=> g.ToList());
                    foreach (var messageGroup in messageGroups)
                    {
                        if (!handlers.TryGetValue(messageGroup.Key, out var handler))
                            continue;
                        await handler.HandleAsync(messageGroup.Value, stoppingToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Outbox processing failed");
                }

                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
            _logger.LogInformation("Outbox scan completed");
        }
    }
}
