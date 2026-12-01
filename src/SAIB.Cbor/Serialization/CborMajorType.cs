namespace SAIB.Cbor.Serialization
{
    /// <summary>The major types of CBOR data items.</summary>
    public enum CborMajorType : byte
    {
        /// <summary>An unsigned integer.</summary>
        PositiveInteger = 0,
        /// <summary>A negative integer.</summary>
        NegativeInteger = 1,
        /// <summary>A byte string.</summary>
        ByteString = 2,
        /// <summary>A text string.</summary>
        TextString = 3,
        /// <summary>An array.</summary>
        Array = 4,
        /// <summary>A map.</summary>
        Map = 5,
        /// <summary>A semantic tag.</summary>
        SemanticTag = 6,
        /// <summary>A primitive: a boolean, null, undefined, a simple value, a floating-point number or a break.</summary>
        Primitive = 7,
        /// <summary>The highest major type, which is <see cref="Primitive"/>.</summary>
        Max = Primitive
    }
}
