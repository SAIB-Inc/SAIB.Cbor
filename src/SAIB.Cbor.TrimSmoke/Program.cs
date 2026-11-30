using SAIB.Cbor.Serialization;
using SAIB.Cbor.Util;
using System;
using System.Buffers;

ArrayBufferWriter<byte> output = new ArrayBufferWriter<byte>();
CountingBufferWriter counter = new CountingBufferWriter();
CborWriter writer = new CborWriter(output);
Write(ref writer);
CborWriter countingWriter = new CborWriter(counter);
Write(ref countingWriter);

bool span = Read(new CborReader(output.WrittenSpan));
bool sequence = Read(new CborReader(new ReadOnlySequence<byte>(output.WrittenMemory)));
bool ok = span && sequence && counter.WrittenCount == output.WrittenCount;
Console.WriteLine(ok ? $"trim smoke OK {Convert.ToHexString(output.WrittenSpan)}" : "MISMATCH");
return ok ? 0 : 1;

static void Write(ref CborWriter writer)
{
    writer.WriteSemanticTag(258);
    writer.WriteBeginArray(-1);
    writer.WriteBeginMap(1);
    writer.WriteInt32(-2);
    writer.WriteByteString(new byte[] { 0, 1, 255 }.AsSpan());
    writer.WriteEndMap(1);
    writer.WriteString("trim");
    writer.WriteUInt64(ulong.MaxValue);
    writer.WriteEndArray(-1);
}

static bool Read(CborReader reader)
{
    if (!reader.TryReadSemanticTag(out ulong tag) || tag != 258)
        return false;
    reader.ReadBeginArray();
    if (reader.ReadSize() != -1)
        return false;
    reader.ReadBeginMap();
    if (reader.ReadSize() != 1 || reader.ReadInt32() != -2 || Convert.ToHexString(reader.ReadByteStringToArray()) != "0001FF")
        return false;
    CborReaderBookmark bookmark = reader.GetBookmark();
    reader.SkipDataItem();
    reader.ReturnToBookmark(bookmark);
    if (reader.ReadString() != "trim" || reader.ReadUInt64() != ulong.MaxValue)
        return false;
    if (reader.GetCurrentDataItemType() != CborDataItemType.Break)
        return false;
    reader.SkipDataItem();
    return !reader.DataAvailable;
}
