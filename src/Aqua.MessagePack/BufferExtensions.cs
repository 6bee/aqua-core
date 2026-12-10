// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack;

using SerializerFoundation;

/// <summary>
/// A nullable-boolean write for the v4 buffer API, which provides a nullable read
/// (<c>ReadNullableBoolean</c>) but no nullable write.
/// </summary>
internal static class BufferExtensions
{
    extension<TWriteBuffer>(ref TWriteBuffer buffer)
        where TWriteBuffer : struct, IWriteBuffer
#if NET9_0_OR_GREATER
        , allows ref struct
#endif
    {
        /// <summary>Writes <paramref name="value"/> as a MessagePack boolean, or <c>nil</c> when <see langword="null"/>.</summary>
        public void WriteBoolNullable(bool? value)
        {
            if (value is null)
            {
                buffer.WriteNil();
            }
            else
            {
                buffer.WriteBoolean(value.Value);
            }
        }
    }
}
