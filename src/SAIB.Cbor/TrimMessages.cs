namespace SAIB.Cbor
{
    internal static class TrimMessages
    {
        internal const string Mapping = "Maps objects by reflection, which trimming can break. Use CborReader and CborWriter instead.";
        internal const string MappingCode = "Builds generic converters and compiled delegates at run time, which native AOT cannot do. Use CborReader and CborWriter instead.";
        internal const string DynamicObject = "CborValue types derive from DynamicObject, which needs run-time code generation.";
    }
}
