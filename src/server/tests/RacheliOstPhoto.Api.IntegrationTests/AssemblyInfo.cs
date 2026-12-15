// Collections run one after another. The rate limit tests boot a second ApiFactory in their own collection, and two
// WebApplicationFactory instances starting at the same time race inside the host resolver; sequential is safe.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
