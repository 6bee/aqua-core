// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Tests.Formatters;

using Aqua.Dynamic;

public class When_using_property_set_formatter
{
    [Fact]
    public void Null_should_round_trip() => FormatterTestHelper.RoundTrip(default(PropertySet)).ShouldBeNull();

    [Fact]
    public void Properties_should_round_trip_in_order()
    {
        var result = FormatterTestHelper.RoundTrip(new PropertySet([("First", (object)1), ("Second", (object)"two")]));

        result.Count.ShouldBe(2);
        result.Select(x => x.Name).ShouldBe(["First", "Second"]);
        result["First"].ShouldBe(1);
        result["Second"].ShouldBe("two");
    }

    [Fact]
    public void Empty_set_should_round_trip()
    {
        FormatterTestHelper.RoundTrip(new PropertySet()).Count.ShouldBe(0);
    }

    [Fact]
    public void Null_property_entries_should_be_filtered_on_deserialization()
    {
        using var writer = new MessagePackWriter();
        writer.WriteArrayHeader(2);
        writer.WriteNil();
        writer.WriteRaw(FormatterTestHelper.Encode(new Property("Name", "aqua")));

        var result = FormatterTestHelper.Decode<PropertySet>(writer.ToArray());

        result.Count.ShouldBe(1);
        result["Name"].ShouldBe("aqua");
    }
}
