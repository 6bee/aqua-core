// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack;

/// <summary>
/// Pre-built <see cref="MessagePackSerializerOptions"/> for serializing Aqua types, one per
/// <see cref="ReferenceHandler"/> mode.
/// </summary>
/// <remarks>
/// Each preset is constructed once (the resolver owns the formatter cache, so options must be
/// reused) from <see cref="MessagePackSerializerOptions.Default"/> via
/// <see cref="MessagePackSerializerOptionsExtensions.ConfigureAqua(MessagePackSerializerOptions, ReferenceHandler)"/>.
/// </remarks>
public static class AquaMessagePack
{
    /// <summary>Options for <see cref="ReferenceHandler.Unspecified"/> (no reference tracking).</summary>
    public static MessagePackSerializerOptions Unspecified { get; } = Create(ReferenceHandler.Unspecified);

    /// <summary>Options for <see cref="ReferenceHandler.Preserve"/> (native circular-reference format).</summary>
    public static MessagePackSerializerOptions Preserve { get; } = Create(ReferenceHandler.Preserve);

    /// <summary>
    /// Options for <see cref="ReferenceHandler.IgnoreCycles"/> (path-based back-edge suppression).
    /// The ancestor-chain tracker is installed transparently per operation by the formatters, so
    /// the standard <see cref="MessagePackSerializer"/> entry points can be used directly.
    /// </summary>
    public static MessagePackSerializerOptions IgnoreCycles { get; } = Create(ReferenceHandler.IgnoreCycles);

    private static MessagePackSerializerOptions Create(ReferenceHandler mode)
        => MessagePackSerializerOptions.Default.ConfigureAqua(mode);
}
