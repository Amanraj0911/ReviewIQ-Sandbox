namespace PaymentSandbox;

public sealed record Payment(string Id, decimal Amount, int AttemptNumber, PaymentStatus Status);
