using Xunit;

// Several tests change ambient process state (HttpContext.Current, Thread.CurrentPrincipal,
// CultureInfo.CurrentCulture) and share OWIN environment helpers.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
