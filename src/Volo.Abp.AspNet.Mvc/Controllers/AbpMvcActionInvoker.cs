using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Web.Mvc;
using System.Web.Mvc.Async;
using Volo.Abp.AspNet.Mvc.Results;
using Volo.Abp.Content;

namespace Volo.Abp.AspNet.Mvc.Controllers;

/// <summary>
/// MVC 5 action invoker that runs synchronous actions through the synchronous filter pipeline.
/// <para>
/// MVC's <see cref="AsyncControllerActionInvoker"/> executes action filters in its Begin phase but
/// executes synchronous actions in its End phase. That splits the <see cref="System.Threading.ExecutionContext"/>,
/// so ambient values set by action filters (such as the ambient unit of work) are not visible to the
/// action. Running synchronous actions through <see cref="ControllerActionInvoker.InvokeAction"/> keeps
/// filters and the action in the same execution context. Asynchronous (<see cref="AsyncActionDescriptor"/>)
/// actions keep using the standard asynchronous pipeline.
/// </para>
/// </summary>
public class AbpMvcActionInvoker : AsyncControllerActionInvoker
{
    public override IAsyncResult BeginInvokeAction(
        ControllerContext controllerContext,
        string actionName,
        AsyncCallback callback,
        object state)
    {
        Check.NotNull(controllerContext, nameof(controllerContext));

        var controllerDescriptor = GetControllerDescriptor(controllerContext);
        var actionDescriptor = FindAction(controllerContext, controllerDescriptor, actionName);

        if (actionDescriptor == null || actionDescriptor is AsyncActionDescriptor)
        {
            return base.BeginInvokeAction(controllerContext, actionName, callback, state);
        }

        var result = new SynchronousInvocationResult(state);
        try
        {
            result.Found = InvokeAction(controllerContext, actionName);
        }
        catch (Exception ex)
        {
            result.Error = ExceptionDispatchInfo.Capture(ex);
        }

        if (callback != null)
        {
            callback(result);
        }

        return result;
    }

    public override bool EndInvokeAction(IAsyncResult asyncResult)
    {
        if (asyncResult is SynchronousInvocationResult synchronousResult)
        {
            synchronousResult.Error?.Throw();
            return synchronousResult.Found;
        }

        return base.EndInvokeAction(asyncResult);
    }

    protected override ActionResult CreateActionResult(
        ControllerContext controllerContext,
        ActionDescriptor actionDescriptor,
        object actionReturnValue)
    {
        if (actionReturnValue is IRemoteStreamContent remoteStreamContent)
        {
            return new AbpRemoteStreamContentResult(remoteStreamContent);
        }

        return base.CreateActionResult(controllerContext, actionDescriptor, actionReturnValue);
    }

    private sealed class SynchronousInvocationResult : IAsyncResult
    {
        private static readonly WaitHandle CompletedWaitHandle = new ManualResetEvent(true);

        public SynchronousInvocationResult(object state)
        {
            AsyncState = state;
        }

        public bool Found { get; set; }

        public ExceptionDispatchInfo? Error { get; set; }

        public object AsyncState { get; }

        public WaitHandle AsyncWaitHandle => CompletedWaitHandle;

        public bool CompletedSynchronously => true;

        public bool IsCompleted => true;
    }
}
