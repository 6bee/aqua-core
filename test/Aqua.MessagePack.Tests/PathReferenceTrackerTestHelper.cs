// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Tests;

using System.Reflection;

/// <summary>
/// Reflection-based access to the private <c>Aqua.MessagePack.PathReferenceTracker._ambient</c> ambient, so
/// tests can verify that the formatters install and restore the ambient tracker transparently.
/// </summary>
internal static class PathReferenceTrackerTestHelper
{
    private static readonly FieldInfo AmbientField =
        typeof(Aqua.MessagePack.PathReferenceTracker).GetField("_ambient", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("PathReferenceTracker._ambient field not found.");

    public static AsyncLocal<Aqua.MessagePack.PathReferenceTracker> Ambient => (AsyncLocal<Aqua.MessagePack.PathReferenceTracker>)AmbientField.GetValue(null);
}
