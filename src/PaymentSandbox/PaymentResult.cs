namespace PaymentSandbox;

public sealed record PaymentResult(Payment Payment, bool WasProcessed);
