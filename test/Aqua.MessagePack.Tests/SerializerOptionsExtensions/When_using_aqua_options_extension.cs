// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Tests.SerializerOptionsExtensions;

using Aqua.Dynamic;

public class When_using_aqua_options_extension
{
    [Fact]
    public void Preserve_should_restore_circular_reference_when_applied_to_default()
    {
        dynamic obj0 = new DynamicObject();
        dynamic obj1 = new DynamicObject();
        obj0.Next = obj1;
        obj1.Next = obj0;

        var options = MessagePackSerializerOptions.Default.ConfigureAqua(ReferenceHandler.Preserve);

        var data = MessagePackSerializer.Serialize((DynamicObject)obj0, options);
        var result = MessagePackSerializer.Deserialize<DynamicObject>(data, options);

        result.Get<DynamicObject>("Next").Get<DynamicObject>("Next").ShouldBeSameAs(result);
    }

    [Fact]
    public void The_per_call_settings_of_the_template_should_be_preserved()
    {
        var options = (MessagePackSerializerOptions.Default with { MaxDepth = 50 })
            .ConfigureAqua(ReferenceHandler.Unspecified);

        options.MaxDepth.ShouldBe(50);
    }

    [Fact]
    public void The_resolver_settings_of_the_template_should_be_preserved()
    {
        var template = MessagePackSerializerOptions.Default with { MaxDepth = 50 };

        var options = template.ConfigureAqua(ReferenceHandler.Unspecified);

        options.Resolver.HashFloodingResistant.ShouldBe(template.Resolver.HashFloodingResistant);
        options.Resolver.ThrowOnLegacyFormatter.ShouldBe(template.Resolver.ThrowOnLegacyFormatter);
        options.Resolver.ValidateRequiredMembers.ShouldBe(template.Resolver.ValidateRequiredMembers);
        options.Resolver.ValidateNullableAnnotations.ShouldBe(template.Resolver.ValidateNullableAnnotations);
        options.Resolver.ShouldNotBeSameAs(template.Resolver);
    }

    [Fact]
    public void DotNetOptimized_should_keep_its_base_factory()
    {
        var id = Guid.NewGuid();

        var options = MessagePackSerializerOptions.DotNetOptimized
            .ConfigureAqua(ReferenceHandler.Unspecified);

        var data = MessagePackSerializer.Serialize(id, options);

        // the receiver's DotNetOptimized chain writes Guid as a 16-byte bin8; the Default chain would write it as a str8
        data[0].ShouldBe((byte)0xC4);
    }

    [Fact]
    public void A_with_copy_of_a_preset_should_keep_the_preset_chain()
    {
        var options = (MessagePackSerializerOptions.DotNetOptimized with { MaxDepth = 100 })
            .ConfigureAqua(ReferenceHandler.Unspecified);

        options.MaxDepth.ShouldBe(100);

        // the with copy still carries the preset's resolver, so the base chain stays DotNetOptimized: Guid as a 16-byte bin8
        var data = MessagePackSerializer.Serialize(Guid.NewGuid(), options);
        data[0].ShouldBe((byte)0xC4);
    }

    [Fact]
    public void A_custom_chain_should_throw_a_not_supported_exception()
    {
        var options = new MessagePackSerializerOptions(new AquaFormatterFactory(ReferenceHandler.Unspecified));

        var exception = Should.Throw<NotSupportedException>(() => options.ConfigureAqua(ReferenceHandler.Preserve));

        exception.Message.ShouldContain(nameof(MessagePackFormatterFactoryExtensions.WithAquaFormatters));
    }
}
