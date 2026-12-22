using PaymentSandbox;

var store = new PaymentStore();
var gateway = new FakePaymentGateway(payment => payment.AttemptNumber > 1);
var service = new PaymentService(store, gateway);

for (int submission = 1; submission <= 3; submission++)
{
    var result = await service.ProcessAsync("demo-order", 19.95m);
    var action = result.WasProcessed ? "processed" : "skipped";
    Console.WriteLine($"Submission {submission}: {action}, attempt {result.Payment.AttemptNumber}, {result.Payment.Status}");
}
