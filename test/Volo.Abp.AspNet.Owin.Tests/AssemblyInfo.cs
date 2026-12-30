using Xunit;

// Tests modify ambient process state (HttpContext.Current, CultureInfo.CurrentCulture)
// and static bootstrapper state.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
