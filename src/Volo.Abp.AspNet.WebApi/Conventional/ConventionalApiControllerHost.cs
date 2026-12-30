using System.Web.Http;

namespace Volo.Abp.AspNet.WebApi.Conventional;

/// <summary>
/// Thin <see cref="ApiController"/> host wrapping a resolved conventional application service instance.
/// </summary>
public sealed class ConventionalApiControllerHost : ApiController
{
    public object ServiceInstance { get; }

    public ConventionalApiControllerHost(object serviceInstance)
    {
        ServiceInstance = Check.NotNull(serviceInstance, nameof(serviceInstance));
    }
}
