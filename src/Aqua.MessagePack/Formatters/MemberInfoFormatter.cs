// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Formatters;

using Aqua.TypeExtensions;

/// <summary>
/// MessagePack formatter for <see cref="MemberInfo"/> (discriminated union).
/// </summary>
/// <remarks>
/// Null is encoded as nil. Otherwise encodes as a 2-element array <c>[kind_byte, payload]</c>
/// where <c>kind_byte</c> is a <see cref="MemberKind"/> discriminator and <c>payload</c> is
/// delegated to the matching concrete formatter.
/// <para>
/// Obtain instances through the resolver (via <see cref="AquaFormatterFactory"/>); the resolver
/// calls <see cref="Initialize"/> before first use.
/// </para>
/// </remarks>
public sealed partial class MemberInfoFormatter<TWriteBuffer, TReadBuffer>
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, MemberInfo?>
{
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, PropertyInfo?> _propertyInfoFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, FieldInfo?> _fieldInfoFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, MethodInfo?> _methodInfoFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ConstructorInfo?> _constructorInfoFormatter = null!;

    /// <inheritdoc/>
    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _propertyInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, PropertyInfo?>();
        _fieldInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, FieldInfo?>();
        _methodInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, MethodInfo?>();
        _constructorInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ConstructorInfo?>();
    }

    /// <inheritdoc/>
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, MemberInfo? value)
    {
        switch (value)
        {
            case null:
                buffer.WriteNil();
                return;

            case PropertyInfo propertyInfo:
                state.Enter();
                buffer.WriteArrayHeader(2);
                buffer.WriteByte((byte)MemberKind.Property);
                _propertyInfoFormatter.Serialize(ref buffer, ref state, propertyInfo);
                state.Exit();
                return;

            case FieldInfo fieldInfo:
                state.Enter();
                buffer.WriteArrayHeader(2);
                buffer.WriteByte((byte)MemberKind.Field);
                _fieldInfoFormatter.Serialize(ref buffer, ref state, fieldInfo);
                state.Exit();
                return;

            case MethodInfo methodInfo:
                state.Enter();
                buffer.WriteArrayHeader(2);
                buffer.WriteByte((byte)MemberKind.Method);
                _methodInfoFormatter.Serialize(ref buffer, ref state, methodInfo);
                state.Exit();
                return;

            case ConstructorInfo constructorInfo:
                state.Enter();
                buffer.WriteArrayHeader(2);
                buffer.WriteByte((byte)MemberKind.Constructor);
                _constructorInfoFormatter.Serialize(ref buffer, ref state, constructorInfo);
                state.Exit();
                return;

            default:
                throw new MessagePackSerializationException($"MemberInfo type {value.GetType().GetFriendlyName()} is not supported.");
        }
    }

    /// <inheritdoc/>
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref MemberInfo? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        state.Enter();
        var count = buffer.ReadArrayHeader(ref state);
        if (count < 1)
        {
            throw new MessagePackSerializationException("Expected at least 1 element for MemberInfo discriminator.");
        }

        var kind = (MemberKind)buffer.ReadByte();
        MemberInfo? result = kind switch
        {
            MemberKind.Property => ReadValue(_propertyInfoFormatter, ref buffer, ref state),
            MemberKind.Field => ReadValue(_fieldInfoFormatter, ref buffer, ref state),
            MemberKind.Method => ReadValue(_methodInfoFormatter, ref buffer, ref state),
            MemberKind.Constructor => ReadValue(_constructorInfoFormatter, ref buffer, ref state),
            _ => throw new MessagePackSerializationException($"Unknown MemberInfo kind '{kind}'."),
        };

        for (var i = 2; i < count; i++)
        {
            buffer.Skip();
        }

        state.Exit();

        value = result;

        static T ReadValue<T>(IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> formatter, ref TReadBuffer buffer, ref DeserializeState state)
        {
            T result = default!;
            formatter.Deserialize(ref buffer, ref state, ref result);
            return result;
        }
    }

    private enum MemberKind : byte
    {
        Property = 1,
        Field = 2,
        Method = 3,
        Constructor = 4,
    }
}
