// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack;

using System.ComponentModel;

/// <summary>
/// Extension methods for configuring <see cref="MessagePackSerializerOptions"/> with Aqua's formatters.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class MessagePackSerializerOptionsExtensions
{
    extension(MessagePackSerializerOptions options)
    {
        /// <summary>
        /// Returns a copy of <paramref name="options"/> configured to serialize Aqua types with mode-aware
        /// formatters, preserving the options' per-call settings and resolver settings.
        /// </summary>
        /// <remarks>
        /// The resulting options serve Aqua types through a mode-specific <see cref="AquaFormatterFactory"/>
        /// composed before the base chain of <paramref name="options"/>, so Aqua's <c>object</c>
        /// formatter (the tagged <c>AquaValueFormatter</c>) wins over the stock <c>ObjectFallbackFormatterFactory</c>
        /// while the base chain's formatters (for example the faster <c>DotNetOptimized</c> formats) keep
        /// serving every other type. Because MessagePack v4 resolvers are sealed and do not expose their
        /// factory chain, <paramref name="options"/> must be based on one of the built-in presets
        /// (<see cref="MessagePackSerializerOptions.Default"/>, <see cref="MessagePackSerializerOptions.DefaultAot"/>,
        /// <see cref="MessagePackSerializerOptions.DotNetOptimized"/>, <see cref="MessagePackSerializerOptions.DotNetOptimizedAot"/>),
        /// recognized by its <c>Resolver</c> instance; <c>with</c> copies of these presets are supported.
        /// The options act as a template for the per-call settings (<c>MaxDepth</c>, <c>MessageProcessor</c>,
        /// <c>MaxBufferedMessageSize</c>) and the resolver settings (<c>HashFloodingResistant</c>,
        /// <c>ThrowOnLegacyFormatter</c>, <c>ValidateRequiredMembers</c>, <c>ValidateNullableAnnotations</c>),
        /// which are preserved.
        /// To compose Aqua's formatters on a custom base chain, use
        /// <see cref="MessagePackFormatterFactoryExtensions.WithAquaFormatters(MessagePackFormatterFactory, ReferenceHandler)"/>
        /// and construct the options from the composed factory.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="options"/> or its <c>Resolver</c> is null.</exception>
        /// <exception cref="NotSupportedException"><paramref name="options"/> is not based on one of the built-in presets.</exception>
        public MessagePackSerializerOptions ConfigureAqua(ReferenceHandler mode)
        {
            options.AssertNotNull();
            var resolver = options.Resolver.CheckNotNull();

            var baseFactory =
                ReferenceEquals(resolver, MessagePackSerializerOptions.Default.Resolver) ? MessagePackFormatterFactory.Default :
                ReferenceEquals(resolver, MessagePackSerializerOptions.DefaultAot.Resolver) ? MessagePackFormatterFactory.DefaultAot :
                ReferenceEquals(resolver, MessagePackSerializerOptions.DotNetOptimized.Resolver) ? MessagePackFormatterFactory.DotNetOptimized :
                ReferenceEquals(resolver, MessagePackSerializerOptions.DotNetOptimizedAot.Resolver) ? MessagePackFormatterFactory.DotNetOptimizedAot :
                throw new NotSupportedException(
                    $"{nameof(ConfigureAqua)} only supports options based on the built-in presets " +
                    $"({nameof(MessagePackSerializerOptions.Default)}, {nameof(MessagePackSerializerOptions.DefaultAot)}, " +
                    $"{nameof(MessagePackSerializerOptions.DotNetOptimized)}, {nameof(MessagePackSerializerOptions.DotNetOptimizedAot)}), " +
                    "because MessagePack v4 resolvers do not expose their factory chain. " +
                    $"To compose Aqua's formatters on a custom chain, use {nameof(MessagePackFormatterFactoryExtensions.WithAquaFormatters)} " +
                    "and construct the options from the composed factory.");

            var aquaResolver = new MessagePackFormatterResolver(baseFactory.WithAquaFormatters(mode))
            {
                HashFloodingResistant = resolver.HashFloodingResistant,
                ThrowOnLegacyFormatter = resolver.ThrowOnLegacyFormatter,
                ValidateRequiredMembers = resolver.ValidateRequiredMembers,
                ValidateNullableAnnotations = resolver.ValidateNullableAnnotations,
            };

            return options with { Resolver = aquaResolver };
        }
    }
}
