using Xunit;

// Tests configure divergent EF6 DbContext models with dynamic filters and use process-wide
// LocalDB/Effort state; keep execution sequential to avoid cross-context filter caching races.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
