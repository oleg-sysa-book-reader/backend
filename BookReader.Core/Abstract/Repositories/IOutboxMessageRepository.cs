using BookReader.Core.Enums;
using BookReader.Core.Models.Entities;

namespace BookReader.Core.Abstract.Repositories
{
    public interface IOutboxMessageRepository : IRepository
    {
        Task AddAsync(OutboxMessage message, CancellationToken token, bool saveChanges = true);
        Task<IEnumerable<OutboxMessage>> GetMessagesForProcessingAsync(CancellationToken token, OutboxMessageType? type = null);
        Task<OutboxMessage> GetByCorrelationIdAsync(string value, CancellationToken token);
    }
}
