using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Demo.DotnetCore.ConfigService.CentralHost;

// 只標示受管理授權原則保護的操作，讓 Swagger UI 只在這些操作送出 X-Api-Key。
internal sealed class ManagementApiKeyOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var requiresKey = context.MethodInfo.DeclaringType?
            .GetCustomAttributes<AuthorizeAttribute>()
            .Concat(context.MethodInfo.GetCustomAttributes<AuthorizeAttribute>())
            .Any(static attribute => attribute.Policy == ManagementApiKeyDefaults.Policy) ?? false;
        if (!requiresKey)
        {
            return;
        }

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(ManagementApiKeyDefaults.Scheme, context.Document)] = []
        });
    }
}
