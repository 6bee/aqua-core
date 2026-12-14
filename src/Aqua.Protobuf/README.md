# aqua-core-protobuf

Schema-first Google.Protobuf serialization for _Aqua_ types.

This package adds Google.Protobuf support to `aqua-core`. Object graphs are mapped through a recursive, self-describing protobuf value union defined by the checked-in `aqua.proto` schema, so `DynamicObject` and the `Aqua.TypeSystem` metadata types round-trip with configurable reference handling.

## Installation

```powershell
dotnet add package aqua-core-protobuf
```

## Target frameworks

- netstandard2.0
- net10.0
- net11.0

## Usage

Serialize and deserialize a `DynamicObject` (or any Aqua graph):

```C#
var options = new ProtoOptions { ReferenceHandler = ReferenceHandler.Preserve };

byte[] data = AquaProtobufSerializer.Serialize(dynamicObject, options);

DynamicObject copy = AquaProtobufSerializer.Deserialize<DynamicObject>(data, options);
```

For finer-grained control, use a `ProtoContext`:

```C#
var context = new ProtoContext(options);

byte[] data = context.Serialize(dynamicObject);
DynamicObject copy = context.Deserialize<DynamicObject>(data);
IMessage proto = context.ToProto<DynamicObject>(dynamicObject);
```

## Options

`ProtoOptions` controls the mapping:

| Option | Purpose |
| --- | --- |
| `DateTimeEncoding` | `UnixMicroseconds`, `UnixNanoseconds`, or `Auto`. |
| `TimeSpanEncoding` | `Microseconds`, `Nanoseconds`, or `Auto`. |
| `ReferenceHandler` | `Unspecified`, `Preserve`, or `IgnoreCycles` (serialization only). |
| `Resolver` | The `IMapperResolver` used to look up mappers (defaults to the optimized Aqua mappers). |

## Features

- **Schema-first.** A fixed, recursive `Value` oneof union in `aqua.proto` (compiled at build time and shipped with the package) describes every supported shape.
- **Reference and cyclic handling.** `Preserve` writes id-based `Ref` messages; `IgnoreCycles` writes `null` for back-edges. Each structural proto carries a `oneof node { null / value / ref }`.
- **Packed arrays.** One-dimensional fixed-width primitive arrays are packed into a raw little-endian payload.
- **Scalar codec.** Deterministic little-endian scalar encoding with configurable `DateTime` / `TimeSpan` encodings (note: `DateTime` precision drops to microseconds and `Kind` is converted to UTC).
- **Extensible mappers.** Implement `IProtoMapper<T, TProto>` and register it via `MapperResolver.AddMapper(...)` — or supply a custom `IMapperResolver` through `ProtoOptions.Resolver` — to serialize your own types.

## Key types

| Type | Purpose |
| --- | --- |
| `AquaProtobufSerializer` | Top-level `Serialize` / `Deserialize` entry points. |
| `ProtoOptions` | Per-operation options record. |
| `ProtoContext` | Per-operation state for finer-grained control. |
| `IProtoMapper<T>` / `IProtoMapper<T, TProto>` | Mapper contracts for mapping to and from protos. |
| `MapperResolver` / `MapperResolverExtensions` | Mapper registration and lookup. |

## Learn more

See the [repository README](https://github.com/6bee/aqua-core) and the [`aqua-core` package](https://github.com/6bee/aqua-core/tree/main/src/Aqua) for the core object model.
