using System.Threading.Tasks;

namespace Volo.Abp.AspNet.ProxyScripting;

/// <summary>
/// Contributes dynamic JavaScript client proxy script content for the ABP MVC UI.
/// Implemented by the Web API integration package for dynamically exposed application services.
/// </summary>
public interface IAbpClientProxyScriptProvider
{
    /// <summary>
    /// Generates the client proxy script. When <paramref name="serviceName"/> is specified,
    /// implementations may return the script only for that service (for example <c>app/book</c>).
    /// </summary>
    Task<string> GetScriptAsync(string? serviceName = null);
}
