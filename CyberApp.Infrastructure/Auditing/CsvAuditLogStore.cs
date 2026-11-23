using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Interfaces.Service;
using CyberApp.ApplicationService.Options;
using CyberApp.Shared.DTO;
using Microsoft.Extensions.Options;

namespace CyberApp.Infrastructure.Auditing;

/// <summary>
/// Append-only audit log in a CSV file (exercise 3, variant 3: CSV + SHA-1 of every entry in its own column).
///
/// <code>
/// Seq,TimestampUtc,User,Ip,Host,Action,Description,Result,Sha1
/// 7,2026-11-23T20:15:03.123Z,"jan.kowalski","10.0.0.5","","LOGIN_SUCCESS","Login successful.",SUCCESS,3f2a…(40 hex)
/// </code>
///
/// * <b>Sha1</b> is the SHA-1 of the exact text of the line in front of the final comma, i.e.
///   <c>sha1("7,2026-…,SUCCESS")</c> - anyone can recompute it with <c>sha1sum</c>.
/// * <b>Seq</b> is part of the hashed text, so a deleted row shows up as a gap in the sequence.
/// * Every record is exactly one physical line: user-controlled text is stripped of CR/LF/control characters
///   (log injection), quoted, and neutralised against spreadsheet formulas.
/// * The file is only ever appended to. There is no API that edits, deletes or disables logging.
///
/// Known limitation (by design of "a hash per row"): anybody who can write the file AND knows the format can
/// recompute SHA-1 for rows they changed, and rows removed from the very end cannot be detected.
/// </summary>
public sealed class CsvAuditLogStore : IAuditLogStore, IDisposable
{
    public const string Header = "Seq,TimestampUtc,User,Ip,Host,Action,Description,Result,Sha1";
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private long _lastSeq;
    private bool _initialized;

    public CsvAuditLogStore(IOptions<AuditLogOptions> options)
    {
        _path = Path.GetFullPath(options.Value.FilePath);
    }

    public void Dispose() => _gate.Dispose();

    // ------------------------------------------------------------------ write

