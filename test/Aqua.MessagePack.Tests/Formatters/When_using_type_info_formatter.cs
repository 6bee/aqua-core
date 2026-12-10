// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Tests.Formatters;

using Aqua.TypeSystem;

public class When_using_type_info_formatter
{
    [Fact]
    public void Null_should_round_trip()
    {
        FormatterTestHelper.RoundTrip(default(TypeInfo)).ShouldBeNull();
    }

    [Fact]
    public void Minimal_type_should_round_trip()
    {
        var result = FormatterTestHelper.RoundTrip(new TypeInfo { Name = "Item" });

        result.Name.ShouldBe("Item");
        result.Namespace.ShouldBeNull();
        result.GenericArguments.ShouldBeNull();
    }

    [Fact]
    public void Complete_type_graph_should_round_trip()
    {
        var declaringType = new TypeInfo { Name = "Outer", Namespace = "Example" };
        var propertyType = new TypeInfo { Name = "String", Namespace = "System" };
        var value = new TypeInfo
        {
            Name = "Inner",
            Namespace = "Example",
            DeclaringType = declaringType,
            GenericArguments = [new TypeInfo { Name = "Int32", Namespace = "System" }],
            IsAnonymousType = true,
            IsGenericType = true,
            Properties = [new PropertyInfo("Name", propertyType, declaringType) { IsStatic = false }],
        };

        var result = FormatterTestHelper.RoundTrip(value);

                result.Name.ShouldBe("Inner");
        result.Namespace.ShouldBe("Example");
        result.DeclaringType.Name.ShouldBe("Outer");
        result.GenericArguments.Single().Name.ShouldBe("Int32");
        result.IsAnonymousType.ShouldBeTrue();
        result.IsGenericType.ShouldBeTrue();
        result.Properties.Single().Name.ShouldBe("Name");
        result.Properties.Single().PropertyType.Name.ShouldBe("String");
    }

    [Fact]
    public void Preserve_should_restore_shared_reference_identity()
    {
        var shared = new TypeInfo { Name = "Shared" };
        var value = new TypeInfo { Name = "Root", DeclaringType = shared, GenericArguments = [shared] };
        var options = FormatterTestHelper.Options(ReferenceHandler.Preserve);

        var result = FormatterTestHelper.RoundTrip(value, options);

        result.DeclaringType.ShouldBeSameAs(result.GenericArguments.Single());
    }

    [Fact]
    public void Truncated_field_array_should_default_missing_members()
    {
        using var writer = new MessagePackWriter();
        writer.WriteArrayHeader(2);
        writer.WriteString("Item");
        writer.WriteNil();

        var result = FormatterTestHelper.Decode<TypeInfo>(writer.ToArray());

        result.Name.ShouldBe("Item");
        result.Namespace.ShouldBeNull();
        result.IsGenericType.ShouldBeFalse();
    }

    [Fact]
    public void Extra_fields_should_be_skipped()
    {
        using var writer = new MessagePackWriter();
        writer.WriteArrayHeader(9);
        writer.WriteString("Item");
        writer.WriteNil();
        writer.WriteNil();
        writer.WriteNil();
        writer.WriteBoolean(false);
        writer.WriteBoolean(false);
        writer.WriteNil();
        writer.WriteNil();
        writer.WriteString("ignored");

        var result = FormatterTestHelper.Decode<TypeInfo>(writer.ToArray());

        result.Name.ShouldBe("Item");
    }
}
