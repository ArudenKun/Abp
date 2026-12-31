using System;

namespace Volo.Abp.AspNet.RealTime.Notifications;

[Serializable]
public class RealTimeNotification : IUserIdentifier
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public string NotificationName { get; set; } = string.Empty;

    public object? Data { get; set; }

    public DateTime CreationTime { get; set; } = DateTime.UtcNow;
}
