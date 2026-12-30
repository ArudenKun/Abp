using System;
using Microsoft.Owin;

namespace Volo.Abp.AspNet.Owin;

/// <summary>
/// Provides access to the OWIN context of the current request.
/// </summary>
public interface IOwinContextAccessor
{
    /// <summary>
    /// The current OWIN context, or <c>null</c> if there is no active OWIN request.
    /// </summary>
    IOwinContext? Context { get; }

    /// <summary>
    /// Changes the ambient OWIN context until the returned object is disposed.
    /// Intended to be used by OWIN middleware around the rest of the pipeline.
    /// </summary>
    IDisposable Change(IOwinContext? context);
}
