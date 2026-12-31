# RetryAfter.TryRead(String, RetryAfter) Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L219" target="_blank">RetryAfter.cs</a>

Reads an item from the text that [Write()](RetryAfter_Write.md) returned.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public static bool TryRead(string? value, out RetryAfter? item);
```

### Parameters
#### `value` [String](https://learn.microsoft.com/dotnet/api/system.string)
The written text: a JSON object.

#### `item` [RetryAfter](RetryAfter.md)
When this method returns, the item; `null` if the `value` cannot be read.

### Returns
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` if the item was read; otherwise, `false`. This method never throws.

## Remarks
It is the method of [IErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md) that [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) calls for an item that another .NET process wrote. Application code rarely calls it.

The text is read all or nothing: a `seconds` or an `at` that is there and not valid makes the whole text unreadable, also when it is a text that is not valid Unicode (e.g., the escape of a lone surrogate, `\ud800`). The member of a response is read with more tolerance, see [TryReadValue(Object, RetryAfter)](RetryAfter_TryReadValue.md), which also lists the valid values.

A value that is `null` counts as missing. A member with another name is ignored, whatever it holds, so that a later version can add one.

## See Also
* [RetryAfter](RetryAfter.md)
* [Write()](RetryAfter_Write.md)
* [TryReadValue(Object, RetryAfter)](RetryAfter_TryReadValue.md)
