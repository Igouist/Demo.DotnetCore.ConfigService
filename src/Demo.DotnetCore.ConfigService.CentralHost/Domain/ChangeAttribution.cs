namespace Demo.DotnetCore.ConfigService.CentralHost;

// POC-063：記錄誰變更了項目、為什麼變更。目前 ChangedBy 由呼叫端自行填寫；
// 日後接上登入機制時，可改由已驗證的身分產生，不需要改變儲存格式。
internal sealed record ChangeAttribution
{
    public const int MaxChangedByLength = 100;
    public const int MaxReasonLength = 500;

    private ChangeAttribution(string changedBy, string? reason)
    {
        ChangedBy = changedBy;
        Reason = reason;
    }

    public string ChangedBy { get; }

    public string? Reason { get; }

    public static bool IsValidChangedBy(string? candidate) =>
        Normalize(candidate) is { } normalized && IsWithin(normalized, MaxChangedByLength);

    public static bool IsValidReason(string? candidate) =>
        Normalize(candidate) is not { } normalized || IsWithin(normalized, MaxReasonLength);

    public static bool HasNoControlCharacters(string? candidate) =>
        candidate is null || !candidate.Any(char.IsControl);

    public static ChangeAttribution FromValidated(string? changedBy, string? reason) =>
        IsValidChangedBy(changedBy) && HasNoControlCharacters(changedBy)
            && IsValidReason(reason) && HasNoControlCharacters(reason)
            ? new ChangeAttribution(Normalize(changedBy)!, Normalize(reason))
            : throw new ArgumentException("The change attribution must be validated before construction.");

    // 還原已儲存的變更資訊；缺少 ChangedBy 代表資料列損毀，不是驗證錯誤。
    public static ChangeAttribution? FromStored(string? changedBy, string? reason) =>
        string.IsNullOrEmpty(changedBy) ? null : new ChangeAttribution(changedBy, reason);

    private static string? Normalize(string? candidate) =>
        string.IsNullOrWhiteSpace(candidate) ? null : candidate.Trim();

    private static bool IsWithin(string value, int maxLength) => value.Length <= maxLength;
}
