using BookReader.Core.Enums;

namespace BookReader.Core.Models.DTO.Outbox
{
    public class OutboxMessageDTO
    {
        public long Id { get; set; }
        public OutboxMessageType EventType { get; set; }
        public required string Payload { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? ProcessedAtUtc { get; set; }
        public int RetryCount { get; set; }
        public string? LastError { get; set; }
        public string? CorrelationId { get; set; }
    }
}
