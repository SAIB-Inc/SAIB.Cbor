using System;
using System.Globalization;
using System.Linq;

namespace SAIB.Cbor.Tests.Extensions;

public static class ReadOnlySpanExtensions
{
    public static string BytesToHex(this ReadOnlySpan<byte> buffer)
    {
        return string.Concat(buffer.ToArray().Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
    }
}
