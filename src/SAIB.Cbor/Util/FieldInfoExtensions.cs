using System;
using System.Linq.Expressions;
using System.Reflection;

namespace SAIB.Cbor.Util
{
    /// <summary>Reads a member of a struct passed by reference.</summary>
    /// <typeparam name="T">The type of the struct.</typeparam>
    /// <typeparam name="TP">The type of the member.</typeparam>
    /// <param name="instance">The struct to read from.</param>
    /// <returns>The value of the member.</returns>
    public delegate TP StructMemberGetterDelegate<T, TP>(ref T instance);
    /// <summary>Writes a member of a struct passed by reference.</summary>
    /// <typeparam name="T">The type of the struct.</typeparam>
    /// <typeparam name="TP">The type of the member.</typeparam>
    /// <param name="instance">The struct to write to.</param>
    /// <param name="value">The value to write.</param>
    public delegate void StructMemberSetterDelegate<T, TP>(ref T instance, TP value);

    /// <summary>Extension methods that compile getters and setters for fields.</summary>
    public static class FieldInfoExtensions
    {
        /// <summary>Compiles a getter for a field.</summary>
        /// <typeparam name="T">The type of the object holding the field.</typeparam>
        /// <typeparam name="TP">The type of the field.</typeparam>
        /// <param name="fieldInfo">The field to read.</param>
        /// <returns>A delegate that reads the field of an instance.</returns>
        public static Func<T, TP> GenerateGetter<T, TP>(this FieldInfo fieldInfo)
        {
            ParameterExpression instanceParam = Expression.Parameter(typeof(T), "instance");
            return Expression.Lambda<Func<T, TP>>(
                Expression.Field(fieldInfo.IsStatic ? null : instanceParam, fieldInfo),
                instanceParam).Compile();
        }

        /// <summary>Compiles a setter for a field.</summary>
        /// <typeparam name="T">The type of the object holding the field.</typeparam>
        /// <typeparam name="TP">The type of the field.</typeparam>
        /// <param name="fieldInfo">The field to write.</param>
        /// <returns>A delegate that writes the field of an instance.</returns>
        public static Action<T, TP> GenerateSetter<T, TP>(this FieldInfo fieldInfo)
        {
            ParameterExpression instanceParam = Expression.Parameter(typeof(T), "instance");
            ParameterExpression valueParam = Expression.Parameter(typeof(TP), "value");

            return Expression.Lambda<Action<T, TP>>(
                Expression.Assign(
                    Expression.Field(
                        instanceParam,
                        fieldInfo),
                    valueParam),
                instanceParam, valueParam).Compile();
        }

        /// <summary>Compiles a getter for a field of a struct passed by reference.</summary>
        /// <typeparam name="T">The type of the struct holding the field.</typeparam>
        /// <typeparam name="TP">The type of the field.</typeparam>
        /// <param name="fieldInfo">The field to read.</param>
        /// <returns>A delegate that reads the field of a struct.</returns>
        public static StructMemberGetterDelegate<T, TP> GenerateStructGetter<T, TP>(this FieldInfo fieldInfo)
        {
            ParameterExpression instanceParam = Expression.Parameter(typeof(T).MakeByRefType(), "instance");
            return Expression.Lambda<StructMemberGetterDelegate<T, TP>>(
                Expression.Field(fieldInfo.IsStatic ? null : instanceParam, fieldInfo),
                instanceParam).Compile();
        }

        /// <summary>Compiles a setter for a field of a struct passed by reference.</summary>
        /// <typeparam name="T">The type of the struct holding the field.</typeparam>
        /// <typeparam name="TP">The type of the field.</typeparam>
        /// <param name="fieldInfo">The field to write.</param>
        /// <returns>A delegate that writes the field of a struct.</returns>
        public static StructMemberSetterDelegate<T, TP> GenerateStructSetter<T, TP>(this FieldInfo fieldInfo)
        {
            ParameterExpression instanceParam = Expression.Parameter(typeof(T).MakeByRefType(), "instance");
            ParameterExpression valueParam = Expression.Parameter(typeof(TP), "value");

            return Expression.Lambda<StructMemberSetterDelegate<T, TP>>(
                Expression.Assign(
                    Expression.Field(
                        instanceParam,
                        fieldInfo),
                    valueParam),
                instanceParam, valueParam).Compile();
        }
    }
}
