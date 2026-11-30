using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace SAIB.Cbor.Util
{
    public static class MethodInfoExtensions
    {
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
