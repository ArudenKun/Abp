using System;
using System.Collections.Generic;

namespace Volo.Abp.AspNet.RealTime;

[Serializable]
public class OnlineClient : IOnlineClient
{
    private Dictionary<string, object> _properties = new Dictionary<string, object>();

    public string ConnectionId { get; set; } = string.Empty;

    public string IpAddress { get; set; } = string.Empty;

    public Guid? TenantId { get; set; }

    public Guid? UserId { get; set; }

    public DateTime ConnectTime { get; set; }

    public object this[string key]
    {
        get => Properties[key];
        set => Properties[key] = value;
    }

    public Dictionary<string, object> Properties
    {
        get => _properties;
        set => _properties = value ?? throw new ArgumentNullException(nameof(value));
    }

    public OnlineClient()
    {
        ConnectTime = DateTime.UtcNow;
    }

    public OnlineClient(string connectionId, string ipAddress, Guid? tenantId, Guid? userId)
        : this()
    {
        ConnectionId = connectionId;
        IpAddress = ipAddress;
        TenantId = tenantId;
        UserId = userId;
        Properties = new Dictionary<string, object>();
    }

    public override string ToString()
    {
        return $"{ConnectionId} ({UserId?.ToString() ?? "anonymous"})";
    }
}
