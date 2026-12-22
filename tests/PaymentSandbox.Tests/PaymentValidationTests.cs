using System.Globalization;
using Xunit;

namespace PaymentSandbox.Tests;

public class PaymentValidationTests
{
    private readonly PaymentStore store = new();
    private readonly IPaymentGateway unexpectedGateway = new FakePaymentGateway(_ =>
        throw new InvalidOperationException("Invalid input reached the gateway."));

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("0.001")]
    [InlineData("12.345")]
    public async Task Invalid_amount_is_rejected_before_an_attempt_starts(string value)
    {
        var service = new PaymentService(store, unexpectedGateway);
        decimal amount = decimal.Parse(value, CultureInfo.InvariantCulture);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.ProcessAsync("order", amount));
        Assert.Empty(store.GetHistory("order"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Missing_id_is_rejected(string? id)
    {
        var service = new PaymentService(store, unexpectedGateway);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.ProcessAsync(id!, 10m));
    }

    [Theory]
    [InlineData("0.01")]
    [InlineData("19.9900")]
    [InlineData("79228162514264337593543950335")]
    public async Task Valid_cent_amount_is_passed_to_gateway_unchanged(string value)
    {
        decimal amount = decimal.Parse(value, CultureInfo.InvariantCulture);
        var service = new PaymentService(store, new FakePaymentGateway(payment => payment.Amount == amount));
        var result = await service.ProcessAsync("order", amount);
        Assert.Equal(PaymentStatus.Succeeded, result.Payment.Status);
        Assert.Equal(amount, result.Payment.Amount);
    }
}
