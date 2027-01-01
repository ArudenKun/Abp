namespace Volo.Abp.AspNet.Mvc.UI.Alerts;

/// <summary>
/// Holds page alerts for the current request.
/// </summary>
public interface IAlertManager
{
    AlertList Alerts { get; }
}
