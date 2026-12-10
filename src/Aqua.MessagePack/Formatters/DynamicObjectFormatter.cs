// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Formatters;

/// <summary>
/// MessagePack formatter for <see cref="DynamicObject"/>.
/// </summary>
/// <remarks>
/// Encodes as a fixed-length array <c>[Type, Properties]</c>. A <see langword="null"/>
/// <see cref="DynamicObject.Properties"/> (i.e. <see cref="DynamicObject.IsNull"/>) is preserved
/// by writing <c>nil</c> for the properties slot.
/// <para>
/// Obtain instances through the resolver (via <see cref="AquaFormatterFactory"/>); the resolver
/// calls <see cref="Initialize"/> before first use.
/// </para>
/// </remarks>
public sealed partial class DynamicObjectFormatter<TWriteBuffer, TReadBuffer>(ReferenceHandler mode)
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, DynamicObject?>
{
    private const int FieldCount = 2;

    private readonly ReferenceHandler _mode = mode;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TypeInfo?> _typeFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, PropertySet?> _propertiesFormatter = null!;

    /// <inheritdoc/>
    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _typeFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TypeInfo?>();
        _propertiesFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, PropertySet?>();
    }

    /// <inheritdoc/>
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, DynamicObject? value)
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

        void SerializeMembers(ref TWriteBuffer buffer, ref SerializeState state, DynamicObject value)
        {
            state.Enter();
            buffer.WriteArrayHeader(FieldCount);
            _typeFormatter.Serialize(ref buffer, ref state, value.Type);
            _propertiesFormatter.Serialize(ref buffer, ref state, value.Properties);
            state.Exit();
        }
    }

    /// <inheritdoc/>
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref DynamicObject? value)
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
                value = state.ResolveCircularReference<DynamicObject>(backReferenceId);
                return;
            }

            state.Enter();
            buffer.ReadArrayHeader(ref state);
            var id = unchecked((uint)buffer.ReadInt32());
            value = new DynamicObject();
            state.RegisterCircularReference(id, value);
            DeserializeMembers(ref buffer, ref state, value);
            state.Exit();
            return;
        }

        value = new DynamicObject();
        DeserializeMembers(ref buffer, ref state, value);

        void DeserializeMembers(ref TReadBuffer buffer, ref DeserializeState state, DynamicObject value)
        {
            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);

            TypeInfo? type = null;
            if (count > 0)
            {
                _typeFormatter.Deserialize(ref buffer, ref state, ref type);
            }

            PropertySet? properties = null;
            if (count > 1)
            {
                _propertiesFormatter.Deserialize(ref buffer, ref state, ref properties);
            }

            for (var i = FieldCount; i < count; i++)
            {
                buffer.Skip();
            }

            state.Exit();

            value.Type = type;
            value.Properties = properties;
        }
    }
}
