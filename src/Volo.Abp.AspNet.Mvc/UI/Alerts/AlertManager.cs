namespace Volo.Abp.AspNet.Mvc.UI.Alerts;

/// <summary>
/// Default request-scoped <see cref="IAlertManager"/> implementation.
/// </summary>
public class AlertManager : IAlertManager
{
    public AlertList Alerts { get; }

    public AlertManager()
    {
        Alerts = new AlertList();
    }
}
