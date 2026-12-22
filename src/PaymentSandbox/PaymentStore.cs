namespace PaymentSandbox;

public sealed class PaymentStore
{
    private readonly Lock gate = new();
    private readonly Dictionary<string, List<Payment>> attemptsById = new(StringComparer.Ordinal);

    public IReadOnlyList<Payment> GetHistory(string id)
    {
        lock (gate)
        {
            return attemptsById.TryGetValue(id, out var attempts) ? attempts.ToArray() : [];
        }
    }

    internal bool TryBegin(string id, decimal amount, out Payment payment)
    {
        lock (gate)
        {
            if (!attemptsById.TryGetValue(id, out var attempts))
            {
                attempts = [];
                attemptsById.Add(id, attempts);
            }
            else
            {
                payment = attempts[^1];
                if (payment.Amount != amount)
                {
                    throw new ArgumentException("This payment ID already belongs to a different amount.", nameof(amount));
                }

                if (!RetryPolicy.CanRetry(payment.Status))
                {
                    return false;
                }
            }

            payment = new Payment(id, amount, attempts.Count + 1, PaymentStatus.Pending);
            attempts.Add(payment);
            return true;
        }
    }

    internal Payment Complete(Payment pending, bool approved)
    {
        lock (gate)
        {
            var completed = pending with { Status = approved ? PaymentStatus.Succeeded : PaymentStatus.Failed };
            attemptsById[pending.Id][pending.AttemptNumber - 1] = completed;
            return completed;
        }
    }
}
