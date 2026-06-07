namespace Domain.Entities;

public class AuditLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public required string Action { get; set; }
    public required string EntityName { get; set; }
    public required string EntityId { get; set; }
    public required string Description { get; set; }
    public required string IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}