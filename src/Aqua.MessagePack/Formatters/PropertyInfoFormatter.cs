// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Formatters;

/// <summary>
/// MessagePack formatter for <see cref="PropertyInfo"/>.
/// </summary>
/// <remarks>
/// Encodes as a fixed-length array <c>[Name, DeclaringType, IsStatic, PropertyType]</c>. A
/// <see langword="null"/> value is written as <c>nil</c>.
/// <para>
/// Obtain instances through the resolver (via <see cref="AquaFormatterFactory"/>); the resolver
/// calls <see cref="Initialize"/> before first use.
/// </para>
/// </remarks>
public sealed partial class PropertyInfoFormatter<TWriteBuffer, TReadBuffer>(ReferenceHandler mode)
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, PropertyInfo?>
{
    private const int FieldCount = 4;

    private readonly ReferenceHandler _mode = mode;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TypeInfo?> _typeFormatter = null!;

    /// <inheritdoc/>
    public void Initialize(MessagePackFormatterResolver resolver)
        => _typeFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TypeInfo?>();

    /// <inheritdoc/>
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, PropertyInfo? value)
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

        void SerializeMembers(ref TWriteBuffer buffer, ref SerializeState state, PropertyInfo value)
        {
            state.Enter();
            buffer.WriteArrayHeader(FieldCount);
            buffer.WriteString(value.Name);
            _typeFormatter.Serialize(ref buffer, ref state, value.DeclaringType);
            buffer.WriteBoolNullable(value.IsStatic);
            _typeFormatter.Serialize(ref buffer, ref state, value.PropertyType);
            state.Exit();
        }
    }

    /// <inheritdoc/>
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref PropertyInfo? value)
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
                value = state.ResolveCircularReference<PropertyInfo>(backReferenceId);
                return;
            }

            state.Enter();
            buffer.ReadArrayHeader(ref state);
            var id = unchecked((uint)buffer.ReadInt32());
            value = new PropertyInfo();
            state.RegisterCircularReference(id, value);
            DeserializeMembers(ref buffer, ref state, value);
            state.Exit();
            return;
        }

        value = new PropertyInfo();
        DeserializeMembers(ref buffer, ref state, value);

        void DeserializeMembers(ref TReadBuffer buffer, ref DeserializeState state, PropertyInfo value)
        {
            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);

            string? name = null;
            if (count > 0)
            {
                name = buffer.ReadString();
            }

            TypeInfo? declaringType = null;
            if (count > 1)
            {
                _typeFormatter.Deserialize(ref buffer, ref state, ref declaringType);
            }

            bool? isStatic = null;
            if (count > 2)
            {
                isStatic = buffer.ReadNullableBoolean();
            }

            TypeInfo? propertyType = null;
            if (count > 3)
            {
                _typeFormatter.Deserialize(ref buffer, ref state, ref propertyType);
            }

            for (var i = FieldCount; i < count; i++)
            {
                buffer.Skip();
            }

            state.Exit();

            value.Name = name;
            value.DeclaringType = declaringType;
            value.IsStatic = isStatic;
            value.PropertyType = propertyType;
        }
    }
}
