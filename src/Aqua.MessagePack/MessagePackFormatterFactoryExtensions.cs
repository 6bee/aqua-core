// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack;

using System.Collections.Concurrent;

/// <summary>
/// Extension methods for composing <see cref="MessagePackFormatterFactory"/> chains with Aqua's formatters.
/// </summary>
public static class MessagePackFormatterFactoryExtensions
{
    private static readonly ConcurrentDictionary<(MessagePackFormatterFactory Factory, ReferenceHandler Mode), MessagePackFormatterFactory> _cache = new();

    /// <summary>
    /// Composes a chain that serves Aqua types with mode-aware formatters, falling back to <paramref name="factory"/>.
    /// </summary>
    /// <remarks>
    /// Aqua's <see cref="AquaFormatterFactory"/> is placed before <paramref name="factory"/>, so Aqua's
    /// <c>object</c> formatter (the tagged <c>AquaValueFormatter</c>) wins over the stock
    /// <c>ObjectFallbackFormatterFactory</c>. The result is cached per (factory, <see cref="ReferenceHandler"/>)
    /// pair, so repeated calls with the same arguments return the same instance.
    /// </remarks>
    public static MessagePackFormatterFactory WithAquaFormatters(this MessagePackFormatterFactory factory, ReferenceHandler mode)
    {
        factory.AssertNotNull();
        return _cache.GetOrAdd((factory, mode), static pair =>
            MessagePackFormatterFactory.Combine(new AquaFormatterFactory(pair.Mode), pair.Factory));
    }
}
