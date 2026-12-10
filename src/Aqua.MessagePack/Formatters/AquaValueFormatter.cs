// Copyright (c) Christof Senn. All rights reserved. See license.txt in the project root for license information.

namespace Aqua.MessagePack.Formatters;

using System.Numerics;
using Aqua.TypeExtensions;

/// <summary>
/// MessagePack formatter for <see cref="object"/> (Aqua values).
/// </summary>
/// <remarks>
/// Encodes Aqua values as a tagged union: <c>[tag, payload]</c> where the tag identifies the value kind
/// (null, string, scalar, packed array, collection, or one of the Aqua structural types).
/// <para>
/// Obtain instances through the resolver (via <see cref="AquaFormatterFactory"/>); the resolver
/// calls <see cref="Initialize"/> before first use.
/// </para>
/// </remarks>
public sealed partial class AquaValueFormatter<TWriteBuffer, TReadBuffer>
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, object?>
{
    private MessagePackFormatterResolver _resolver = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, DynamicObject?> _dynamicObjectFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, TypeInfo?> _typeInfoFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, FieldInfo?> _fieldInfoFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, PropertyInfo?> _propertyInfoFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, ConstructorInfo?> _constructorInfoFormatter = null!;
    private IMessagePackFormatter<TWriteBuffer, TReadBuffer, MethodInfo?> _methodInfoFormatter = null!;

    private enum ValueKind : byte
    {
        Null = 1,
        String = 2,
        Scalar = 3,
        PackedArray = 4,
        Collection = 5,
        DynamicObject = 80,
        TypeInfo = 90,
        FieldInfo = 91,
        PropertyInfo = 92,
        ConstructorInfo = 93,
        MethodInfo = 94,
    }

    /// <inheritdoc/>
    public void Initialize(MessagePackFormatterResolver resolver)
    {
        _resolver = resolver;
        _dynamicObjectFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, DynamicObject?>();
        _typeInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, TypeInfo?>();
        _fieldInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, FieldInfo?>();
        _propertyInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, PropertyInfo?>();
        _constructorInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, ConstructorInfo?>();
        _methodInfoFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, MethodInfo?>();
    }

    /// <inheritdoc/>
    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, object? value)
    {
        switch (value)
        {
            case null:
                state.Enter();
                buffer.WriteArrayHeader(1);
                buffer.WriteByte((byte)ValueKind.Null);
                state.Exit();
                return;

            case string text:
                state.Enter();
                buffer.WriteArrayHeader(2);
                buffer.WriteByte((byte)ValueKind.String);
                buffer.WriteString(text);
                state.Exit();
                return;

            case DynamicObject dynamicObject:
                WriteTagged(ref buffer, ref state, ValueKind.DynamicObject, dynamicObject, _dynamicObjectFormatter);
                return;

            case TypeInfo typeInfo:
                WriteTagged(ref buffer, ref state, ValueKind.TypeInfo, typeInfo, _typeInfoFormatter);
                return;

            case FieldInfo fieldInfo:
                WriteTagged(ref buffer, ref state, ValueKind.FieldInfo, fieldInfo, _fieldInfoFormatter);
                return;

            case PropertyInfo propertyInfo:
                WriteTagged(ref buffer, ref state, ValueKind.PropertyInfo, propertyInfo, _propertyInfoFormatter);
                return;

            case ConstructorInfo constructorInfo:
                WriteTagged(ref buffer, ref state, ValueKind.ConstructorInfo, constructorInfo, _constructorInfoFormatter);
                return;

            case MethodInfo methodInfo:
                WriteTagged(ref buffer, ref state, ValueKind.MethodInfo, methodInfo, _methodInfoFormatter);
                return;

            case Array array:
                WriteArray(ref buffer, ref state, array);
                return;

            case System.Collections.IEnumerable enumerable when value is not IFormattable:
                WriteCollection(ref buffer, ref state, enumerable);
                return;

            default:
                WriteScalar(ref buffer, ref state, value);
                return;
        }

        static void WriteTagged<TValue>(
        ref TWriteBuffer buffer,
        ref SerializeState state,
        ValueKind kind,
        TValue value,
        IMessagePackFormatter<TWriteBuffer, TReadBuffer, TValue> formatter)
        {
            state.Enter();
            buffer.WriteArrayHeader(2);
            buffer.WriteByte((byte)kind);
            formatter.Serialize(ref buffer, ref state, value);
            state.Exit();
        }

        void WriteArray(ref TWriteBuffer buffer, ref SerializeState state, Array array)
        {
            var elementType = array.GetType().GetElementType()!;
            if (DataType.FromType(elementType) is { } dataType)
            {
                var success = dataType switch
                {
                    DataType.Bool => SerializePacked<bool>(ref buffer, ref state, dataType, array),
                    DataType.UInt8 => SerializePacked<byte>(ref buffer, ref state, dataType, array),
                    DataType.Int8 => SerializePacked<sbyte>(ref buffer, ref state, dataType, array),
                    DataType.Int16 => SerializePacked<short>(ref buffer, ref state, dataType, array),
                    DataType.UInt16 => SerializePacked<ushort>(ref buffer, ref state, dataType, array),
                    DataType.Int32 => SerializePacked<int>(ref buffer, ref state, dataType, array),
                    DataType.UInt32 => SerializePacked<uint>(ref buffer, ref state, dataType, array),
                    DataType.Int64 => SerializePacked<long>(ref buffer, ref state, dataType, array),
                    DataType.UInt64 => SerializePacked<ulong>(ref buffer, ref state, dataType, array),
                    DataType.Float32 => SerializePacked<float>(ref buffer, ref state, dataType, array),
                    DataType.Float64 => SerializePacked<double>(ref buffer, ref state, dataType, array),
                    DataType.Char => SerializePacked<char>(ref buffer, ref state, dataType, array),
                    DataType.Decimal => SerializePacked<decimal>(ref buffer, ref state, dataType, array),
                    DataType.BigInteger => SerializePacked<BigInteger>(ref buffer, ref state, dataType, array),
                    DataType.Complex128 => SerializePacked<Complex>(ref buffer, ref state, dataType, array),
                    DataType.Uuid => SerializePacked<Guid>(ref buffer, ref state, dataType, array),
                    DataType.DateTime => SerializePacked<DateTime>(ref buffer, ref state, dataType, array),
                    DataType.DateTimeOffset => SerializePacked<DateTimeOffset>(ref buffer, ref state, dataType, array),
                    DataType.TimeSpan => SerializePacked<TimeSpan>(ref buffer, ref state, dataType, array),
#if NET5_0_OR_GREATER
                    DataType.Float16 => SerializePacked<Half>(ref buffer, ref state, dataType, array),
#endif
#if NET6_0_OR_GREATER
                    DataType.DateOnly => SerializePacked<DateOnly>(ref buffer, ref state, dataType, array),
                    DataType.TimeOnly => SerializePacked<TimeOnly>(ref buffer, ref state, dataType, array),
#endif
#if NET7_0_OR_GREATER
                    DataType.Int128 => SerializePacked<Int128>(ref buffer, ref state, dataType, array),
                    DataType.UInt128 => SerializePacked<UInt128>(ref buffer, ref state, dataType, array),
#endif
                    _ => false,
                };
                if (success)
                {
                    return;
                }
            }

            WriteCollection(ref buffer, ref state, array);
        }

        bool SerializePacked<T>(ref TWriteBuffer buffer, ref SerializeState state, DataType dataType, Array array)
        {
            var formatter = _resolver.GetFormatter<TWriteBuffer, TReadBuffer, T[]>();
            state.Enter();
            buffer.WriteArrayHeader(2);
            buffer.WriteByte((byte)ValueKind.PackedArray);
            buffer.WriteArrayHeader(2);
            buffer.WriteByte((byte)dataType);
            formatter.Serialize(ref buffer, ref state, (T[])array);
            state.Exit();
            return true;
        }

        void WriteCollection(ref TWriteBuffer buffer, ref SerializeState state, System.Collections.IEnumerable items)
        {
            var collection = items as System.Collections.ICollection ?? AsCollection(items);
            state.Enter();
            buffer.WriteArrayHeader(2);
            buffer.WriteByte((byte)ValueKind.Collection);
            buffer.WriteArrayHeader(collection.Count);
            foreach (var item in collection)
            {
                Serialize(ref buffer, ref state, item);
            }
            state.Exit();

            static System.Collections.ICollection AsCollection(System.Collections.IEnumerable items)
            {
                var collection = new List<object?>();
                foreach (var item in items)
                {
                    collection.Add(item);
                }
                return collection;
            }
        }

        void WriteScalar(ref TWriteBuffer buffer, ref SerializeState state, object value)
        {
            var type = value.GetType();
            var dataType = DataType.FromType(type) ?? throw SerializationException($"Value of type {type.GetFriendlyName()} is not supported.");
            state.Enter();
            buffer.WriteArrayHeader(2);
            buffer.WriteByte((byte)ValueKind.Scalar);
            buffer.WriteArrayHeader(2);
            buffer.WriteByte((byte)dataType);
            switch (dataType)
            {
                case DataType.Bool:
                    buffer.WriteBoolean((bool)value);
                    break;
                case DataType.UInt8:
                    buffer.WriteByte((byte)value);
                    break;
                case DataType.Int8:
                    buffer.WriteSByte((sbyte)value);
                    break;
                case DataType.Int16:
                    buffer.WriteInt16((short)value);
                    break;
                case DataType.UInt16:
                    buffer.WriteUInt16((ushort)value);
                    break;
                case DataType.Int32:
                    buffer.WriteInt32((int)value);
                    break;
                case DataType.UInt32:
                    buffer.WriteUInt32((uint)value);
                    break;
                case DataType.Int64:
                    buffer.WriteInt64((long)value);
                    break;
                case DataType.UInt64:
                    buffer.WriteUInt64((ulong)value);
                    break;
                case DataType.Float32:
                    buffer.WriteSingle((float)value);
                    break;
                case DataType.Float64:
                    buffer.WriteDouble((double)value);
                    break;
                case DataType.Char:
                    buffer.WriteChar((char)value);
                    break;
                case DataType.Decimal:
                    SerializeScalar<decimal>(ref buffer, ref state, value);
                    break;
                case DataType.Uuid:
                    SerializeScalar<Guid>(ref buffer, ref state, value);
                    break;
                case DataType.DateTime:
                    SerializeScalar<DateTime>(ref buffer, ref state, value);
                    break;
                case DataType.DateTimeOffset:
                    SerializeScalar<DateTimeOffset>(ref buffer, ref state, value);
                    break;
                case DataType.TimeSpan:
                    SerializeScalar<TimeSpan>(ref buffer, ref state, value);
                    break;
                case DataType.BigInteger:
                    SerializeScalar<BigInteger>(ref buffer, ref state, value);
                    break;
                case DataType.Complex128:
                    SerializeScalar<Complex>(ref buffer, ref state, value);
                    break;
#if NET5_0_OR_GREATER
                case DataType.Float16:
                    SerializeScalar<Half>(ref buffer, ref state, value);
                    break;
#endif
#if NET6_0_OR_GREATER
                case DataType.DateOnly:
                    SerializeScalar<DateOnly>(ref buffer, ref state, value);
                    break;
                case DataType.TimeOnly:
                    SerializeScalar<TimeOnly>(ref buffer, ref state, value);
                    break;
#endif
#if NET7_0_OR_GREATER
                case DataType.Int128:
                    SerializeScalar<Int128>(ref buffer, ref state, value);
                    break;
                case DataType.UInt128:
                    SerializeScalar<UInt128>(ref buffer, ref state, value);
                    break;
#endif
                default:
                    throw SerializationException($"Value of type {value.GetType().GetFriendlyName()} is not supported.");
            }

            state.Exit();

            void SerializeScalar<T>(ref TWriteBuffer buffer, ref SerializeState state, object value)
            {
                var formatter = _resolver.GetFormatter<TWriteBuffer, TReadBuffer, T>();
                formatter.Serialize(ref buffer, ref state, (T)value);
            }
        }
    }

    /// <inheritdoc/>
    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref object? value)
    {
        if (buffer.TryReadNil())
        {
            value = null;
            return;
        }

        state.Enter();
        var count = buffer.ReadArrayHeader(ref state);
        if (count is 0)
        {
            state.Exit();
            value = null;
            return;
        }

        var kind = (ValueKind)buffer.ReadByte();
        object? result = kind switch
        {
            ValueKind.Null => null,
            ValueKind.String => count > 1 ? buffer.ReadString() : null,
            ValueKind.Scalar => ReadScalar(ref buffer, ref state),
            ValueKind.PackedArray => ReadPackedArray(ref buffer, ref state),
            ValueKind.Collection => ReadCollection(ref buffer, ref state),
            ValueKind.DynamicObject => ReadValue(_dynamicObjectFormatter, ref buffer, ref state),
            ValueKind.TypeInfo => ReadValue(_typeInfoFormatter, ref buffer, ref state),
            ValueKind.FieldInfo => ReadValue(_fieldInfoFormatter, ref buffer, ref state),
            ValueKind.PropertyInfo => ReadValue(_propertyInfoFormatter, ref buffer, ref state),
            ValueKind.ConstructorInfo => ReadValue(_constructorInfoFormatter, ref buffer, ref state),
            ValueKind.MethodInfo => ReadValue(_methodInfoFormatter, ref buffer, ref state),
            _ => throw SerializationException($"Unknown Aqua value tag '{kind}'."),
        };
        var skip = kind is ValueKind.Null ? 1 : 2;
        for (var i = skip; i < count; i++)
        {
            buffer.Skip();
        }

        state.Exit();

        value = result;

        static T ReadValue<T>(IMessagePackFormatter<TWriteBuffer, TReadBuffer, T> formatter, ref TReadBuffer buffer, ref DeserializeState state)
        {
            T result = default!;
            formatter.Deserialize(ref buffer, ref state, ref result);
            return result;
        }

        object ReadCollection(ref TReadBuffer buffer, ref DeserializeState state)
        {
            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);
            var list = new object?[count];
            for (var i = 0; i < count; i++)
            {
                object? item = null;
                Deserialize(ref buffer, ref state, ref item);
                list[i] = item;
            }

            state.Exit();

            return list;
        }

        object ReadScalar(ref TReadBuffer buffer, ref DeserializeState state)
        {
            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);
            var dataType = (DataType)buffer.ReadByte();
            object value = dataType switch
            {
                DataType.UInt8 => buffer.ReadByte(),
                DataType.Int8 => buffer.ReadSByte(),
                DataType.Int16 => buffer.ReadInt16(),
                DataType.UInt16 => buffer.ReadUInt16(),
                DataType.Int32 => buffer.ReadInt32(),
                DataType.UInt32 => buffer.ReadUInt32(),
                DataType.Int64 => buffer.ReadInt64(),
                DataType.UInt64 => buffer.ReadUInt64(),
                DataType.Float32 => buffer.ReadSingle(),
                DataType.Float64 => buffer.ReadDouble(),
                DataType.Bool => buffer.ReadBoolean(),
                DataType.Char => buffer.ReadChar(),
                DataType.BigInteger => ReadValueScalar<BigInteger>(ref buffer, ref state),
                DataType.Complex128 => ReadValueScalar<Complex>(ref buffer, ref state),
                DataType.Decimal => ReadValueScalar<decimal>(ref buffer, ref state),
                DataType.Uuid => ReadValueScalar<Guid>(ref buffer, ref state),
                DataType.DateTime => ReadValueScalar<DateTime>(ref buffer, ref state),
                DataType.DateTimeOffset => ReadValueScalar<DateTimeOffset>(ref buffer, ref state),
                DataType.TimeSpan => ReadValueScalar<TimeSpan>(ref buffer, ref state),
#if NET5_0_OR_GREATER
                DataType.Float16 => ReadValueScalar<Half>(ref buffer, ref state),
#endif
#if NET6_0_OR_GREATER
                DataType.DateOnly => ReadValueScalar<DateOnly>(ref buffer, ref state),
                DataType.TimeOnly => ReadValueScalar<TimeOnly>(ref buffer, ref state),
#endif
#if NET7_0_OR_GREATER
                DataType.Int128 => ReadValueScalar<Int128>(ref buffer, ref state),
                DataType.UInt128 => ReadValueScalar<UInt128>(ref buffer, ref state),
#endif
                _ => throw SerializationException($"Unsupported data type {dataType}."),
            };

            for (var i = 2; i < count; i++)
            {
                buffer.Skip();
            }

            state.Exit();

            return value;

            T ReadValueScalar<T>(ref TReadBuffer buffer, ref DeserializeState state)
            {
                var formatter = _resolver.GetFormatter<TWriteBuffer, TReadBuffer, T>();
                T result = default!;
                formatter.Deserialize(ref buffer, ref state, ref result);
                return result;
            }
        }

        object ReadPackedArray(ref TReadBuffer buffer, ref DeserializeState state)
        {
            state.Enter();
            var count = buffer.ReadArrayHeader(ref state);
            var dataType = (DataType)buffer.ReadByte();
            object array = dataType switch
            {
                DataType.UInt8 => ReadValueArray<byte>(ref buffer, ref state),
                DataType.Int8 => ReadValueArray<sbyte>(ref buffer, ref state),
                DataType.Int16 => ReadValueArray<short>(ref buffer, ref state),
                DataType.UInt16 => ReadValueArray<ushort>(ref buffer, ref state),
                DataType.Int32 => ReadValueArray<int>(ref buffer, ref state),
                DataType.UInt32 => ReadValueArray<uint>(ref buffer, ref state),
                DataType.Int64 => ReadValueArray<long>(ref buffer, ref state),
                DataType.UInt64 => ReadValueArray<ulong>(ref buffer, ref state),
                DataType.Float32 => ReadValueArray<float>(ref buffer, ref state),
                DataType.Float64 => ReadValueArray<double>(ref buffer, ref state),
                DataType.Bool => ReadValueArray<bool>(ref buffer, ref state),
                DataType.Char => ReadValueArray<char>(ref buffer, ref state),
                DataType.Decimal => ReadValueArray<decimal>(ref buffer, ref state),
                DataType.BigInteger => ReadValueArray<BigInteger>(ref buffer, ref state),
                DataType.Complex128 => ReadValueArray<Complex>(ref buffer, ref state),
                DataType.Uuid => ReadValueArray<Guid>(ref buffer, ref state),
                DataType.DateTime => ReadValueArray<DateTime>(ref buffer, ref state),
                DataType.DateTimeOffset => ReadValueArray<DateTimeOffset>(ref buffer, ref state),
                DataType.TimeSpan => ReadValueArray<TimeSpan>(ref buffer, ref state),
#if NET5_0_OR_GREATER
                DataType.Float16 => ReadValueArray<Half>(ref buffer, ref state),
#endif
#if NET6_0_OR_GREATER
                DataType.DateOnly => ReadValueArray<DateOnly>(ref buffer, ref state),
                DataType.TimeOnly => ReadValueArray<TimeOnly>(ref buffer, ref state),
#endif
#if NET7_0_OR_GREATER
                DataType.Int128 => ReadValueArray<Int128>(ref buffer, ref state),
                DataType.UInt128 => ReadValueArray<UInt128>(ref buffer, ref state),
#endif
                _ => throw SerializationException($"Unsupported element type {dataType}."),
            };

            for (var i = 2; i < count; i++)
            {
                buffer.Skip();
            }

            state.Exit();

            return array;

            T[] ReadValueArray<T>(ref TReadBuffer buffer, ref DeserializeState state)
            {
                var formatter = _resolver.GetFormatter<TWriteBuffer, TReadBuffer, T[]>();
                T[] result = default!;
                formatter.Deserialize(ref buffer, ref state, ref result);
                return result;
            }
        }
    }

    private static MessagePackSerializationException SerializationException(string message) => new(message);
}
