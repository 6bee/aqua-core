// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Tests.PathReferenceTracker;

using Aqua.MessagePack;

public class When_using_path_reference_tracker
{
    private sealed class Entity
    {
        public string Name { get; set; }
    }

    [Fact]
    public void TryEnter_should_return_true_for_new_values()
    {
        var tracker = new PathReferenceTracker();
        var value = new Entity { Name = "x" };

        tracker.TryEnter(value).ShouldBeTrue();
    }

    [Fact]
    public void TryEnter_should_return_false_for_already_entered_values()
    {
        var tracker = new PathReferenceTracker();
        var value = new Entity { Name = "cycle" };

        tracker.TryEnter(value).ShouldBeTrue();
        tracker.TryEnter(value).ShouldBeFalse();
    }

    [Fact]
    public void TryEnter_should_track_references_not_value_equality()
    {
        var tracker = new PathReferenceTracker();
        var first = new Entity { Name = "same" };
        var second = new Entity { Name = "same" };

        // equal content, but distinct references are tracked independently
        tracker.TryEnter(first).ShouldBeTrue();
        tracker.TryEnter(second).ShouldBeTrue();
    }

    [Fact]
    public void Nested_scopes_should_track_the_full_ancestor_chain()
    {
        var tracker = new PathReferenceTracker();
        var outer = new Entity { Name = "outer" };
        var inner = new Entity { Name = "inner" };

        using (tracker.Scope())
        {
            tracker.TryEnter(outer).ShouldBeTrue();

            using (tracker.Scope())
            {
                tracker.TryEnter(inner).ShouldBeTrue();

                // outer is still an ancestor two levels up, so re-entering it is a back-edge
                tracker.TryEnter(outer).ShouldBeFalse();
            }
        }
    }

    [Fact]
    public void Sibling_scopes_should_not_share_ancestors()
    {
        var tracker = new PathReferenceTracker();
        var value = new Entity { Name = "sibling" };

        using (tracker.Scope())
        {
            tracker.TryEnter(value).ShouldBeTrue();
        }

        // after the scope is disposed the ancestor chain is restored,
        // so the same reference in a sibling scope is not a back-edge
        using (tracker.Scope())
        {
            tracker.TryEnter(value).ShouldBeTrue();
        }
    }

    [Fact]
    public void Enter_should_install_and_restore_a_fresh_ambient_when_absent()
    {
        var value = new Entity { Name = "root" };

        using (PathReferenceTracker.Enter(value, out var isBackEdge))
        {
            isBackEdge.ShouldBeFalse();
            PathReferenceTrackerTestHelper.Ambient.Value.ShouldNotBeNull();
        }

        PathReferenceTrackerTestHelper.Ambient.Value.ShouldBeNull();
    }

    [Fact]
    public void Enter_should_reuse_and_preserve_an_existing_ambient()
    {
        var tracker = new PathReferenceTracker();
        var value = new Entity { Name = "root" };
        PathReferenceTrackerTestHelper.Ambient.Value = tracker;
        try
        {
            using (PathReferenceTracker.Enter(value, out var isBackEdge))
            {
                isBackEdge.ShouldBeFalse();
                PathReferenceTrackerTestHelper.Ambient.Value.ShouldBeSameAs(tracker);
            }

            PathReferenceTrackerTestHelper.Ambient.Value.ShouldBeSameAs(tracker);
        }
        finally
        {
            PathReferenceTrackerTestHelper.Ambient.Value = null;
        }
    }

    [Fact]
    public void Enter_should_report_back_edges_within_the_ancestor_chain()
    {
        var ancestor = new Entity { Name = "ancestor" };
        var descendant = new Entity { Name = "descendant" };

        using (PathReferenceTracker.Enter(ancestor, out _))
        {
            using (PathReferenceTracker.Enter(descendant, out _))
            {
                // re-entering the ancestor from a nested scope is a back-edge
                using (PathReferenceTracker.Enter(ancestor, out var isBackEdge))
                {
                    isBackEdge.ShouldBeTrue();
                }
            }
        }
    }
}
