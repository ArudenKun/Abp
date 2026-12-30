using Xunit;

// Tests modify ambient process state (culture, OWIN ambient context) and MVC static state
// (ControllerBuilder, GlobalFilters) and must run sequentially.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
