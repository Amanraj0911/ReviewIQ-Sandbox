using Xunit;

namespace PaymentSandbox.Tests;

public class PaymentServiceTests
{
    [Fact]
    public async Task Replaying_a_success_returns_the_original_attempt_without_calling_the_gateway()
    {
        var store = new PaymentStore();
        var received = new List<Payment>();
        var service = new PaymentService(store, new FakePaymentGateway(payment =>
        {
            received.Add(payment);
            return true;
        }));

        var first = await service.ProcessAsync("order", 12.50m);
        var replay = await service.ProcessAsync("order", 12.5m);

        Assert.Equal(new Payment("order", 12.5m, 1, PaymentStatus.Pending), Assert.Single(received));
        Assert.Equal(new Payment("order", 12.5m, 1, PaymentStatus.Succeeded), first.Payment);
        Assert.True(first.WasProcessed);
        Assert.False(replay.WasProcessed);
        Assert.Equal(first.Payment, replay.Payment);
        Assert.Equal(first.Payment, Assert.Single(store.GetHistory("order")));
    }

    [Fact]
    public async Task Confirmed_declines_remain_retryable_and_each_completed_attempt_is_retained()
    {
        var store = new PaymentStore();
        int calls = 0;
        var service = new PaymentService(store, new FakePaymentGateway(_ => ++calls == 3));

        var first = await service.ProcessAsync("retry", 5m);
        var snapshot = store.GetHistory("retry");
        var second = await service.ProcessAsync("retry", 5m);
        var third = await service.ProcessAsync("retry", 5m);
        var replay = await service.ProcessAsync("retry", 5m);

        Assert.True(first.WasProcessed && second.WasProcessed && third.WasProcessed);
        Assert.False(replay.WasProcessed);
        Assert.Equal(3, calls);
        Assert.Equal(new Payment("retry", 5m, 1, PaymentStatus.Failed), first.Payment);
        Assert.Equal(first.Payment, Assert.Single(snapshot));
        Assert.Equal(new Payment("retry", 5m, 2, PaymentStatus.Failed), second.Payment);
        Assert.Equal(new Payment("retry", 5m, 3, PaymentStatus.Succeeded), third.Payment);
        Assert.Equal(third.Payment, replay.Payment);
        Assert.Equal(new[] { first.Payment, second.Payment, third.Payment }, store.GetHistory("retry"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Reusing_an_id_for_a_different_amount_preserves_the_original_attempt(bool approved)
    {
        var store = new PaymentStore();
        int calls = 0;
        var service = new PaymentService(store, new FakePaymentGateway(_ =>
        {
            calls++;
            return approved;
        }));
        var original = await service.ProcessAsync("order", 10m);

        await Assert.ThrowsAsync<ArgumentException>(() => service.ProcessAsync("order", 11m));

        Assert.Equal(1, calls);
        Assert.Equal(original.Payment, Assert.Single(store.GetHistory("order")));
    }

    [Fact]
    public async Task Unknown_gateway_outcome_preserves_pending_attempt_and_blocks_resubmission()
    {
        var store = new PaymentStore();
        int calls = 0;
        var service = new PaymentService(store, new FakePaymentGateway(_ =>
        {
            calls++;
            throw new TimeoutException();
        }));

        await Assert.ThrowsAsync<TimeoutException>(() => service.ProcessAsync("unknown", 10m));
        var replay = await service.ProcessAsync("unknown", 10m);

        Assert.False(replay.WasProcessed);
        Assert.Equal(new Payment("unknown", 10m, 1, PaymentStatus.Pending), replay.Payment);
        Assert.Equal(replay.Payment, Assert.Single(store.GetHistory("unknown")));
        Assert.Equal(1, calls);
    }
}
