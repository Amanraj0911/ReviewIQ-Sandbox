namespace PaymentSandbox;

public static class RetryPolicy
{
    public static bool CanRetry(PaymentStatus status) => status == PaymentStatus.Failed;
}
