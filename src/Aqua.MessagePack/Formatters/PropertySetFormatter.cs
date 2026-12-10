// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Formatters;

/// <summary>
/// MessagePack formatter for <see cref="PropertySet"/>.
/// </summary>
/// <remarks>
/// Encodes as a MessagePack array of <see cref="Property"/> values. A <see langword="null"/>
/// property set is written as <c>nil</c>.
/// <para>
/// Obtain instances through the resolver (via <see cref="AquaFormatterFactory"/>); the resolver
/// calls <see cref="Initialize"/> before first use.
/// </para>
/// </remarks>
public sealed partial class PropertySetFormatter<TWriteBuffer, TReadBuffer>
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, PropertySet?>
{
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, Property?> _propertyFormatter = null!;

    /// <inheritdoc/>
    public void Initialize(MessagePackFormatterResolver resolver)
        => _propertyFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Property?>();

    /// <inheritdoc/>
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, PropertySet? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        state.Enter();
        buffer.WriteArrayHeader(value.Count);
        foreach (var property in value)
        {
            _propertyFormatter.Serialize(ref buffer, ref state, property);
        }

        state.Exit();
    }

    /// <inheritdoc/>
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref PropertySet? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        state.Enter();
        var count = buffer.ReadArrayHeader(ref state);

        var properties = new List<Property>(count);
        for (var i = 0; i < count; i++)
        {
            Property? property = null;
            _propertyFormatter.Deserialize(ref buffer, ref state, ref property);
            if (property is not null)
            {
                properties.Add(property);
            }
        }

        state.Exit();

        value = [.. properties];
    }
}
