using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Demo.DotnetCore.ConfigService.CentralHost;

// POC-064：以一把共用的示範金鑰保護整個管理介面。這只是暫代，不是真正的身分驗證；
// 日後改接登入或 AD 時替換這個處理常式即可，授權原則維持不變。
internal static class ManagementApiKeyDefaults
{
    public const string Scheme = "ManagementApiKey";
    public const string Policy = "ManagementApi";
    public const string HeaderName = "X-Api-Key";
    public const string ConfigurationKey = "ManagementApi:ApiKey";
}

internal sealed class ManagementApiKeyOptions : AuthenticationSchemeOptions
{
    public string? ApiKey { get; set; }
}

internal sealed class ManagementApiKeyHandler : AuthenticationHandler<ManagementApiKeyOptions>
{
    private readonly CentralProblemDetailsWriter _problemDetailsWriter;

    public ManagementApiKeyHandler(
        IOptionsMonitor<ManagementApiKeyOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        CentralProblemDetailsWriter problemDetailsWriter)
        : base(options, logger, encoder) =>
        _problemDetailsWriter = problemDetailsWriter;

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var configuredKey = Options.ApiKey;
        if (string.IsNullOrEmpty(configuredKey))
        {
            // 沒有設定金鑰時讓管理介面維持關閉，而不是默默關掉保護。
            return Task.FromResult(AuthenticateResult.Fail("The management API key is not configured."));
        }

        if (!Request.Headers.TryGetValue(ManagementApiKeyDefaults.HeaderName, out var presented)
            || presented.Count != 1
            || !FixedTimeEquals(presented[0], configuredKey))
        {
            return Task.FromResult(AuthenticateResult.Fail("A valid management API key is required."));
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "management-api-key")],
            ManagementApiKeyDefaults.Scheme);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), ManagementApiKeyDefaults.Scheme)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        _problemDetailsWriter.WriteAsync(
            Context,
            new CentralProblemDescriptor(
                StatusCodes.Status401Unauthorized,
                "unauthorized",
                "A valid management API key is required."),
            Context.RequestAborted);

    // 先雜湊讓兩邊輸入等長，比較所花的時間就不會透露金鑰長度。
    private static bool FixedTimeEquals(string? presented, string configured) =>
        presented is not null
        && CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(presented)),
            SHA256.HashData(Encoding.UTF8.GetBytes(configured)));
}
