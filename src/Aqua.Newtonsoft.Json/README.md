# aqua-core-newtonsoft-json

Json.NET (Newtonsoft.Json) serialization for _Aqua_ types.

This package adds Json.NET support to `aqua-core`, so `DynamicObject` and the `Aqua.TypeSystem` metadata types round-trip through `JsonConvert` with reference handling and known-type aliases.

## Installation

```powershell
dotnet add package aqua-core-newtonsoft-json
```

## Target frameworks

- netstandard2.0
- net10.0
- net11.0

## Usage

Configure `JsonSerializerSettings` for Aqua types, then serialize and deserialize:

```C#
var settings = new JsonSerializerSettings { Formatting = Formatting.Indented }.ConfigureAqua();

string json = JsonConvert.SerializeObject(dynamicObject, settings);

DynamicObject copy = JsonConvert.DeserializeObject<DynamicObject>(json, settings);
```

To use a custom known-types registry (for custom short type keys), provide it to `ConfigureAqua`:

```C#
var registry = KnownTypesRegistry.Default;
registry.TryRegister<MyDto>("mydto");

var settings = new JsonSerializerSettings().ConfigureAqua(registry);
```

Or build a dedicated settings object that exposes the registry:

```C#
JsonSerializerSettings settings = new JsonSerializerSettings().CreateAquaConfiguration();
```

## Features

- **Reference and cyclic handling.** Aqua types are serialized with `IsReference = true` and `ReferenceLoopHandling.Serialize`, so circular graphs round-trip using Json.NET's `$id` / `$ref` tokens.
- **Known-type aliases.** `KnownTypesRegistry` replaces full type names with short keys on the wire (e.g. `string`, `uuid`, `int32`, `dynamic`, `typeinfo`).
- **`TypeNameHandling.None`.** Json.NET's built-in `$type` is disabled; Aqua writes its own `$type` token (a known-type key or a `FullName, Assembly` pair).

## Key types

| Type | Purpose |
| --- | --- |
| `JsonNetSerializerSettingsExtensions` | `ConfigureAqua` / `CreateAquaConfiguration` extension methods for `JsonSerializerSettings`. |
| `AquaJsonSerializerSettings` | `JsonSerializerSettings` subclass exposing the configured `KnownTypesRegistry`. |
| `AquaContractResolver` | Contract resolver that assigns the Aqua converters and reference handling. |
| `DynamicObjectConverter` / `TypeInfoConverter` | Json.NET converters for the core Aqua types. |

## Learn more

See the [repository README](https://github.com/6bee/aqua-core) and the [`aqua-core` package](https://github.com/6bee/aqua-core/tree/main/src/Aqua) for the core object model.
