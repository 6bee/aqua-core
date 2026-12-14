# aqua-core

Transform any object graph into a dynamic, composed, dictionary-like structure that holds serializable values and type information.

`aqua-core` is the base package. It provides the dynamic object model, the bidirectional object mapper, the serializable type-system metadata types, and built-in support for _System.Text.Json_.

## Installation

```powershell
dotnet add package aqua-core
```

## Target frameworks

- netstandard2.0
- netstandard2.1
- net10.0
- net11.0

## Usage

Map an object graph into a `DynamicObject` and back to its original type:

```C#
Blog blog = new Blog
{
    Title = ".NET Blog",
    Description = "A first-hand look from the .NET engineering teams",
    Posts =
    [
        new Post { Title = "Announcing .NET Core 1.0", Date = new DateTime(2016, 6, 27), Author = "rlander" }
    ]
};

DynamicObject dynamicObject = new DynamicObjectMapper().MapObject(blog);

Blog restoredBlog = new DynamicObjectMapper().Map<Blog>(dynamicObject);
```

Because the original type is embedded as `TypeInfo`, you can also map back without specifying the target type:

```C#
object restored = new DynamicObjectMapper().Map(dynamicObject);
```

## Key types

| Type | Purpose |
| --- | --- |
| `Aqua.Dynamic.DynamicObject` | Composed, dictionary-like node holding a `Type` and a `PropertySet`; usable as C# `dynamic`. |
| `Aqua.Dynamic.DynamicObjectMapper` | Bidirectional mapping between object graphs and `DynamicObject`s. |
| `Aqua.Dynamic.Property` / `Aqua.Dynamic.PropertySet` | A single name/value pair, and an ordered set of them. |
| `Aqua.TypeSystem.TypeInfo` | Serializable stand-in for `System.Type`. |
| `Aqua.TypeSystem.PropertyInfo` / `FieldInfo` / `MethodInfo` / `ConstructorInfo` | Serializable member metadata. |

## Features

- **Bidirectional mapping** with cyclic-reference handling between object graphs and `DynamicObject`s.
- **Runtime type resolution and emission.** `TypeResolver` resolves a `TypeInfo` to a `Type` by name across loaded assemblies and, as a last resort, `TypeEmitter` emits the type at runtime — so even sender-side DTOs and anonymous types can be reconstructed.
- **Known types registry.** `Aqua.KnownTypesRegistry` restricts deserialization to a finite set of types and shortens serialized type names to aliases (`string`, `uuid`, `int32`, `dynamic`, ...).
- **Opt-in type safety.** `TypeSafety.AllowList(...)` / `TypeSafety.AllowAny` guard against insecure deserialization (OWASP A8 / CWE-502).
- **System.Text.Json support.** `JsonSerializerOptions.ConfigureAqua()` wires up all converters and a reference handler for _System.Text.Json_.

## Serialization support

The main package ships converters and attributes for _System.Text.Json_ (via `ConfigureAqua`), _XmlSerializer_, _DataContractSerializer_, _NetDataContractSerializer_, and _BinaryFormatter_ (.NET Framework only). Additional formats are available as separate packages:

- `aqua-core-newtonsoft-json` — Json.NET
- `aqua-core-messagepack` — MessagePack
- `aqua-core-protobuf` — Google.Protobuf

## Learn more

See the [repository README](https://github.com/6bee/aqua-core) for the full overview, samples, and CI status.
