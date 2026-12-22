# ReviewIQ-Sandbox

A .NET 10 payment simulator for ReviewIQ's context-aware code review experiments. The console application uses an in-memory store and a deterministic fake gateway. It requires no credentials and processes no real payments.

## Run locally

Install the .NET 10 SDK and run these commands from the repository root. The first build restores the xUnit dependencies from NuGet.

```sh
dotnet build
dotnet test
dotnet run --project src/PaymentSandbox
```

The demo submits the same payment three times. Its gateway declines the first attempt and approves the retry.

```text
Submission 1: processed, attempt 1, Failed
Submission 2: processed, attempt 2, Succeeded
Submission 3: skipped, attempt 2, Succeeded
```

## Payment rules

A payment ID is a case-sensitive idempotency key. Each ID belongs to one USD amount, which must be positive and representable in whole cents. Blank IDs, invalid amounts and attempts to reuse an ID for a different amount raise argument exceptions before reaching the gateway.

| Latest attempt for this ID | On submission with the same amount |
| --- | --- |
| None | Reserve attempt 1 as pending and call the gateway. |
| Pending | Return the pending attempt and skip the gateway. |
| Succeeded | Return the successful attempt and skip the gateway. |
| Failed | Reserve the next numbered attempt and call the gateway. |

Each submission makes at most one gateway call. An approval completes the attempt as succeeded. A confirmed decline completes it as failed and allows an explicit retry. If the gateway throws, the service propagates the exception and leaves the attempt pending because its outcome is unknown.

The store reserves attempts under a lock and releases it before the gateway call. Services that share a store therefore see the same pending reservation while other IDs can proceed. `GetHistory(id)` returns an ordered snapshot of the attempts, including earlier declines. History and duplicate protection last for the lifetime of that store.

## Repository layout

| Path | Responsibility |
| --- | --- |
| `PaymentSandbox.slnx` | Groups the application and test projects. |
| `src/PaymentSandbox/Program.cs` | Constructs the service with a shared store and fake gateway and runs the demo. |
| `src/PaymentSandbox/PaymentService.cs` | Coordinates validation, reservation, the gateway call and completion. |
| `src/PaymentSandbox/PaymentStore.cs` | Owns attempt history, amount consistency and synchronized state changes. |
| `src/PaymentSandbox/RetryPolicy.cs` | Determines retry eligibility from the latest status. |
| `src/PaymentSandbox/Payment.cs` | Represents an immutable snapshot of one numbered attempt. |
| `src/PaymentSandbox/PaymentStatus.cs` | Defines pending, succeeded and failed states. |
| `src/PaymentSandbox/PaymentValidator.cs` | Validates IDs and USD amounts. |
| `src/PaymentSandbox/PaymentGateway.cs` | Defines the gateway interface and the configurable, in-process fake. |
| `src/PaymentSandbox/PaymentResult.cs` | Returns the attempt and whether this submission processed it. |
| `tests/PaymentSandbox.Tests/PaymentServiceTests.cs` | Covers outcomes, replay, retries, history and amount conflicts. |
| `tests/PaymentSandbox.Tests/PaymentValidationTests.cs` | Covers invalid inputs and valid amount boundaries. |
| `tests/PaymentSandbox.Tests/PaymentConcurrencyTests.cs` | Covers overlapping submissions during a first attempt and a retry, plus independent payments. |
