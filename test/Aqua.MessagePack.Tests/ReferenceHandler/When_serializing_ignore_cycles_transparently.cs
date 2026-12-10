// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Tests.ReferenceTracker;

using System.IO;
using Aqua.Dynamic;
using Aqua.MessagePack;

public class When_serializing_ignore_cycles_transparently
{
    // -------------------------------------------------------------------------
    // Standard entry points
    // -------------------------------------------------------------------------

    [Fact]
    public void Serialize_should_suppress_cycles_without_ambient_setup()
    {
        dynamic obj0 = new DynamicObject();
        dynamic obj1 = new DynamicObject();
        dynamic obj2 = new DynamicObject();

        obj0.Next = obj1;
        obj1.Next = obj2;
        obj2.Next = obj0;

        var data = MessagePackSerializer.Serialize((DynamicObject)obj0, AquaMessagePack.IgnoreCycles);
        var result = MessagePackSerializer.Deserialize<DynamicObject>(data, AquaMessagePack.IgnoreCycles);

        var next1 = result.Get<DynamicObject>("Next");
        next1.ShouldNotBeNull();

        var next2 = next1.Get<DynamicObject>("Next");
        next2.ShouldNotBeNull();

        // cycle is broken: the back-reference to obj0 is written as nil
        next2.Get<DynamicObject>("Next").ShouldBeNull();
    }

    [Fact]
    public void Serialize_to_stream_should_suppress_cycles_without_ambient_setup()
    {
        dynamic obj0 = new DynamicObject();
        dynamic obj1 = new DynamicObject();
        dynamic obj2 = new DynamicObject();

        obj0.Next = obj1;
        obj1.Next = obj2;
        obj2.Next = obj0;

        using var stream = new MemoryStream();
        MessagePackSerializer.Serialize(stream, (DynamicObject)obj0, AquaMessagePack.IgnoreCycles);
        var result = MessagePackSerializer.Deserialize<DynamicObject>(stream.ToArray(), AquaMessagePack.IgnoreCycles);

        var next1 = result.Get<DynamicObject>("Next");
        next1.ShouldNotBeNull();

        var next2 = next1.Get<DynamicObject>("Next");
        next2.ShouldNotBeNull();

        next2.Get<DynamicObject>("Next").ShouldBeNull();
    }

    // -------------------------------------------------------------------------
    // Ambient lifecycle
    // -------------------------------------------------------------------------

    [Fact]
    public void Ambient_should_be_restored_after_serialization()
    {
        dynamic root = new DynamicObject();
        root.Next = root;

        MessagePackSerializer.Serialize((DynamicObject)root, AquaMessagePack.IgnoreCycles);

        PathReferenceTrackerTestHelper.Ambient.Value.ShouldBeNull();
    }

    [Fact]
    public void Second_serialization_should_not_reuse_stale_tracker()
    {
        dynamic child = new DynamicObject();
        dynamic shared = new DynamicObject();
        shared.Value = "shared";
        shared.Next = child;
        child.Next = shared;

        // operation 1: shared is the root of a cyclic graph
        MessagePackSerializer.Serialize((DynamicObject)shared, AquaMessagePack.IgnoreCycles);

        // operation 2: the same object appears fresh, without a cycle.
        // A stale ancestor table from operation 1 would write it as nil.
        dynamic root = new DynamicObject();
        root.Child = shared;

        var data = MessagePackSerializer.Serialize((DynamicObject)root, AquaMessagePack.IgnoreCycles);
        var result = MessagePackSerializer.Deserialize<DynamicObject>(data, AquaMessagePack.IgnoreCycles);

        var restored = result.Get<DynamicObject>("Child");
        restored.ShouldNotBeNull();
        restored.Get<string>("Value").ShouldBe("shared");
    }

    [Fact]
    public void Existing_ambient_should_be_reused_and_not_cleared()
    {
        var tracker = new PathReferenceTracker();
        PathReferenceTrackerTestHelper.Ambient.Value = tracker;
        try
        {
            dynamic root = new DynamicObject();
            root.Next = root;

            var data = MessagePackSerializer.Serialize((DynamicObject)root, AquaMessagePack.IgnoreCycles);
            var result = MessagePackSerializer.Deserialize<DynamicObject>(data, AquaMessagePack.IgnoreCycles);

            // the cycle is suppressed via the caller-provided tracker
            result.Get<DynamicObject>("Next").ShouldBeNull();
            PathReferenceTrackerTestHelper.Ambient.Value.ShouldBeSameAs(tracker);
        }
        finally
        {
            PathReferenceTrackerTestHelper.Ambient.Value = null;
        }
    }
}
