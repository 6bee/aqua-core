// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Formatters;

/// <summary>
/// MessagePack formatter for <see cref="MethodInfo"/>.
/// </summary>
/// <remarks>
/// Encodes as a fixed-length array
/// <c>[Name, IsStatic, DeclaringType, GenericArgumentTypes, ParameterTypes, ReturnType]</c>. A
/// <see langword="null"/> value is written as <c>nil</c>.
/// <para>
/// Obtain instances through the resolver (via <see cref="AquaFormatterFactory"/>); the resolver
/// calls <see cref="Initialize"/> before first use.
/// </para>
/// </remarks>
public sealed partial class MethodInfoFormatter<TWriteBuffer, TReadBuffer>(ReferenceHandler mode)
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, MethodInfo?>
{
    private const int FieldCount = 6;

    private readonly ReferenceHandler _mode = mode;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TypeInfo?> _typeFormatter = null!;

    /// <inheritdoc/>
    public void Initialize(MessagePackFormatterResolver resolver)
        => _typeFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TypeInfo?>();

    /// <inheritdoc/>
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, MethodInfo? value)
    {
        if (value is null)
        {
            buffer.WriteNil();
            return;
        }

        if (_mode is ReferenceHandler.Preserve)
        {
            if (state.TrackCircularReference(value, out var id))
            {
                SourceGeneratorHelper.WriteCircularReferenceBackReference(ref buffer, id);
                return;
            }

            state.Enter();
            buffer.WriteArrayHeader(2);
            buffer.WriteInt32(unchecked((int)id));
            SerializeMembers(ref buffer, ref state, value);
            state.Exit();
            return;
        }

        if (_mode is ReferenceHandler.IgnoreCycles)
        {
            using var scope = PathReferenceTracker.Enter(value, out var isBackEdge);
            if (isBackEdge)
            {
                buffer.WriteNil();
            }
            else
            {
                SerializeMembers(ref buffer, ref state, value);
            }

            return;
        }

        SerializeMembers(ref buffer, ref state, value);

        void SerializeMembers(ref TWriteBuffer buffer, ref SerializeState state, MethodInfo value)
        {
            state.Enter();
            buffer.WriteArrayHeader(FieldCount);
            buffer.WriteString(value.Name);
            buffer.WriteBoolNullable(value.IsStatic);
            _typeFormatter.Serialize(ref buffer, ref state, value.DeclaringType);
            WriteTypeInfoList(ref buffer, ref state, value.GenericArgumentTypes);
            WriteTypeInfoList(ref buffer, ref state, value.ParameterTypes);
            _typeFormatter.Serialize(ref buffer, ref state, value.ReturnType);
            state.Exit();
        }

        void WriteTypeInfoList(ref TWriteBuffer buffer, ref SerializeState state, List<TypeInfo>? list)
        {
            if (list is null)
            {
                buffer.WriteNil();
                return;
            }

            state.Enter();
            buffer.WriteArrayHeader(list.Count);
            foreach (var item in list)
            {
                _typeFormatter.Serialize(ref buffer, ref state, item);
            }

            state.Exit();
        }
    }

    /// <inheritdoc/>
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref MethodInfo? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        if (_mode is ReferenceHandler.Preserve)
        {
            if (SourceGeneratorHelper.TryReadCircularReferenceBackReference(ref buffer, out var backReferenceId))
            {
                value = state.ResolveCircularReference<MethodInfo>(backReferenceId);
                return;
            }

            state.Enter();
            buffer.ReadArrayHeader(ref state);
            var id = unchecked((uint)buffer.ReadInt32());
            value = new MethodInfo();
            state.RegisterCircularReference(id, value);
            DeserializeMembers(ref buffer, ref state, value);
            state.Exit();
            return;
        }

        value = new MethodInfo();
        DeserializeMembers(ref buffer, ref state, value);

        void DeserializeMembers(ref TReadBuffer buffer, ref DeserializeState state, MethodInfo value)
        {
            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);

            string? name = null;
            if (count > 0)
            {
                name = buffer.ReadString();
            }

            bool? isStatic = null;
            if (count > 1)
            {
                isStatic = buffer.ReadNullableBoolean();
            }

            TypeInfo? declaringType = null;
            if (count > 2)
            {
                _typeFormatter.Deserialize(ref buffer, ref state, ref declaringType);
            }

            List<TypeInfo>? genericArgumentTypes = null;
            if (count > 3)
            {
                genericArgumentTypes = ReadTypeInfoList(ref buffer, ref state);
            }

            List<TypeInfo>? parameterTypes = null;
            if (count > 4)
            {
                parameterTypes = ReadTypeInfoList(ref buffer, ref state);
            }

            TypeInfo? returnType = null;
            if (count > 5)
            {
                _typeFormatter.Deserialize(ref buffer, ref state, ref returnType);
            }

            for (var i = FieldCount; i < count; i++)
            {
                buffer.Skip();
            }

            state.Exit();

            value.Name = name;
            value.IsStatic = isStatic;
            value.DeclaringType = declaringType;
            value.GenericArgumentTypes = genericArgumentTypes;
            value.ParameterTypes = parameterTypes;
            value.ReturnType = returnType;
        }

        List<TypeInfo>? ReadTypeInfoList(ref TReadBuffer buffer, ref DeserializeState state)
        {
            if (buffer.TryReadNil())
            {
                return null;
            }

            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);
            var list = new List<TypeInfo>(count);
            for (var i = 0; i < count; i++)
            {
                TypeInfo? item = null;
                _typeFormatter.Deserialize(ref buffer, ref state, ref item);
                if (item is not null)
                {
                    list.Add(item);
                }
            }

            state.Exit();

            return list;
        }
    }
}
