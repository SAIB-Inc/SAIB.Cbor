using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text;

namespace SAIB.Cbor.Util
{
    public static class ReadOnlySequenceExtensions
    {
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
