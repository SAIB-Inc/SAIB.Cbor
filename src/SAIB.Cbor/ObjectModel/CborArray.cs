using SAIB.Cbor.Serialization;
using SAIB.Cbor.Serialization.Converters;
using SAIB.Cbor.Util;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;

namespace SAIB.Cbor.ObjectModel
{
    /// <summary>A CBOR array: an ordered list of data items.</summary>
    [RequiresDynamicCode(TrimMessages.DynamicObject)]
    public class CborArray : CborValue, ICollection<CborValue>, IComparable<CborArray>, IEquatable<CborArray>
    {
        /// <inheritdoc />
        public override CborValueType Type { get { return CborValueType.Array; } }
        private readonly List<CborValue> _values;

        /// <inheritdoc />
        public int Count => _values.Count;
        /// <inheritdoc />
        public bool IsReadOnly => false;
        /// <summary>The number of items the array can hold before it has to grow.</summary>
        public int Capacity
        {
            get => _values.Capacity;
            set => _values.Capacity = value;
        }

        /// <summary>Creates an empty array.</summary>
        public CborArray()
        {
            _values = new List<CborValue>();
        }

        /// <summary>Creates an array holding the given items.</summary>
        /// <param name="values">The items of the array; a null item becomes CBOR null.</param>
        public CborArray(params CborValue[] values)
            : this((IEnumerable<CborValue>)values)
        {
        }

        /// <summary>Creates an array holding the given items.</summary>
        /// <param name="values">The items of the array; a null item becomes CBOR null.</param>
        public CborArray(IEnumerable<CborValue> values)
        {
            _values = new List<CborValue>(values.Select(v => v ?? CborValue.Null));
        }

        /// <summary>Converts an array of data items to a CBOR array.</summary>
        /// <param name="values">The items of the array.</param>
        /// <returns>The new CBOR array.</returns>
        public static implicit operator CborArray(CborValue[] values)
        {
            return new CborArray(values);
        }

        /// <summary>The item at the given index.</summary>
        /// <param name="index">The zero-based index of the item.</param>
        public CborValue this[int index]
        {
            get { return _values[index]; }
            set { _values[index] = value; }
        }

        /// <inheritdoc />
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder("[");

            bool separator = false;

            foreach (CborValue value in _values)
            {
                if (separator)
                {
                    sb.Append(',');
                }

                separator = true;

                sb.Append(value ?? Null);
            }

            sb.Append(']');

            return sb.ToString();
        }

        /// <inheritdoc />
        public void Add(CborValue item)
        {
            _values.Add(item ?? Null);
        }

        /// <inheritdoc />
        public void Clear()
        {
            _values.Clear();
        }

        /// <inheritdoc />
        public bool Contains(CborValue item)
        {
            return _values.Contains(item ?? Null);
        }

        /// <inheritdoc />
        public void CopyTo(CborValue[] array, int arrayIndex)
        {
            _values.CopyTo(array, arrayIndex);
        }

        /// <inheritdoc />
        public bool Remove(CborValue item)
        {
            return _values.Remove(item);
        }

        /// <inheritdoc />
        public IEnumerator<CborValue> GetEnumerator()
        {
            return _values.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return _values.GetEnumerator();
        }

        /// <inheritdoc />
        public override int CompareTo(CborValue? other)
        {
            if (other == null)
            {
                return 1;
            }

            if (other is CborArray otherArray)
            {
                return CompareTo(otherArray);
            }

            return CompareTypeTo(other);
        }

        /// <inheritdoc />
        public int CompareTo(CborArray? other)
        {
            if (other == null)
            {
                return 1;
            }

            using var enumerator = GetEnumerator();
            using var otherEnumerator = other.GetEnumerator();
            while (true)
            {
                var hasNext = enumerator.MoveNext();
                var otherHasNext = otherEnumerator.MoveNext();
                if (!hasNext && !otherHasNext) { return 0; }
                if (!hasNext) { return -1; }
                if (!otherHasNext) { return 1; }

                var value = enumerator.Current;
                var otherValue = otherEnumerator.Current;
                var result = value.CompareTo(otherValue);
                if (result != 0) { return result; }
            }
        }

        /// <inheritdoc />
        public bool Equals(CborArray? other)
        {
            ArgumentNullException.ThrowIfNull(other);
            return _values.SequenceEqual(other._values);
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            if (obj == null || !(obj is CborArray value))
            {
                return false;
            }

            return Equals(value);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            int hash = 17;
            hash = 37 * hash + Type.GetHashCode();

            foreach (CborValue value in _values)
            {
                hash = 37 * hash + value.GetHashCode();
            }

            return hash;
        }

        /// <summary>Creates a CBOR array by converting each item of a collection to a data item; a null item becomes CBOR null.</summary>
        /// <typeparam name="T">The type of the items of the collection.</typeparam>
        /// <param name="collection">The collection to convert.</param>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The new CBOR array.</returns>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        public static CborArray FromCollection<T>(IEnumerable<T> collection, CborOptions? options = null)
        {
            options ??= CborOptions.Default;

            IEnumerable<CborValue> values = collection.Select(item => item == null ? CborValue.Null : CborValueConvert.ToValue(item, options));
            return new CborArray(values);
        }

        /// <summary>Converts the array to a collection of type T by writing it and reading it back with the converter of T.</summary>
        /// <typeparam name="T">The type of the collection to create.</typeparam>
        /// <param name="options">The options to use, or null for <see cref="CborOptions.Default"/>.</param>
        /// <returns>The collection holding the items of the array.</returns>
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        public T ToCollection<T>(CborOptions? options = null)
            where T : ICollection
        {
            options ??= CborOptions.Default;

            using ByteBufferWriter buffer = new ByteBufferWriter();
            ICborConverter<CborArray> cborArrayConverter = options.Registry.ConverterRegistry.Lookup<CborArray>();
            CborWriter writer = new CborWriter(buffer);
            cborArrayConverter.Write(ref writer, this);

            ICborConverter<T> objectConverter = options.Registry.ConverterRegistry.Lookup<T>();
            CborReader reader = new CborReader(buffer.WrittenSpan);
            return objectConverter.Read(ref reader);
        }
    }
}
