using System;
using System.Collections.Generic;
using System.Threading;
using System.Web;
using Microsoft.Owin;
using Volo.Abp.DependencyInjection;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// Default <see cref="IOwinContextAccessor"/>.
/// Uses an <see cref="AsyncLocal{T}"/> value set by the OWIN middleware and falls back to the OWIN
/// environment stored in <see cref="HttpContext.Items"/> by Microsoft.Owin.Host.SystemWeb.
/// </summary>
public class OwinContextAccessor : IOwinContextAccessor, ISingletonDependency
{
    private readonly AsyncLocal<IOwinContext?> _current = new();

    public virtual IOwinContext? Context
    {
        get
        {
            if (_current.Value != null)
            {
                return _current.Value;
            }

            return GetSystemWebContext();
        }
    }

    public virtual IDisposable Change(IOwinContext? context)
    {
        var parent = _current.Value;
        _current.Value = context;

        return new DisposeAction<ValueTuple<AsyncLocal<IOwinContext?>, IOwinContext?>>(
            static state => state.Item1.Value = state.Item2,
            (_current, parent)
        );
    }

    protected virtual IOwinContext? GetSystemWebContext()
    {
        var httpContext = HttpContext.Current;
        if (httpContext == null)
        {
            return null;
        }

        if (
            httpContext.Items[AbpAspNetConsts.OwinEnvironmentKey]
            is IDictionary<string, object> environment
        )
        {
            return new OwinContext(environment);
        }

        return null;
    }
}
