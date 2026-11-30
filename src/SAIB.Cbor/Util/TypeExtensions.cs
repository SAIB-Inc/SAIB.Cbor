using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace SAIB.Cbor.Util
{
    public static class TypeExtensions
    {
        [RequiresUnreferencedCode(TrimMessages.Mapping)]
        public static object? GetDefaultValue(this Type type)
        {
            if (type.IsClass)
            {
                return null;
            }

            return Activator.CreateInstance(type);
        }

        public static bool IsAnonymous(this Type type)
        {
            return type.Namespace == null
                && type.IsSealed
                && type.BaseType == typeof(object)
                && !type.IsPublic
                && type.IsDefined(typeof(CompilerGeneratedAttribute), false);
        }

        public static bool IsStruct(this Type type)
        {
            return type.IsValueType && !type.IsPrimitive && !type.IsEnum;
        }
    }
}
