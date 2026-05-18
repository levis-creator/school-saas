// All integration tests share the same SeededPostgresFixture (one Postgres
// container, one seeded school), so they must be serialized — running them
// in parallel produces wildly state-dependent failures.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]
