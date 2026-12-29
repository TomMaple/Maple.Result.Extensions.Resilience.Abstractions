# RetryAfter.TryReadValue(Object, RetryAfter) Method
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/main/src/Maple.Result.Extensions.Resilience.Abstractions/RetryAfter.cs#L278" target="_blank">RetryAfter.cs</a>

Reads an item from the value that [GetValue()](RetryAfter_GetValue.md) returned, e.g., the member `retryAfter` of a response.

```csharp
[EditorBrowsable(EditorBrowsableState.Never)]
public static bool TryReadValue(object? value, out RetryAfter? item);
```

### Parameters
#### `value` [Object](https://learn.microsoft.com/dotnet/api/system.object)
A dictionary with text keys of plain values or JSON elements, or a [JsonElement](https://learn.microsoft.com/dotnet/api/system.text.json.jsonelement) that is an object.

#### `item` [RetryAfter](RetryAfter.md)
When this method returns, the item; `null` if neither value was read.

### Returns
[Boolean](https://learn.microsoft.com/dotnet/api/system.boolean)

`true` if at least one of the values was read; otherwise, `false`.

### Exceptions
#### [ObjectDisposedException](https://learn.microsoft.com/dotnet/api/system.objectdisposedexception)
The `value` is or holds an element of a [JsonDocument](https://learn.microsoft.com/dotnet/api/system.text.json.jsondocument) that was disposed, which is a mistake of the calling code. No other value makes this method throw.

## Remarks
It is the method of [IPublicErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT.md) that [Error.TryGet&lt;T&gt;(T)](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/Error/Error_TryGet.md) calls for an error that was read from a response and whose [RawMembers](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/ErrorExtensionCollection/ErrorExtensionCollection_RawMembers.md) have a member `retryAfter`.

The response of another service is not trusted to follow the format: a value that is not valid is left out, and the other one is kept.

| Name | Read | Not read |
| --- | --- | --- |
| `seconds` | a number that is not negative and fits a `TimeSpan`, with or without a fraction | a negative or a larger number, NaN, an infinity, a text |
| `at` | an *RFC 3339* text with an upper-case `T`, any fraction of a second, and `Z` or a numeric offset, also when it has passed | a date without an offset, an HTTP-date, a number, a text that is not valid Unicode (e.g., the escape of a lone surrogate, `\ud800`) |

* From a `Double` or a `Single`, the delay may differ by a part of a millisecond; any other number is read to the tick.
* The names are compared with their case, and a member with another name is ignored.
* When a name is repeated, the last value counts, also when it is not valid.
* A number alone (e.g., `"retryAfter": 120`) is not read, as its unit is not known.

## See Also
* [RetryAfter](RetryAfter.md)
* [GetValue()](RetryAfter_GetValue.md)
* [Format of the extension items](../../metadata-format.md)
