// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Tests.FormatterFactoryExtensions;

using Aqua.Dynamic;

public class When_using_aqua_formatters_extension
{
    [Fact]
    public void Preserve_should_restore_circular_reference_when_composed_on_default()
    {
        dynamic obj0 = new DynamicObject();
        dynamic obj1 = new DynamicObject();
        obj0.Next = obj1;
        obj1.Next = obj0;

        var options = new MessagePackSerializerOptions(
            MessagePackFormatterFactory.Default.WithAquaFormatters(ReferenceHandler.Preserve));

        var data = MessagePackSerializer.Serialize((DynamicObject)obj0, options);
        var result = MessagePackSerializer.Deserialize<DynamicObject>(data, options);

        result.Get<DynamicObject>("Next").Get<DynamicObject>("Next").ShouldBeSameAs(result);
    }

    [Fact]
    public void Unspecified_should_serve_object_with_the_aqua_value_formatter()
    {
        dynamic inner = new DynamicObject();
        inner.Value = "inner";

        var options = new MessagePackSerializerOptions(
            MessagePackFormatterFactory.Default.WithAquaFormatters(ReferenceHandler.Unspecified));

        var data = MessagePackSerializer.Serialize((object)inner, options);

        // the AquaValueFormatter writes [array2, tag 80 (ValueKind.DynamicObject), payload];
        // the stock ObjectFallbackFormatterFactory would not carry the Aqua tag
        data[0].ShouldBe((byte)0x92);
        data[1].ShouldBe((byte)80);
    }

    [Fact]
    public void Repeated_calls_should_return_the_cached_instance()
    {
        // capture the preset once: v4's static presets use a lock-free lazy initializer, so a
        // first-time access can race under parallel test execution
        var defaultFactory = MessagePackFormatterFactory.Default;

        var first = defaultFactory.WithAquaFormatters(ReferenceHandler.Preserve);
        var second = defaultFactory.WithAquaFormatters(ReferenceHandler.Preserve);

        first.ShouldBeSameAs(second);
    }

    [Fact]
    public void A_different_mode_should_return_a_different_instance()
    {
        var preserve = MessagePackFormatterFactory.Default.WithAquaFormatters(ReferenceHandler.Preserve);
        var ignoreCycles = MessagePackFormatterFactory.Default.WithAquaFormatters(ReferenceHandler.IgnoreCycles);

        preserve.ShouldNotBeSameAs(ignoreCycles);
    }

    [Fact]
    public void A_different_base_factory_should_return_a_different_instance()
    {
        var onDefault = MessagePackFormatterFactory.Default.WithAquaFormatters(ReferenceHandler.Preserve);
        var onDotNetOptimized = MessagePackFormatterFactory.DotNetOptimized.WithAquaFormatters(ReferenceHandler.Preserve);

        onDefault.ShouldNotBeSameAs(onDotNetOptimized);
    }

    [Fact]
    public void A_null_base_factory_should_throw_an_argument_null_exception()
    {
        MessagePackFormatterFactory factory = null;

        Should.Throw<ArgumentNullException>(() => factory.WithAquaFormatters(ReferenceHandler.Preserve));
    }
}
