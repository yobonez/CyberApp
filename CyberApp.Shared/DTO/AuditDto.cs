namespace CyberApp.Shared.DTO;

public class AuditLogEntryDto
{
    public long Seq { get; set; }
    public DateTime TimestampUtc { get; set; }
    public string User { get; set; } = string.Empty;
    public string Ip { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public string Sha1 { get; set; } = string.Empty;
}

public class AuditLogPageDto
{
    public List<AuditLogEntryDto> Items { get; set; } = [];
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class AuditFindingDto
{
    public int Line { get; set; }
    public long? Seq { get; set; }
    public string Kind { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}

public class AuditVerificationDto
{
    public bool IsIntact { get; set; }
    public int TotalRows { get; set; }
    public DateTime VerifiedAtUtc { get; set; }
    public List<AuditFindingDto> Findings { get; set; } = [];
}