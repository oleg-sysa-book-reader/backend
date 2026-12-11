using BookReader.Core.Enums;
using BookReader.Core.Models.Entities;

namespace BookReader.BookProcessor.Abstract
{
    public interface IOutboxMessageHandler
    {
        OutboxMessageType Type { get; }
        Task HandleAsync(ICollection<OutboxMessage> messages, CancellationToken token);
    }
}
