using System;
using System.Text;

namespace SAIB.Cbor.Util
{
    /// <summary>Extension methods for <see cref="string"/>.</summary>
    public static class StringExtensions
    {
        /// <summary>Converts a string to bytes.</summary>
        /// <param name="str">The string to convert.</param>
        /// <param name="encoding">The encoding to use; the default is UTF-8.</param>
        /// <returns>The bytes of the string.</returns>
        public static ReadOnlySpan<byte> AsBinarySpan(this string str, Encoding? encoding = null)
        {
            Encoding actualEncoding = encoding ?? Encoding.UTF8;
            return actualEncoding.GetBytes(str);
        }

        /// <summary>Converts a string to bytes.</summary>
        /// <param name="str">The string to convert.</param>
        /// <param name="encoding">The encoding to use; the default is UTF-8.</param>
        /// <returns>The bytes of the string.</returns>
        public static ReadOnlyMemory<byte> AsBinaryMemory(this string str, Encoding? encoding = null)
        {
            Encoding actualEncoding = encoding ?? Encoding.UTF8;
            return actualEncoding.GetBytes(str);
        }
    }
}
