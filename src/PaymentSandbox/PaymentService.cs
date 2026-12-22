namespace PaymentSandbox;

public sealed class PaymentService(PaymentStore store, IPaymentGateway gateway)
{
    public async Task<PaymentResult> ProcessAsync(string id, decimal amount)
    {
        PaymentValidator.Validate(id, amount);
        if (!store.TryBegin(id, amount, out var payment))
        {
            return new PaymentResult(payment, WasProcessed: false);
        }

        // An exception leaves the attempt pending because the decision is unknown.
        bool approved = await gateway.ApproveAsync(payment);
        return new PaymentResult(store.Complete(payment, approved), WasProcessed: true);
    }
}
