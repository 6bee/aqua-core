# aqua-core

[![GitHub license][lic-badge]][lic-link]
[![Github Workflow][pub-badge]][pub-link]

| branch | CI Build                                       | Codecov.io         | Codacy                  | CodeFactor             |
| ---    | ---                                            | ---                | ---                     | ---                    |
| `main` | [![Github CI-Build Status][ci-badge]][ci-link] | [![codecov][5]][6] | [![Codacy Badge][7]][8] | [![CodeFactor][9]][10] |

| package                     | nuget                    | myget                          |
| ---                         | ---                      | ---                            |
| `aqua-core`                 | [![NuGet Badge][13]][14] | [![MyGet Pre Release][15]][16] |
| `aqua-core-newtonsoft-json` | [![NuGet Badge][17]][18] | [![MyGet Pre Release][19]][20] |
| `aqua-core-messagepack`     | [![NuGet Badge][21]][22] | [![MyGet Pre Release][23]][24] |
| `aqua-core-protobuf`        | [![NuGet Badge][25]][26] | [![MyGet Pre Release][27]][28] |

## Overview

> „Be water, my friend“ – Bruce Lee

Transform any object graph into a dynamic, _composed, dictionary-like_ structure, holding serializable values and type information.

Aqua-core provides a number of serializable classes:

- `Aqua.Dynamic.DynamicObject`
- `Aqua.Dynamic.Property`
- `Aqua.Dynamic.PropertySet`
- `Aqua.TypeSystem.TypeInfo`
- `Aqua.TypeSystem.FieldInfo`
- `Aqua.TypeSystem.PropertyInfo`
- `Aqua.TypeSystem.MethodInfo`
- `Aqua.TypeSystem.ConstructorInfo`

Any object graph may be translated into a `DynamicObject` structure and back to its original type using `DynamicObjectMapper`. Since the original type is embedded as `TypeInfo`, it can even be resolved — or emitted at runtime — on a machine that does not load it yet.

### Target frameworks

- netstandard2.0
- netstandard2.1
- net10.0
- net11.0

### Serialization support

Serialization support for _System.Text.Json_ (via `JsonSerializerOptions.ConfigureAqua()`), _XmlSerializer_, _DataContractSerializer_, _NetDataContractSerializer_ and _BinaryFormatter_ (.NET Framework only) is included in the main package. Support for _Newtonsoft.Json_, _MessagePack_ and _Google.Protobuf_ can be added via the corresponding dedicated packages:

| package                     | project readme                                                           |
| ---                         | ---                                                                      |
| `aqua-core`                 | [src/Aqua/README.md](src/Aqua/README.md)                                 |
| `aqua-core-newtonsoft-json` | [src/Aqua.Newtonsoft.Json/README.md](src/Aqua.Newtonsoft.Json/README.md) |
| `aqua-core-messagepack`     | [src/Aqua.MessagePack/README.md](src/Aqua.MessagePack/README.md)         |
| `aqua-core-protobuf`        | [src/Aqua.Protobuf/README.md](src/Aqua.Protobuf/README.md)               |

### Key features

- Bidirectional object graph mapping with cyclic reference handling
- Runtime type resolution and emission (`TypeResolver`, `TypeEmitter`)
- Known types registry for short type keys and restricted deserialization (`KnownTypesRegistry`)
- Opt-in deserialization type safety (`TypeSafety.AllowList`)

## Sample

Mapping an object graph into a `DynamicObject` and then back to its original type

```C#
Blog blog = new Blog
{
    Title = ".NET Blog",
    Description = "A first-hand look from the .NET engineering teams",
    Posts = new[]
    {
        new Post
        {
            Title = "Announcing .NET Core 1.0",
            Date = new DateTime(2016, 6, 27),
            Author = "rlander",
            Text =
                """
                We are excited to announce the release of .NET Core 1.0, ASP.NET Core 1.0 and
                Entity Framework Core 1.0, available on Windows, OS X and Linux!
                .NET Core is a cross-platform, open source, and modular .NET platform [...]
                """,
        },
        new Post
        {
            Title = "Happy 15th Birthday .NET!",
            Date = new DateTime(2017, 2, 13),
            Author = "bmassi",
            Text = "Today marks the 15th anniversary since .NET debuted to the world [...]",
        }
    }
}

DynamicObject dynamicObject = new DynamicObjectMapper().MapObject(blog);

Blog restoredBlog = new DynamicObjectMapper().Map(dynamicObject) as Blog;
```

[5]: https://codecov.io/gh/6bee/aqua-core/branch/main/graph/badge.svg
[6]: https://codecov.io/gh/6bee/aqua-core

[7]: https://app.codacy.com/project/badge/Grade/b6c426b5f19140d8a793f06d73984005
[8]: https://app.codacy.com/gh/6bee/aqua-core/dashboard

[9]: https://www.codefactor.io/repository/github/6bee/aqua-core/badge
[10]: https://www.codefactor.io/repository/github/6bee/aqua-core

[13]: https://img.shields.io/nuget/v/aqua-core.svg
[14]: https://www.nuget.org/packages/aqua-core
[15]: https://img.shields.io/myget/aqua/vpre/aqua-core.svg?label=myget
[16]: https://www.myget.org/feed/aqua/package/nuget/aqua-core

[17]: https://img.shields.io/nuget/v/aqua-core-newtonsoft-json.svg
[18]: https://www.nuget.org/packages/aqua-core-newtonsoft-json
[19]: https://img.shields.io/myget/aqua/vpre/aqua-core-newtonsoft-json.svg?label=myget
[20]: https://www.myget.org/feed/aqua/package/nuget/aqua-core-newtonsoft-json

[21]: https://img.shields.io/nuget/v/aqua-core-messagepack.svg
[22]: https://www.nuget.org/packages/aqua-core-messagepack
[23]: https://img.shields.io/myget/aqua/vpre/aqua-core-messagepack.svg?label=myget
[24]: https://www.myget.org/feed/aqua/package/nuget/aqua-core-messagepack

[25]: https://img.shields.io/nuget/v/aqua-core-protobuf.svg
[26]: https://www.nuget.org/packages/aqua-core-protobuf
[27]: https://img.shields.io/myget/aqua/vpre/aqua-core-protobuf.svg?label=myget
[28]: https://www.myget.org/feed/aqua/package/nuget/aqua-core-protobuf

[lic-badge]: https://img.shields.io/github/license/6bee/aqua-core.svg
[lic-link]: https://github.com/6bee/aqua-core/blob/main/license.txt

[ci-badge]: https://github.com/6bee/aqua-core/actions/workflows/ci-tests.yml/badge.svg
[ci-link]: https://github.com/6bee/aqua-core/actions/workflows/ci-tests.yml

[pub-badge]: https://github.com/6bee/aqua-core/actions/workflows/publish.yml/badge.svg
[pub-link]: https://github.com/6bee/aqua-core/actions/workflows/publish.yml
