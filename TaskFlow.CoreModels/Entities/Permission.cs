namespace TaskFlow.CoreModels.Entities;

public sealed class Permission
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public ICollection<RolePermission> RolePermissions { get; set; } = [];
}
