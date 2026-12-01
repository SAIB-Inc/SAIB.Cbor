namespace SAIB.Cbor.Serialization
{
    /// <summary>The kinds of primitive data items, as encoded in the additional information of major type 7.</summary>
    public enum CborPrimitive
    {
        /// <summary>The boolean false.</summary>
        False = 20,
        /// <summary>The boolean true.</summary>
        True = 21,
        /// <summary>The null value.</summary>
        Null = 22,
        /// <summary>The undefined value.</summary>
        Undefined = 23,
        /// <summary>A simple value that follows in one byte.</summary>
        SimpleValue = 24,
        /// <summary>A half-precision floating-point number.</summary>
        HalfFloat = 25,
        /// <summary>A single-precision floating-point number.</summary>
        SingleFloat = 26,
        /// <summary>A double-precision floating-point number.</summary>
        DoubleFloat = 27,
        /// <summary>A decimal number.</summary>
        DecimalFloat = 28,
        /// <summary>The break marker that ends an indefinite-length item.</summary>
        Break = 31
    }
}
