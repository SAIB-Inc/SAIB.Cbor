using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace SAIB.Cbor.Util
{
    /// <summary>Extension methods for <see cref="ReadOnlySequence{T}"/>.</summary>
    public static class ReadOnlySequenceExtensions
    {
        /// <summary>Returns the elements of a sequence as one span, copying them into a new array when the sequence has several segments.</summary>
        /// <typeparam name="T">The type of the elements.</typeparam>
        /// <param name="sequence">The sequence to read.</param>
        /// <returns>The elements of the sequence.</returns>
        [Obsolete("Copies a multi-segment sequence into a new array; read the sequence's segments instead.")]
        public static ReadOnlySpan<T> GetSpan<T>(this ReadOnlySequence<T> sequence)
        {
            if (sequence.IsSingleSegment)
            {
                return sequence.First.Span;
            }

            return sequence.ToArray();
        }
    }
}
