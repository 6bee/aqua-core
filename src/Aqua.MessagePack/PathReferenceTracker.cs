// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack;

using System.Collections.Generic;
using System.Runtime.CompilerServices;

/// <summary>
/// A path-based (ancestor-chain) reference tracker used by <see cref="ReferenceHandler.IgnoreCycles"/>
/// to distinguish true back-edges (written as <c>nil</c>) from shared siblings (written independently).
/// </summary>
/// <remarks>
/// The tracker is per-operation state, carried in an <see cref="AsyncLocal{T}"/> ambient. The
/// formatters install a fresh instance transparently when they are the outermost call of a
/// serialization operation (no ambient present) and restore the ambient on completion, so a stale
/// ancestor table from a previous operation in the same async context is never reused.
/// </remarks>
internal sealed class PathReferenceTracker
{
    /// <summary>Ambient tracker for the current operation; installed transparently by the formatters.</summary>
    private static readonly AsyncLocal<PathReferenceTracker?> _ambient = new();

    private Dictionary<object, byte> _ancestors = new(ReferenceComparer.Instance);

    /// <summary>
    /// Enters <paramref name="value"/> into the current operation's ancestor chain, transparently
    /// installing a fresh ambient tracker when none is present (the outermost call of a new
    /// serialization operation). The returned scope restores the ancestor table — and the ambient,
    /// when this call installed it — on dispose.
    /// </summary>
    /// <param name="value">The value about to be serialized.</param>
    /// <param name="isBackEdge">
    /// <see langword="true"/> when the value is already an ancestor (the caller writes <c>nil</c>);
    /// <see langword="false"/> when it is a new ancestor (the caller serializes it).
    /// </param>
    public static IDisposable Enter(object value, out bool isBackEdge)
    {
        var ambient = _ambient.Value;
        var installed = false;
        if (ambient is null)
        {
            ambient = new PathReferenceTracker();
            _ambient.Value = ambient;
            installed = true;
        }

        var scope = ambient.Scope();
        isBackEdge = !ambient.TryEnter(value);
        return installed ? new RootScope(scope) : scope;
    }

    /// <summary>
    /// Snapshots the current ancestor table and installs a fresh child; the returned scope restores
    /// the parent on dispose, so only the current ancestor chain is visible (shared siblings never
    /// observe each other).
    /// </summary>
    public IDisposable Scope()
    {
        var previous = _ancestors;
        _ancestors = new(previous, ReferenceComparer.Instance);
        return new Restore(this, previous);
    }

    /// <summary>
    /// Returns <see langword="true"/> when the value is a new ancestor (write it);
    /// <see langword="false"/> when it is already an ancestor (back-edge — the caller writes <c>nil</c>).
    /// </summary>
    public bool TryEnter(object value) => _ancestors.TryAdd(value, (byte)0);

    private void RestoreTo(Dictionary<object, byte> previous) => _ancestors = previous;

    private sealed class Restore(PathReferenceTracker tracker, Dictionary<object, byte> previous) : IDisposable
    {
        public void Dispose() => tracker.RestoreTo(previous);
    }

    private sealed class RootScope(IDisposable scope) : IDisposable
    {
        public void Dispose()
        {
            scope.Dispose();
            _ambient.Value = null;
        }
    }

    private sealed class ReferenceComparer : IEqualityComparer<object>
    {
        private ReferenceComparer()
        {
        }

        public static readonly ReferenceComparer Instance = new();

        bool IEqualityComparer<object>.Equals(object? x, object? y) => ReferenceEquals(x, y);

        int IEqualityComparer<object>.GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);
    }
}

#if NETSTANDARD2_0
file static class Polyfill
{
    extension<TKey, TValue>(Dictionary<TKey, TValue> map)
    {
        public bool TryAdd(TKey key, TValue value)
        {
            if (map.ContainsKey(key))
            {
                return false;
            }

            map[key] = value;
            return true;
        }
    }
}
#endif // NETSTANDARD2_0
