// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Formatters;

/// <summary>
/// MessagePack formatter for <see cref="TypeInfo"/>.
/// </summary>
/// <remarks>
/// Encodes the native <see cref="TypeInfo"/> graph as a fixed-length array:
/// <c>[Name, Namespace, DeclaringType, GenericArguments, IsAnonymousType, IsGenericType, Properties]</c>.
/// A <see langword="null"/> <see cref="TypeInfo"/> is written as MessagePack <c>nil</c>.
/// <para>
/// Obtain instances through the resolver (via <see cref="AquaFormatterFactory"/>); the resolver
/// calls <see cref="Initialize"/> before first use.
/// </para>
/// </remarks>
public sealed partial class TypeInfoFormatter<TWriteBuffer, TReadBuffer>(ReferenceHandler mode)
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, TypeInfo?>
{
    private const int FieldCount = 7;

    private readonly ReferenceHandler _mode = mode;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TypeInfo?> _typeFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, PropertyInfo?> _propertyInfoFormatter = null!;

    /// <inheritdoc/>
    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _typeFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TypeInfo?>();
        _propertyInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, PropertyInfo?>();
    }

    /// <inheritdoc/>
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, TypeInfo? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        if (_mode is ReferenceHandler.Preserve)
        {
            if (state.TrackCircularReference(value, out var id))
            {
                SourceGeneratorHelper.WriteCircularReferenceBackReference(ref buffer, id);
                return;
            }

            state.Enter();
            buffer.WriteArrayHeader(2);
            buffer.WriteInt32(unchecked((int)id));
            SerializeMembers(ref buffer, ref state, value);
            state.Exit();
            return;
        }

        if (_mode is ReferenceHandler.IgnoreCycles)
        {
            using var scope = PathReferenceTracker.Enter(value, out var isBackEdge);
            if (isBackEdge)
            {
                buffer.WriteNil();
            }
            else
            {
                SerializeMembers(ref buffer, ref state, value);
            }

            return;
        }

        SerializeMembers(ref buffer, ref state, value);

        void SerializeMembers(ref TWriteBuffer buffer, ref SerializeState state, TypeInfo value)
        {
            state.Enter();
            buffer.WriteArrayHeader(FieldCount);
            buffer.WriteString(value.Name);
            buffer.WriteString(value.Namespace);
            _typeFormatter.Serialize(ref buffer, ref state, value.DeclaringType);
            WriteTypeInfoList(ref buffer, ref state, value.GenericArguments);
            buffer.WriteBoolean(value.IsAnonymousType);
            buffer.WriteBoolean(value.IsGenericType);
            WritePropertyInfoList(ref buffer, ref state, value.Properties);
            state.Exit();
        }

        void WriteTypeInfoList(ref TWriteBuffer buffer, ref SerializeState state, List<TypeInfo>? list)
        {
            if (list is null)
            {
                buffer.WriteNil();
                return;
            }

            state.Enter();
            buffer.WriteArrayHeader(list.Count);
            foreach (var item in list)
            {
                _typeFormatter.Serialize(ref buffer, ref state, item);
            }

            state.Exit();
        }

        void WritePropertyInfoList(ref TWriteBuffer buffer, ref SerializeState state, List<PropertyInfo>? list)
        {
            if (list is null)
            {
                buffer.WriteNil();
                return;
            }

            state.Enter();
            buffer.WriteArrayHeader(list.Count);
            foreach (var item in list)
            {
                _propertyInfoFormatter.Serialize(ref buffer, ref state, item);
            }

            state.Exit();
        }
    }

    /// <inheritdoc/>
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref TypeInfo? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        if (_mode is ReferenceHandler.Preserve)
        {
            if (SourceGeneratorHelper.TryReadCircularReferenceBackReference(ref buffer, out var backReferenceId))
            {
                value = state.ResolveCircularReference<TypeInfo>(backReferenceId);
                return;
            }

            state.Enter();
            buffer.ReadArrayHeader(ref state);
            var id = unchecked((uint)buffer.ReadInt32());
            value = new TypeInfo();
            state.RegisterCircularReference(id, value);
            DeserializeMembers(ref buffer, ref state, value);
            state.Exit();
            return;
        }

        value = new TypeInfo();
        DeserializeMembers(ref buffer, ref state, value);

        void DeserializeMembers(ref TReadBuffer buffer, ref DeserializeState state, TypeInfo value)
        {
            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);

            string? name = null;
            if (count > 0)
            {
                name = buffer.ReadString();
            }

            string? ns = null;
            if (count > 1)
            {
                ns = buffer.ReadString();
            }

            TypeInfo? declaringType = null;
            if (count > 2)
            {
                _typeFormatter.Deserialize(ref buffer, ref state, ref declaringType);
            }

            List<TypeInfo>? genericArguments = null;
            if (count > 3)
            {
                genericArguments = ReadTypeInfoList(ref buffer, ref state);
            }

            bool isAnonymousType = false;
            if (count > 4)
            {
                isAnonymousType = buffer.ReadBoolean();
            }

            bool isGenericType = false;
            if (count > 5)
            {
                isGenericType = buffer.ReadBoolean();
            }

            List<PropertyInfo>? properties = null;
            if (count > 6)
            {
                properties = ReadPropertyInfoList(ref buffer, ref state);
            }

            for (var i = FieldCount; i < count; i++)
            {
                buffer.Skip();
            }

            state.Exit();

            value.Name = name;
            value.Namespace = ns;
            value.DeclaringType = declaringType;
            value.GenericArguments = genericArguments;
            value.IsAnonymousType = isAnonymousType;
            value.IsGenericType = isGenericType;
            value.Properties = properties;
        }

        List<TypeInfo>? ReadTypeInfoList(ref TReadBuffer buffer, ref DeserializeState state)
        {
            if (buffer.TryReadNil())
            {
                return null;
            }

            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);
            var list = new List<TypeInfo>(count);
            for (var i = 0; i < count; i++)
            {
                TypeInfo? item = null;
                _typeFormatter.Deserialize(ref buffer, ref state, ref item);
                if (item is not null)
                {
                    list.Add(item);
                }
            }

            state.Exit();

            return list;
        }

        List<PropertyInfo>? ReadPropertyInfoList(ref TReadBuffer buffer, ref DeserializeState state)
        {
            if (buffer.TryReadNil())
            {
                return null;
            }

            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);
            var list = new List<PropertyInfo>(count);
            for (var i = 0; i < count; i++)
            {
                PropertyInfo? item = null;
                _propertyInfoFormatter.Deserialize(ref buffer, ref state, ref item);
                if (item is not null)
                {
                    list.Add(item);
                }
            }

            state.Exit();

            return list;
        }
    }
}
