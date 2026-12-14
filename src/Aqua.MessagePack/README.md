# aqua-core-messagepack

MessagePack serialization for _Aqua_ types.

This package adds MessagePack (v4) support to `aqua-core`, so `DynamicObject` and the `Aqua.TypeSystem` metadata types round-trip through `MessagePackSerializer` with configurable reference handling.

## Installation

```powershell
dotnet add package aqua-core-messagepack
```

## Target frameworks

- netstandard2.0
- net10.0
- net11.0

## Usage

Use one of the pre-built option presets:

```C#
var options = AquaMessagePack.Preserve;

byte[] data = MessagePackSerializer.Serialize(dynamicObject, options);

DynamicObject copy = MessagePackSerializer.Deserialize<DynamicObject>(data, options);
```

Or configure from a built-in preset:

```C#
var options = MessagePackSerializerOptions.Default.ConfigureAqua(ReferenceHandler.Preserve);
```

Or compose Aqua's formatters on a custom factory chain:

```C#
var factory = MessagePackFormatterFactory.Default.WithAquaFormatters(ReferenceHandler.Preserve);
var options = new MessagePackSerializerOptions(factory);
```

## Reference handling

The `ReferenceHandler` mode is applied at serialization time:

| Mode | Behavior |
| --- | --- |
| `Unspecified` | No reference tracking; cyclic references throw. |
| `Preserve` | Native MessagePack circular-reference format. |
| `IgnoreCycles` | Path-based back-edge suppression; true back-edges are written as `nil`. |

## Features

- **Tagged-union `object` formatter.** `AquaValueFormatter` encodes `object` as a `[tag, payload]` union so Aqua structural types can live in heterogeneous collections, and it takes priority over the stock `ObjectFallbackFormatterFactory`.
- **Mode-aware formatters.** `AquaFormatterFactory` serves the Aqua types with formatters that respect the chosen `ReferenceHandler` mode.
- **Null preservation.** A `DynamicObject` with null `Properties` (the `IsNull` case) round-trips as `nil`.

## Key types

| Type | Purpose |
| --- | --- |
| `AquaMessagePack` | Pre-built `MessagePackSerializerOptions` presets (`Unspecified`, `Preserve`, `IgnoreCycles`). |
| `MessagePackSerializerOptionsExtensions` | `ConfigureAqua(ReferenceHandler)` extension method. |
| `MessagePackFormatterFactoryExtensions` | `WithAquaFormatters(ReferenceHandler)` extension method. |
| `AquaFormatterFactory` | Formatter factory for the Aqua types. |

## Learn more

See the [repository README](https://github.com/6bee/aqua-core) and the [`aqua-core` package](https://github.com/6bee/aqua-core/tree/main/src/Aqua) for the core object model.
