namespace CyberApp.Shared.DTO;

/// <summary>One row of the CSV audit log, exactly as stored (including its SHA-1 column).</summary>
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
    /// <summary>1-based physical line number in the CSV file (line 1 is the header).</summary>
    public int Line { get; set; }
    public long? Seq { get; set; }
    /// <summary>HashMismatch, SequenceGap, DuplicateSequence, MalformedRow or BadHeader.</summary>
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
