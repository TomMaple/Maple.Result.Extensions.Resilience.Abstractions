# Retryable.TryReadValue(Object, Retryable) Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/Retryable.cs#L115" target="_blank">Retryable.cs</a>

Reads an item from the value that [GetValue()](Retryable_GetValue.md) returned, e.g., the member `retryable` of a response.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public static bool TryReadValue(object? value, out Retryable? item);
```

### Parameters
#### `value` [Object](https://learn.microsoft.com/dotnet/api/system.object)
A `Boolean`, or a [JsonElement](https://learn.microsoft.com/dotnet/api/system.text.json.jsonelement) that is `true` or `false`.

#### `item` [Retryable](Retryable.md)
When this method returns, the item; `null` if the `value` is anything else.

### Returns
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` if the item was read; otherwise, `false`.

### Exceptions
#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The `value` is an element of a [JsonDocument](https://learn.microsoft.com/dotnet/api/system.text.json.jsondocument) that was disposed, which is a mistake of the calling code. No other value makes this method throw.

## Remarks
It is the method of [IPublicErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT.md) that [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) calls for an error that was read from a response and whose [RawMembers](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorExtensionCollection/ErrorExtensionCollection_RawMembers.md) have a member `retryable`.

Only a Boolean is an answer: a text (e.g., `"true"`), a number and `null` are not read, and the error is then judged without the item.

## See Also
* [Retryable](Retryable.md)
* [GetValue()](Retryable_GetValue.md)
* [Format of the extension items](../../metadata-format.md)
