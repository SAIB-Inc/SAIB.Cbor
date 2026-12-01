namespace SAIB.Cbor.ObjectModel
{
    /// <summary>The type of a CBOR data item.</summary>
    public enum CborValueType
    {
        /// <summary>The type is not defined.</summary>
        Undefined = 0,
        /// <summary>A map of data items.</summary>
        Object,
        /// <summary>An array of data items.</summary>
        Array,
        /// <summary>An unsigned integer.</summary>
        Positive,
        /// <summary>A negative integer.</summary>
        Negative,
        /// <summary>A single-precision floating-point number.</summary>
        Single,
        /// <summary>A double-precision floating-point number.</summary>
        Double,
        /// <summary>A decimal number.</summary>
        Decimal,
        /// <summary>A text string.</summary>
        String,
        /// <summary>A boolean.</summary>
        Boolean,
        /// <summary>The null value.</summary>
        Null,
        /// <summary>A byte string.</summary>
        ByteString
    }
}
