#:property TreatWarningsAsErrors=true

using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

if (args.Length != 2)
{
    Console.Error.WriteLine("usage: dotnet run eng/pdbcheck.cs -- <dll> <pdb>");
    return 2;
}

const string RawUrl = "https://raw.githubusercontent.com/SAIB-Inc/SAIB.Cbor/";
Guid sourceLinkKind = new("CC110556-A091-4D38-9FEC-25AB9A351A6A");
Guid embeddedSourceKind = new("0E8A571B-6926-466E-B4AD-8AB04611F5FE");
bool ok = true;

void Check(string label, bool pass)
{
    Console.WriteLine($"{(pass ? "OK" : "FAIL")} {label}");
    ok &= pass;
}

bool IsMapped(string? url) =>
    url is not null
    && url.StartsWith(RawUrl, StringComparison.Ordinal)
    && url.EndsWith("/*", StringComparison.Ordinal)
    && url.Length == RawUrl.Length + 42
    && url[RawUrl.Length..^2].All(char.IsAsciiHexDigitLower);

using PEReader pe = new(File.OpenRead(args[0]));
using MetadataReaderProvider provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(args[1]));
MetadataReader pdb = provider.GetMetadataReader();

List<DebugDirectoryEntry> debug = pe.ReadDebugDirectory().ToList();
Check("deterministic", debug.Any(e => e.Type == DebugDirectoryEntryType.Reproducible));

bool idMatches = false;
if (pdb.DebugMetadataHeader is { } header)
{
    ReadOnlySpan<byte> id = header.Id.AsSpan();
    foreach (DebugDirectoryEntry entry in debug.Where(e => e.Type == DebugDirectoryEntryType.CodeView))
    {
        idMatches |= pe.ReadCodeViewDebugDirectoryData(entry).Guid == new Guid(id[..16])
            && entry.Stamp == BitConverter.ToUInt32(id[16..]);
    }
}

Check("pdb-id", idMatches);

byte[]? sourceLink = null;
foreach (CustomDebugInformationHandle handle in pdb.GetCustomDebugInformation(EntityHandle.ModuleDefinition))
{
    CustomDebugInformation info = pdb.GetCustomDebugInformation(handle);
    if (pdb.GetGuid(info.Kind) == sourceLinkKind)
    {
        sourceLink = pdb.GetBlobBytes(info.Value);
    }
}

List<string> prefixes = [];
bool mapped = false;
if (sourceLink is not null)
{
    try
    {
        using JsonDocument json = JsonDocument.Parse(sourceLink);
        mapped = true;
        foreach (JsonProperty map in json.RootElement.GetProperty("documents").EnumerateObject())
        {
            mapped &= map.Name.EndsWith('*') && IsMapped(map.Value.GetString());
            prefixes.Add(map.Name.TrimEnd('*'));
        }
    }
    catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
    {
        mapped = false;
    }
}

Check("sourcelink", mapped && prefixes.Count > 0);

bool documentsOk = pdb.Documents.Count > 0;
foreach (DocumentHandle handle in pdb.Documents)
{
    string name = pdb.GetString(pdb.GetDocument(handle).Name);
    bool embedded = pdb.GetCustomDebugInformation(handle)
        .Any(h => pdb.GetGuid(pdb.GetCustomDebugInformation(h).Kind) == embeddedSourceKind);
    bool generated = name.Replace('\\', '/').Contains("/obj/", StringComparison.Ordinal);
    documentsOk &= embedded || (!generated && prefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal)));
}

Check("documents", documentsOk);
return ok ? 0 : 1;
