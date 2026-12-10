// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack;

using System.Diagnostics.CodeAnalysis;

/// <summary>
/// A <see cref="MessagePackFormatterFactory"/> that serves the Aqua types with mode-aware
/// formatters.
/// </summary>
/// <remarks>
/// Compose it before <see cref="MessagePackFormatterFactory.Default"/> (via
/// <see cref="MessagePackFormatterFactory.Combine(MessagePackFormatterFactory[])"/>) so Aqua's
/// <c>object</c> formatter (the tagged <see cref="Formatters.AquaValueFormatter{TWriteBuffer, TReadBuffer}"/>)
/// wins over the stock <c>ObjectFallbackFormatterFactory</c>.
/// </remarks>
public sealed class AquaFormatterFactory(ReferenceHandler mode) : MessagePackFormatterFactory
{
    /// <inheritdoc/>
    public override object? CreateFormatter(Type writeBufferType, Type readBufferType, Type valueType)
        => valueType switch
        {
            Type t when t == typeof(object) => CreateLeaf(typeof(Formatters.AquaValueFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(DynamicObject) => Create(typeof(Formatters.DynamicObjectFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(TypeInfo) => Create(typeof(Formatters.TypeInfoFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(MemberInfo) => CreateLeaf(typeof(Formatters.MemberInfoFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(FieldInfo) => Create(typeof(Formatters.FieldInfoFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(PropertyInfo) => Create(typeof(Formatters.PropertyInfoFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(ConstructorInfo) => Create(typeof(Formatters.ConstructorInfoFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(MethodInfo) => Create(typeof(Formatters.MethodInfoFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(PropertySet) => CreateLeaf(typeof(Formatters.PropertySetFormatter<,>), writeBufferType, readBufferType),
            Type t when t == typeof(Property) => CreateLeaf(typeof(Formatters.PropertyFormatter<,>), writeBufferType, readBufferType),
            _ => null,
        };

#if NET9_0_OR_GREATER
    /// <inheritdoc/>
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
        where TWriteBuffer : struct
        where TReadBuffer : struct
        => type switch
        {
            Type t when t == typeof(object) => new Formatters.AquaValueFormatter<TWriteBuffer, TReadBuffer>(),
            Type t when t == typeof(DynamicObject) => new Formatters.DynamicObjectFormatter<TWriteBuffer, TReadBuffer>(mode),
            Type t when t == typeof(TypeInfo) => new Formatters.TypeInfoFormatter<TWriteBuffer, TReadBuffer>(mode),
            Type t when t == typeof(MemberInfo) => new Formatters.MemberInfoFormatter<TWriteBuffer, TReadBuffer>(),
            Type t when t == typeof(FieldInfo) => new Formatters.FieldInfoFormatter<TWriteBuffer, TReadBuffer>(mode),
            Type t when t == typeof(PropertyInfo) => new Formatters.PropertyInfoFormatter<TWriteBuffer, TReadBuffer>(mode),
            Type t when t == typeof(ConstructorInfo) => new Formatters.ConstructorInfoFormatter<TWriteBuffer, TReadBuffer>(mode),
            Type t when t == typeof(MethodInfo) => new Formatters.MethodInfoFormatter<TWriteBuffer, TReadBuffer>(mode),
            Type t when t == typeof(PropertySet) => new Formatters.PropertySetFormatter<TWriteBuffer, TReadBuffer>(),
            Type t when t == typeof(Property) => new Formatters.PropertyFormatter<TWriteBuffer, TReadBuffer>(),
            _ => null,
        };
#endif

    /// <summary>
    /// Closes the open generic formatter type over the runtime buffer types and invokes its
    /// single-argument <see cref="ReferenceHandler"/> constructor.
    /// </summary>
    /// <remarks>
    /// This is the netstandard2.0 path (and the reflection fallback); the net9+ slice constructs
    /// formatters directly in the generic <c>CreateFormatter</c> override.
    /// </remarks>
#if NET9_0_OR_GREATER
    [RequiresDynamicCode("Closes the open generic formatter over the runtime buffer types via reflection.")]
#endif
    private object? Create(Type openGenericFormatterType, Type writeBufferType, Type readBufferType)
    {
        var formatterType = openGenericFormatterType.MakeGenericType(writeBufferType, readBufferType);
        return formatterType
            .GetConstructor([typeof(ReferenceHandler)])!
            .Invoke([mode]);
    }

    /// <summary>
    /// Closes the open generic formatter type over the runtime buffer types and invokes its
    /// parameterless constructor (leaf formatters carry no reference-handling mode).
    /// </summary>
#if NET9_0_OR_GREATER
    [RequiresDynamicCode("Closes the open generic formatter over the runtime buffer types via reflection.")]
#endif
    private static object? CreateLeaf(Type openGenericFormatterType, Type writeBufferType, Type readBufferType)
    {
        var formatterType = openGenericFormatterType.MakeGenericType(writeBufferType, readBufferType);
        return formatterType
            .GetConstructor(Type.EmptyTypes)!
            .Invoke([]);
    }
}
