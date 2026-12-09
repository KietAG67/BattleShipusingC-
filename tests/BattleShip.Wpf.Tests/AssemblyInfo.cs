using Xunit;

// Test đổi các service dùng chung trong AppServices nên không chạy song song.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
