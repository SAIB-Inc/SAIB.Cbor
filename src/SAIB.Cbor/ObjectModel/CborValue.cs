using SAIB.Cbor.Serialization;
using SAIB.Cbor.Serialization.Converters;
using SAIB.Cbor.Util;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Dynamic;
using System.Globalization;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>Base class of all CBOR data items; it can be compared, tested for equality and used as a dynamic object.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public abstract class CborValue : DynamicObject, IComparable<CborValue>, IEquatable<CborValue>
    {
        /// <summary>The type of the data item.</summary>
        public abstract CborValueType Type { get; }
        /// <summary>The semantic tag attached to the data item, or null when it has none.</summary>
        public ulong? SemanticTag { get; internal set; }

        private static readonly CborNull s_Null = new CborNull();
        /// <summary>The shared CBOR null value.</summary>
        public static CborNull Null { get; } = s_Null;

        /// <summary>Converts the data item to the requested type; a conversion that is not supported fails with an exception.</summary>
        /// <typeparam name="T">The type to convert to.</typeparam>
        /// <returns>The value converted to T.</returns>
        public virtual T Value<T>()
        {
            throw new NotSupportedException(
                string.Format(CultureInfo.InvariantCulture, "type {0} not supported in {1}", typeof(T).Name, GetType().Name));
        }

        /// <summary>Converts a string to a CBOR data item.</summary>
        /// <param name="value">The text to convert; null becomes CBOR null.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(string? value)
        {
            return value == null ? (CborValue)Null : (CborString)value;
        }

        /// <summary>Converts a character to a CBOR data item.</summary>
        /// <param name="value">The character to convert; it becomes a text string.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(char value)
        {
            return (CborString)value;
        }

        /// <summary>Converts a double to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(double value)
        {
            return (CborDouble)value;
        }

        /// <summary>Converts a single-precision number to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(float value)
        {
            return (CborSingle)value;
        }

        /// <summary>Converts a decimal to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(decimal value)
        {
            return (CborDecimal)value;
        }

        /// <summary>Converts a signed byte to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(sbyte value)
        {
            return value >= 0 ? (CborValue)(CborPositive)(ulong)value : (CborNegative)(long)value;
        }

        /// <summary>Converts a byte to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(byte value)
        {
            return (CborPositive)(ulong)value;
        }

        /// <summary>Converts an integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(int value)
        {
            return value >= 0 ? (CborValue)(CborPositive)(ulong)value : (CborNegative)(long)value;
        }

        /// <summary>Converts an unsigned integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(uint value)
        {
            return (CborPositive)(ulong)value;
        }

        /// <summary>Converts a short integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(short value)
        {
            return value >= 0 ? (CborValue)(CborPositive)(ulong)value : (CborNegative)(long)value;
        }

        /// <summary>Converts an unsigned short integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(ushort value)
        {
            return (CborPositive)(ulong)value;
        }

        /// <summary>Converts a long integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(long value)
        {
            return value >= 0 ? (CborValue)(CborPositive)(ulong)value : (CborNegative)value;
        }

        /// <summary>Converts an unsigned long integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(ulong value)
        {
            return (CborPositive)value;
        }

        /// <summary>Converts a boolean to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(bool value)
        {
            return (CborBoolean)value;
        }

        /// <summary>Converts an array of items to a CBOR data item.</summary>
        /// <param name="values">The items of the array.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(CborValue[] values)
        {
            return new CborArray(values);
        }

        /// <summary>Converts a dictionary to a CBOR data item.</summary>
        /// <param name="pairs">The pairs of the map; null becomes CBOR null.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(Dictionary<CborValue, CborValue> pairs)
        {
            return pairs == null ? (CborValue)Null : new CborObject(pairs);
        }

        /// <summary>Converts bytes to a CBOR data item.</summary>
        /// <param name="value">The bytes to convert.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(ReadOnlyMemory<byte> value)
        {
            return new CborByteString(value);
        }

        /// <summary>Converts bytes to a CBOR data item.</summary>
        /// <param name="value">The bytes to convert; they are copied.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static implicit operator CborValue(ReadOnlySpan<byte> value)
        {
            return new CborByteString(value.ToArray());
        }

        /// <inheritdoc />
        public bool Equals(CborValue? other)
        {
            return Equals((object?)other);
        }

        /// <summary>Compares the data type of this item with the data type of another item.</summary>
        /// <param name="other">The item to compare with.</param>
        /// <returns>A negative, zero or positive number when the data type is less than, equal to or greater than the other's; 1 when the other item is null.</returns>
        public int CompareTypeTo(CborValue other)
        {
            return other == null ? 1 : Type.CompareTo(other.Type);
        }

        /// <inheritdoc />
        public abstract int CompareTo(CborValue? other);
        /// <inheritdoc />
        public abstract override bool Equals(object? obj);
        /// <inheritdoc />
        public abstract override int GetHashCode();
    }

    /// <summary>Converts .NET values to CBOR data items.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public static class CborValueConvert
    {
        /// <summary>Converts a string to a CBOR data item.</summary>
        /// <param name="value">The text to convert; null becomes CBOR null.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(string? value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a character to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(char value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a double to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(double value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a single-precision number to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(float value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a decimal to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(decimal value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a signed byte to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(sbyte value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a byte to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(byte value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts an integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(int value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts an unsigned integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(uint value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a short integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(short value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts an unsigned short integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(ushort value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a long integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(long value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts an unsigned long integer to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(ulong value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts a boolean to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(bool value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts an array of items to a CBOR data item.</summary>
        /// <param name="values">The items of the array.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(CborValue[] values, CborOptions? options = null)
        {
            return values;
        }

        /// <summary>Converts a dictionary to a CBOR data item.</summary>
        /// <param name="pairs">The pairs of the map; null becomes CBOR null.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(Dictionary<CborValue, CborValue> pairs, CborOptions? options = null)
        {
            return pairs;
        }

        /// <summary>Converts bytes to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(ReadOnlyMemory<byte> value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts bytes to a CBOR data item.</summary>
        /// <param name="value">The value to convert.</param>
        /// <param name="options">Not used for this type.</param>
        /// <returns>The CBOR data item for the value.</returns>
        public static CborValue ToValue(ReadOnlySpan<byte> value, CborOptions? options = null)
        {
            return value;
        }

        /// <summary>Converts an object to a CBOR data item by writing it with its registered converter and reading it back.</summary>
        /// <param name="value">The object to convert.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The CBOR data item for the object.</returns>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        public static CborValue ToValue(object value, CborOptions? options = null)
        {
            options ??= CborOptions.Default;

            using ByteBufferWriter buffer = new ByteBufferWriter();
            ICborConverter converter = options.Registry.ConverterRegistry.Lookup(value.GetType());
            CborWriter writer = new CborWriter(buffer);
            converter.Write(ref writer, value);

            ICborConverter<CborValue> cborValueConverter = options.Registry.ConverterRegistry.Lookup<CborValue>();
            CborReader reader = new CborReader(buffer.WrittenSpan);
            return cborValueConverter.Read(ref reader);
        }
    }
}
