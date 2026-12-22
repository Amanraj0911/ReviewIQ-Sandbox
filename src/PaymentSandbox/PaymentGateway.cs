namespace PaymentSandbox;

public interface IPaymentGateway
{
    // True means approval, false means a confirmed decline.
    Task<bool> ApproveAsync(Payment payment);
}

public sealed class FakePaymentGateway(Func<Payment, bool> approve) : IPaymentGateway
{
    public Task<bool> ApproveAsync(Payment payment) => Task.FromResult(approve(payment));
}
