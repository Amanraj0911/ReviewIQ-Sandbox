namespace PaymentSandbox;

public static class PaymentValidator
{
    public static void Validate(string id, decimal amount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        if (amount <= 0m || decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Use a positive USD amount in whole cents.");
        }
    }
}
