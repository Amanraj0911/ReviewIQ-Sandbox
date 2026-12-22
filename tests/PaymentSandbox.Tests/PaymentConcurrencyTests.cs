using Xunit;

namespace PaymentSandbox.Tests;

public class PaymentConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task In_flight_attempt_blocks_duplicates_across_services_and_allows_other_ids(bool retry)
    {
        var store = new PaymentStore();
        if (retry)
        {
            var declining = new PaymentService(store, new FakePaymentGateway(_ => false));
            await declining.ProcessAsync("order", 25m);
        }

        var gateway = new PausedGateway();
        var service = new PaymentService(store, gateway);
        var other = new PaymentService(store, new FakePaymentGateway(payment => payment.Id == "independent"
            ? true
            : throw new InvalidOperationException("Duplicate reached the gateway.")));

        var processing = service.ProcessAsync("order", 25m);
        try
        {
            await gateway.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var duplicate = await other.ProcessAsync("order", 25m).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(duplicate.WasProcessed);
            Assert.Equal(new Payment("order", 25m, retry ? 2 : 1, PaymentStatus.Pending), duplicate.Payment);
            Assert.Equal(duplicate.Payment, store.GetHistory("order")[^1]);
            await Assert.ThrowsAsync<ArgumentException>(() => other.ProcessAsync("order", 26m));

            var independent = await other.ProcessAsync("independent", 25m).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(new Payment("independent", 25m, 1, PaymentStatus.Succeeded), independent.Payment);
            Assert.Equal(independent.Payment, Assert.Single(store.GetHistory("independent")));
        }
        finally
        {
            gateway.Decision.TrySetResult(true);
        }

        var completed = await processing;
        Assert.True(completed.WasProcessed);
        var history = store.GetHistory("order");
        Assert.Equal(retry ? 2 : 1, history.Count);
        Assert.Equal(PaymentStatus.Succeeded, history[^1].Status);
        Assert.Equal(completed.Payment, history[^1]);
    }

    private sealed class PausedGateway : IPaymentGateway
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Decision { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<bool> ApproveAsync(Payment payment)
        {
            Entered.SetResult();
            return Decision.Task;
        }
    }
}
