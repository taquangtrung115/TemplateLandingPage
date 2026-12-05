namespace OnePortal.Testing.Unit;

using System.Linq.Expressions;
using Moq;
using OnePortal.Contract.Abstractions.Shared;
using Xunit;

internal static class HandlerResultAssertions
{
    internal static async Task PreservesAsync<TStore, TValue>(
        Func<CancellationToken, Expression<Func<TStore, Task<Result<TValue>>>>> expectedCall,
        Func<TStore, CancellationToken, Task<Result<TValue>>> handle,
        TValue value)
        where TStore : class
    {
        Result<TValue>[] outcomes =
        [
            Result.Success(value),
            Result.Failure<TValue>(new Error("Store.TestFailure", "Operation rejected by the store."))
        ];

        foreach (var expected in outcomes)
        {
            using var cancellation = new CancellationTokenSource();
            var store = new Mock<TStore>(MockBehavior.Strict);
            var invocation = expectedCall(cancellation.Token);
            store.Setup(invocation).ReturnsAsync(expected);

            var result = await handle(store.Object, cancellation.Token);

            Assert.Equal(expected.IsSuccess, result.IsSuccess);
            Assert.Equal(expected.Error, result.Error);
            if (expected.IsSuccess)
                Assert.Equal(expected.Value, result.Value);
            store.Verify(invocation, Times.Once);
            store.VerifyNoOtherCalls();
        }
    }
}
