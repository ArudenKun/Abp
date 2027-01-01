namespace Volo.Abp.AspNet.Mvc.UI.Alerts;

/// <summary>
/// Maps <see cref="AlertType"/> values to Bootstrap 5 alert classes.
/// </summary>
public static class AlertTypeExtensions
{
    public static string ToBootstrapClass(this AlertType type)
    {
        switch (type)
        {
            case AlertType.Primary:
                return "alert-primary";
            case AlertType.Secondary:
                return "alert-secondary";
            case AlertType.Success:
                return "alert-success";
            case AlertType.Danger:
                return "alert-danger";
            case AlertType.Warning:
                return "alert-warning";
            case AlertType.Info:
                return "alert-info";
            case AlertType.Light:
                return "alert-light";
            case AlertType.Dark:
                return "alert-dark";
            case AlertType.Default:
            default:
                return "alert-secondary";
        }
    }
}
