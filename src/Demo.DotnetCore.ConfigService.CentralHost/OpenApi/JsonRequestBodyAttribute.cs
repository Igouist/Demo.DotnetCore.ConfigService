namespace Demo.DotnetCore.ConfigService.CentralHost;

// 控制器透過 StrictJsonRequestReader 讀取請求本文，不經過模型繫結，所以 OpenAPI 無法自動推斷本文格式。
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
internal sealed class JsonRequestBodyAttribute : Attribute
{
    public JsonRequestBodyAttribute(Type requestType, string example)
    {
        RequestType = requestType;
        Example = example;
    }

    public Type RequestType { get; }

    public string Example { get; }
}