    public async Task<AuditLogEntryDto> AppendAsync(AuditRecord record)
    {
        await _gate.WaitAsync();
        try
        {
            EnsureInitialized();

            var seq = _lastSeq + 1;
            var timestamp = record.TimestampUtc.ToUniversalTime();

            var body = string.Join(',',
                seq.ToString(CultureInfo.InvariantCulture),
                timestamp.ToString(TimestampFormat, CultureInfo.InvariantCulture),
                Quote(Clean(record.User, 254)),
                Quote(Clean(record.Ip, 64)),
                Quote(Clean(record.Host, 255)),
                Quote(Clean(record.Action, 64)),
                Quote(Clean(record.Description, 500)),
                Clean(record.Result, 16).Replace(',', '_'));

            var sha1 = Sha1Hex(body);
            var line = body + "," + sha1 + "\n";

            using (var stream = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.Read))
            {
                var bytes = new UTF8Encoding(false).GetBytes(line);
                await stream.WriteAsync(bytes);
                await stream.FlushAsync();
                stream.Flush(flushToDisk: true);
            }

            _lastSeq = seq;
            return TryParse(line.TrimEnd('\n'), out var parsed, out _) ? parsed! : throw new InvalidOperationException("Written audit row cannot be parsed.");
        }
        finally
        {
            _gate.Release();
        }
    }

    // ------------------------------------------------------------------ read

    public async Task<AuditLogPageDto> QueryAsync(AuditLogFilter filter, int page, int pageSize)
    {
        var rows = await ReadFilteredAsync(filter);
        rows.Reverse(); // newest first

        return new AuditLogPageDto
        {
            Total = rows.Count,
            Page = page,
            PageSize = pageSize,
            Items = rows.Skip((page - 1) * pageSize).Take(pageSize).Select(r => r.Entry).ToList()
        };
    }

    public async Task<(byte[] Content, int Rows)> ExportAsync(AuditLogFilter filter)
    {
        var rows = await ReadFilteredAsync(filter);

        // The original lines are exported unchanged, so the exported file can be verified against its Sha1 column too.
        var builder = new StringBuilder(Header).Append('\n');
        foreach (var row in rows)
            builder.Append(row.Raw).Append('\n');

        return (new UTF8Encoding(false).GetBytes(builder.ToString()), rows.Count);
    }

    public async Task<AuditVerificationDto> VerifyAsync()
    {
        await _gate.WaitAsync();
        try
        {
            EnsureInitialized();

            var findings = new List<AuditFindingDto>();
            var total = 0;
            long? previousSeq = null;
            var lineNo = 0;

            foreach (var line in ReadLinesShared())
            {
                lineNo++;

                if (lineNo == 1)
                {
                    if (line != Header)
                        findings.Add(Finding(1, null, "BadHeader", "The header row was changed or is missing."));
                    continue;
                }

                total++;

                if (!TryParse(line, out var entry, out var problem))
                {
                    findings.Add(Finding(lineNo, null, "MalformedRow", problem ?? "The row cannot be parsed."));
                    continue;
                }

                var body = line[..line.LastIndexOf(',')];
                if (!string.Equals(entry!.Sha1, Sha1Hex(body), StringComparison.Ordinal))
                {
                    findings.Add(Finding(lineNo, entry.Seq, "HashMismatch",
                        $"The SHA-1 stored for entry #{entry.Seq} does not match its content: the row was modified."));
                }

                if (previousSeq is null)
                {
                    if (entry.Seq != 1)
                        findings.Add(Finding(lineNo, entry.Seq, "SequenceGap",
                            $"The log starts at #{entry.Seq}; entries #1-#{entry.Seq - 1} are missing."));
                }
                else if (entry.Seq <= previousSeq)
                {
                    findings.Add(Finding(lineNo, entry.Seq, "DuplicateSequence",
                        $"Entry #{entry.Seq} follows #{previousSeq}: a row was duplicated, reordered or inserted."));
                }
                else if (entry.Seq != previousSeq + 1)
                {
                    findings.Add(Finding(lineNo, entry.Seq, "SequenceGap",
                        $"{entry.Seq - previousSeq - 1} entr{(entry.Seq - previousSeq - 1 == 1 ? "y" : "ies")} missing between #{previousSeq} and #{entry.Seq}: rows were deleted."));
                }

                previousSeq = entry.Seq;
            }

            return new AuditVerificationDto
            {
                IsIntact = findings.Count == 0,
                TotalRows = total,
                VerifiedAtUtc = DateTime.UtcNow,
                Findings = findings
            };
        }
        finally
        {
            _gate.Release();
        }
    }

    // ------------------------------------------------------------------ internals

    private async Task<List<ParsedRow>> ReadFilteredAsync(AuditLogFilter filter)
    {
        await _gate.WaitAsync();
        try
        {
            EnsureInitialized();

            var rows = new List<ParsedRow>();
            var lineNo = 0;
            foreach (var line in ReadLinesShared())
            {
                if (++lineNo == 1 || !TryParse(line, out var entry, out _))
                    continue;

                if (Matches(entry!, filter))
                    rows.Add(new ParsedRow(line, entry!));
            }

            return rows;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static bool Matches(AuditLogEntryDto e, AuditLogFilter f)
    {
        if (!string.IsNullOrWhiteSpace(f.User) &&
            e.User.IndexOf(f.User.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
            return false;
        if (f.FromUtc is { } from && e.TimestampUtc < from.ToUniversalTime())
            return false;
        if (f.ToUtc is { } to && e.TimestampUtc > to.ToUniversalTime())
            return false;
        if (!string.IsNullOrWhiteSpace(f.Action) &&
            e.Action.IndexOf(f.Action.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
            return false;
        if (!string.IsNullOrWhiteSpace(f.Result) &&
            !string.Equals(e.Result, f.Result.Trim(), StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    private IEnumerable<string> ReadLinesShared()
    {
        using var stream = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream, new UTF8Encoding(false));
        while (reader.ReadLine() is { } line)
            yield return line;
    }

    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        var directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        if (!File.Exists(_path) || new FileInfo(_path).Length == 0)
        {
            File.WriteAllText(_path, Header + "\n", new UTF8Encoding(false));
        }
        else
        {
            // A crash in the middle of a write may have left the last line without its newline.
            using (var stream = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
            {
                stream.Seek(-1, SeekOrigin.End);
                if (stream.ReadByte() != '\n')
                    stream.WriteByte((byte)'\n');
            }

            // Continue the sequence after the last well-formed row.
            foreach (var line in ReadLinesShared().Skip(1))
            {
                if (TryParse(line, out var entry, out _) && entry!.Seq > _lastSeq)
                    _lastSeq = entry.Seq;
            }
        }

        _initialized = true;
    }

    private static AuditFindingDto Finding(int line, long? seq, string kind, string detail) =>
        new() { Line = line, Seq = seq, Kind = kind, Detail = detail };

    /// <summary>Parses one physical line. Does not validate the hash.</summary>
    internal static bool TryParse(string line, out AuditLogEntryDto? entry, out string? problem)
    {
        entry = null;
        problem = null;

        var fields = SplitCsv(line);
        if (fields is null)
        {
            problem = "Unbalanced quotes.";
            return false;
        }

        if (fields.Count != 9)
        {
            problem = $"Expected 9 columns but found {fields.Count}.";
            return false;
        }

        if (!long.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var seq))
        {
            problem = "The sequence number is not a number.";
            return false;
        }

        if (!DateTime.TryParseExact(fields[1], TimestampFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var timestamp))
        {
            problem = "The timestamp has an invalid format.";
            return false;
        }

        entry = new AuditLogEntryDto
        {
            Seq = seq,
            TimestampUtc = DateTime.SpecifyKind(timestamp, DateTimeKind.Utc),
            User = fields[2],
            Ip = fields[3],
            Host = fields[4],
            Action = fields[5],
            Description = fields[6],
            Result = fields[7],
            Sha1 = fields[8]
        };
        return true;
    }

    /// <summary>RFC 4180 field splitter for a single line (quotes doubled inside quoted fields).</summary>
    private static List<string>? SplitCsv(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"' && current.Length == 0)
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        if (inQuotes)
            return null;

        fields.Add(current.ToString());
        return fields;
    }

    /// <summary>
    /// Makes user-controlled text safe for a one-line-per-record log: no line breaks or other control characters
    /// (log injection), no invisible formatting characters (bidi tricks), bounded length, and no leading
    /// spreadsheet-formula character.
    /// </summary>
    internal static string Clean(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        var builder = new StringBuilder(Math.Min(value.Length, maxLength));
        foreach (var c in value)
        {
            if (builder.Length >= maxLength)
                break;

            if (char.IsControl(c) || c is '\u2028' or '\u2029')
                builder.Append(' ');
            else if (char.GetUnicodeCategory(c) == UnicodeCategory.Format)
                builder.Append('?');
            else
                builder.Append(c);
        }

        var text = builder.ToString();
        if (text.Length > 0 && text[0] is '=' or '+' or '-' or '@')
            text = "'" + text;

        return text;
    }

    private static string Quote(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    internal static string Sha1Hex(string text) =>
        // SHA-1 is mandated by the exercise (variant 3); it is no longer collision resistant, see the report's conclusions.
        Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private sealed record ParsedRow(string Raw, AuditLogEntryDto Entry);
}
