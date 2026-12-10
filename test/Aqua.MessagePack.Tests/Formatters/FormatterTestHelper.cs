// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Tests.Formatters;

internal static class FormatterTestHelper
{
    public static MessagePackSerializerOptions Options(ReferenceHandler referenceHandler = ReferenceHandler.Unspecified)
        => referenceHandler switch
        {
            ReferenceHandler.Preserve => AquaMessagePack.Preserve,
            ReferenceHandler.IgnoreCycles => AquaMessagePack.IgnoreCycles,
            _ => AquaMessagePack.Unspecified,
        };

    public static byte[] Encode<T>(T value, MessagePackSerializerOptions options = null)
        => MessagePackSerializer.Serialize(value, options ?? Options());

    public static T Decode<T>(ReadOnlySpan<byte> buffer, MessagePackSerializerOptions options = null)
        => MessagePackSerializer.Deserialize<T>(buffer, options ?? Options());

    public static T RoundTrip<T>(T value, MessagePackSerializerOptions options = null)
        => Decode<T>(Encode(value, options), options);
}
