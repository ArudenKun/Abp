namespace Volo.Abp.AspNet.SignalR;

/// <summary>
/// Options for the ABP ASP.NET SignalR 2 integration.
/// </summary>
public class AbpAspNetSignalROptions
{
    /// <summary>
    /// Automatically begins and completes a unit of work for incoming SignalR hub method calls.
    /// Default: true.
    /// </summary>
    public bool EnableUnitOfWork { get; set; } = true;
}
