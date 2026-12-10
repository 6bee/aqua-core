// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Formatters;

/// <summary>
/// MessagePack formatter for <see cref="Property"/>.
/// </summary>
/// <remarks>
/// Encodes as a fixed-length array <c>[Name, Value]</c>, where <c>Value</c> is written via the
/// Aqua leaf-value union (see <see cref="AquaValueFormatter{TWriteBuffer, TReadBuffer}"/>).
/// <para>
/// Obtain instances through the resolver (via <see cref="AquaFormatterFactory"/>); the resolver
/// calls <see cref="Initialize"/> before first use.
/// </para>
/// </remarks>
public sealed partial class PropertyFormatter<TWriteBuffer, TReadBuffer>
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, Property?>
{
    private const int FieldCount = 2;

    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, object?> _valueFormatter = null!;

    /// <inheritdoc/>
    public void Initialize(MessagePackFormatterResolver resolver)
        => _valueFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, object?>();

    /// <inheritdoc/>
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, Property? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        state.Enter();
        buffer.WriteArrayHeader(FieldCount);
        buffer.WriteString(value.Name);
        _valueFormatter.Serialize(ref buffer, ref state, value.Value);
        state.Exit();
    }

    /// <inheritdoc/>
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref Property? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        state.Enter();
        var count = buffer.ReadArrayHeader(ref state);

        string? name = null;
        if (count > 0)
        {
            name = buffer.ReadString();
        }

        object? propertyValue = null;
        if (count > 1)
        {
            _valueFormatter.Deserialize(ref buffer, ref state, ref propertyValue);
        }

        for (var i = FieldCount; i < count; i++)
        {
            buffer.Skip();
        }

        state.Exit();

        value = new Property(name!, propertyValue);
    }
}
