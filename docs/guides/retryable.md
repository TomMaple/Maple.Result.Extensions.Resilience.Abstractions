# Is the Error Retryable?

How to tell whether an error says that the operation may be retried, and how an error says it explicitly. A retry pipeline asks it before it waits for the [retry hint](retry-hint.md).

## Contents
* [Asking the question](#asking-the-question)
* [The rules](#the-rules)
* [Answering explicitly](#answering-explicitly)
* [An item of your application](#an-item-of-your-application)
* [The error, not the operation](#the-error-not-the-operation)

## Asking the question
`IsRetryable` on an `Error`, or `IsRetryableError` on a `Result` or `Result<T>`, tells whether the error says that the operation may be retried:
```csharp
if (result.IsRetryableError())
{
    // retry, if the operation is safe to repeat
}
```

A successful result is not retryable: `IsRetryableError` is `false`.

See more: [ErrorResilienceExtensions.IsRetryable](../Reference/ErrorResilienceExtensions/ErrorResilienceExtensions_IsRetryable.md), [OperationResultResilienceExtensions.IsRetryableError](../Reference/OperationResultResilienceExtensions/OperationResultResilienceExtensions_IsRetryableError.md)

## The rules
The items that answer are those that implement [IRetryability](../Reference/IRetryability/IRetryability.md): [Retryable](../Reference/Retryable/Retryable.md), [RetryAfter](../Reference/RetryAfter/RetryAfter.md) and the ones of your application. The first rule that matches gives the answer, whatever the order in which the items were added:

| # | Rule | Result |
| --- | --- | --- |
| 1 | An item says no, e.g., `new Retryable(false)` | `false`, also with a retry hint |
| 2 | An item says yes: a retry hint, or `new Retryable(true)` | `true`, whatever the category (e.g., a `Validation` error of a 413 with `Retry-After`) |
| 3 | The category is `Unavailable`, `Timeout` or `LimitExceeded` | `true` |
| 4 | Otherwise | `false`, also for `Critical` and `NotImplemented` |

* **A “no” wins**: whoever adds it knows a reason why a retry does not help, and no other item takes that reason away. The `Stripe-Should-Retry` and `x-should-retry` headers of other APIs forbid a retry in the same way.
* **A hint** says how long to wait, so the condition is temporary: *RFC 9110* defines `Retry-After` for any follow-up request (section 10.2.3), and a `Retry-After` on a `413 Content Too Large` says that the condition is temporary (section 15.5.14).
* **The categories** are the temporary ones: a service that is unavailable (`503`, section 15.6.4), an operation that took too long (`408` may be repeated, section 15.5.9), a limit that will reset (`429`, *RFC 6585*).
* **`Critical` and `NotImplemented` are not retryable by their category**: the server should say whether a condition is temporary or permanent (*RFC 9110*, sections 15.5 and 15.6), and a `500` alone does not. A server that knows that its error is temporary says so with an item.

An item that cannot be read (e.g., the text `"retryable": "true"` in a response body) counts as absent.

## Answering explicitly
Add a `Retryable` when the category or the hint would give the wrong answer:
```csharp
// A quota that is used up: retrying this month does not help, whatever the category says
var quotaUsedUp = Error.LimitExceeded(typeUri, "Monthly quota used up.")
    .With(new Retryable(false));

// A service that is being deployed rejects the request as invalid for a few seconds
var deploying = ErrorBuilder.Validation(typeUri, "The schema is being updated.")
    .Set(new Retryable(true))
    .Build();
```

A second `Retryable` replaces the first, and the retry hint stays.

A response can carry the answer in its body, as the member `retryable`, which is found whatever its case when the response is read. No standard HTTP header says it: `Retry-After` carries only the [retry hint](retry-hint.md), which is a “yes”. A client that reads only the headers therefore misses a `Retryable(false)`, and a `Retry-After` next to it tells that client to retry. See [In an HTTP response](../metadata-format.md#in-an-http-response).

See more: [Retryable](../Reference/Retryable/Retryable.md)

## An item of your application
An [extension item](https://github.com/TomMaple/Maple.Result/blob/main/docs/guides/errors.md#defining-an-item) of your application answers too when it implements `IRetryability`:
```csharp
// An internal item: the account is suspended, so no retry helps
public sealed record AccountSuspended(string Reason) : IErrorExtension<AccountSuspended>, IRetryability
{
    public bool IsRetryable => false;

    public string Write()
    {
        return Reason;
    }

    public static bool TryRead(string? value, [NotNullWhen(true)] out AccountSuspended? item)
    {
        item = value is null
            ? null
            : new AccountSuspended(value);

        return item is not null;
    }
}
```

An item that knows how long to wait does not say it through the interface: add a [RetryAfter](retry-hint.md) next to it.

> [!IMPORTANT]
> In another process, only the items of this package are always found. An item of your application arrives there as the name of its type and its text, and `IsRetryable` does not see it until its type is known. A “no” would be missed, and e.g. an `Unavailable` error would be retried again. Two ways out:
> * add the answer next to the item, which every reader finds: `error.With(new AccountSuspended("unpaid")).With(new Retryable(false))`, or
> * register the type in the options of the converter that reads the error. This comes with the versions for 3.0 of [Maple.Result.Serialization.SystemTextJson](https://github.com/TomMaple/Maple.Result.Serialization.SystemTextJson) and [NewtonsoftJson](https://github.com/TomMaple/Maple.Result.Serialization.NewtonsoftJson).

An internal item is not written to a response, so there only the first way works.

## The error, not the operation
> [!IMPORTANT]
> The answer describes the **error**. Whether the operation is safe to repeat (idempotent, *RFC 9110*, section 9.2.2) is for the caller to know: e.g., a payment that timed out may have been made.

An HTTP client retries a `GET` after a timeout without a second thought; a `POST` that creates an order needs an idempotency key, or a check of what happened, before it is sent again. `IsRetryable` cannot know which one the caller sent, so it answers only for the error.
