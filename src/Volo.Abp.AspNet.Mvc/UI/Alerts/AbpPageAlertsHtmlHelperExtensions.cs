using System.Collections.Generic;
using System.Web.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp;
using Volo.Abp.AspNet.Mvc.Extensions;

namespace Volo.Abp.AspNet.Mvc.UI.Alerts;

/// <summary>
/// HtmlHelper extensions used by the shared <c>_PageAlerts.cshtml</c> partial.
/// </summary>
public static class AbpPageAlertsHtmlHelperExtensions
{
    public static IReadOnlyList<AlertMessage> GetPageAlerts(this HtmlHelper htmlHelper)
    {
        Check.NotNull(htmlHelper, nameof(htmlHelper));

        var alerts = new List<AlertMessage>();
        var services = AbpMvcRequestServicesHelper.GetRequestServices(htmlHelper.ViewContext?.HttpContext);
        var alertManager = services?.GetService<IAlertManager>();
        if (alertManager != null)
        {
            alerts.AddRange(alertManager.Alerts);
        }

        var tempData = htmlHelper.ViewContext?.Controller?.TempData;
        if (tempData != null)
        {
            AddTempDataAlert(alerts, tempData, "SuccessMessage", AlertType.Success);
            AddTempDataAlert(alerts, tempData, "ErrorMessage", AlertType.Danger);
            AddTempDataAlert(alerts, tempData, "InfoMessage", AlertType.Info);
            AddTempDataAlert(alerts, tempData, "WarningMessage", AlertType.Warning);
        }

        return alerts;
    }

    private static void AddTempDataAlert(
        ICollection<AlertMessage> alerts,
        System.Web.Mvc.TempDataDictionary tempData,
        string key,
        AlertType type)
    {
        if (tempData[key] is string message && !string.IsNullOrWhiteSpace(message))
        {
            alerts.Add(new AlertMessage(type, message));
        }
    }
}
