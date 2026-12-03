namespace TaskFlow.CoreModels.Entities;

public sealed class AuditLog
{
    public int Id { get; set; }
    public int? ActorId { get; set; }
    public User? Actor { get; set; }
    public string Action { get; set; } = null!;
    public string EntityType { get; set; } = null!;
    public string? EntityId { get; set; }
    public string? MetadataJson { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
