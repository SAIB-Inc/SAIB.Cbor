using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace SAIB.Cbor.Util
{
    /// <summary>Extension methods that compile delegates for methods.</summary>
    public static class MethodInfoExtensions
    {
        /// <summary>Compiles a delegate that calls a static method with the method's own parameters.</summary>
        /// <param name="methodInfo">The method to call.</param>
        /// <returns>A delegate that takes the method's parameters and calls the method.</returns>
        [RequiresDynamicCode(TrimMessages.MappingCode)]
        public static Delegate CreateDelegate(this MethodInfo methodInfo)
        {
            ParameterExpression[] parameters = methodInfo.GetParameters()
                .Select(p => Expression.Parameter(p.ParameterType, p.Name))
                .ToArray();

            MethodCallExpression body = Expression.Call(methodInfo, parameters);

            LambdaExpression lambda = Expression.Lambda(body, parameters);
            return lambda.Compile();
        }
    }
}
