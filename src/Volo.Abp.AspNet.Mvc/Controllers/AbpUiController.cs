using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Volo.Abp.AspNet.Mvc.ApplicationConfigurations;
using Volo.Abp.AspNet.ProxyScripting;
using Volo.Abp.AspNet.Security.AntiForgery;

namespace Volo.Abp.AspNet.Mvc.Controllers;

/// <summary>
/// Serves the dynamic ABP JavaScript configuration scripts consumed by the client-side API.
/// </summary>
[AllowAnonymous]
public class AbpUiController : Controller
{
    private readonly AbpApplicationConfigurationScriptBuilder _configurationScriptBuilder;
    private readonly AbpApplicationLocalizationScriptBuilder _localizationScriptBuilder;
    private readonly IEnumerable<IAbpClientProxyScriptProvider> _proxyScriptProviders;
    private readonly IAbpAntiForgeryManager _antiForgeryManager;

    public AbpUiController(
        AbpApplicationConfigurationScriptBuilder configurationScriptBuilder,
        AbpApplicationLocalizationScriptBuilder localizationScriptBuilder,
        IEnumerable<IAbpClientProxyScriptProvider> proxyScriptProviders,
        IAbpAntiForgeryManager antiForgeryManager)
    {
        _configurationScriptBuilder = configurationScriptBuilder;
        _localizationScriptBuilder = localizationScriptBuilder;
        _proxyScriptProviders = proxyScriptProviders;
        _antiForgeryManager = antiForgeryManager;
    }

    [HttpGet]
    public virtual async Task<ActionResult> ApplicationConfigurationScript()
    {
        if (HttpContext != null)
        {
            _antiForgeryManager.SetCookie(HttpContext);
        }

        var configuration = await _configurationScriptBuilder.BuildAsync();
        return CreateJavaScriptResult(_configurationScriptBuilder.BuildScript(configuration));
    }

    [HttpGet]
    public virtual async Task<ActionResult> ApplicationLocalizationScript(string? cultureName = null)
    {
        var localization = await _localizationScriptBuilder.BuildAsync(cultureName);
        return CreateJavaScriptResult(_localizationScriptBuilder.BuildScript(localization));
    }

    [HttpGet]
    public virtual async Task<ActionResult> ServiceProxyScript(string? name = null)
    {
        var scripts = new List<string>();

        foreach (var provider in _proxyScriptProviders)
        {
            var script = await provider.GetScriptAsync(name);
            if (!string.IsNullOrWhiteSpace(script))
            {
                scripts.Add(script);
            }
        }

        return CreateJavaScriptResult(string.Join("\n", scripts));
    }

    protected virtual ActionResult CreateJavaScriptResult(string script)
    {
        if (Response.Cache != null)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
        }

        return Content(script, "application/javascript", Encoding.UTF8);
    }
}
