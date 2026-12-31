# Retryable.MemberName Property
## Definition
Namespace: [Maple.Results.Extensions.Resilience.Abstractions](../namespace.md)<br>
Assembly: Maple.Result.Extensions.Resilience.Abstractions.dll<br>
Source: <a href="https://github.com/TomMaple/Maple.Result.Extensions.Resilience.Abstractions/blob/v3.0.0-rc.5/src/Maple.Result.Extensions.Resilience.Abstractions/Retryable.cs#L79" target="_blank">Retryable.cs</a>

The name that the item suggests for its value: `retryable`.

```csharp
public static string MemberName { get; }
```

### Property Value
[String](https://learn.microsoft.com/dotnet/api/system.string)

`retryable`.

## Remarks
It is the property of [IPublicErrorExtension&lt;TSelf&gt;](https://github.com/TomMaple/Maple.Result/blob/main/docs/Reference/IPublicErrorExtensionT/IPublicErrorExtensionT.md). A library that writes a response decides whether it uses this name. An item is read from the member of a response that has this name, in any case (e.g., `Retryable`).

## See Also
* [Retryable](Retryable.md)
* [GetValue()](Retryable_GetValue.md)
