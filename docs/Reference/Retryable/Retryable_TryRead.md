# Retryable.TryRead(String, Retryable) Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/Retryable.cs#L88" target="_blank">Retryable.cs</a>

Reads an item from the text that [Write()](Retryable_Write.md) returned.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public static bool TryRead(string? value, out Retryable? item);
```

### Parameters
#### `value` [String](https://learn.microsoft.com/dotnet/api/system.string)
The written text: the JSON `true` or `false`, in lower case.

#### `item` [Retryable](Retryable.md)
When this method returns, the item; `null` if the `value` is any other text.

### Returns
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` if the item was read; otherwise, `false`. This method never throws.

## Remarks
It is the method of [IErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IErrorExtensionT/IErrorExtensionT.md) that [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) calls for an item that another .NET process wrote. Application code rarely calls it.

White space around the text is ignored. Any other text (e.g., `True`, `1` or `"true"` with the quotes) is not read.

## See Also
* [Retryable](Retryable.md)
* [Write()](Retryable_Write.md)
* [TryReadValue(Object, Retryable)](Retryable_TryReadValue.md)
