using Xunit;

// Tests use Effort/EF6 providers and ABP application state and must run sequentially.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
