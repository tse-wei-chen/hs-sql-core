using Xunit.Sdk;
using Xunit.v3;

// Physical databases are shared by test classes within each CI provider job.
[assembly: Parallelization(Mode = ParallelMode.None)]
