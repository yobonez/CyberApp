using System.Security.Cryptography;
using System.Text;
using CyberApp.ApplicationService.Audit;
using CyberApp.ApplicationService.Options;
using CyberApp.Infrastructure.Auditing;
using Microsoft.Extensions.Options;

namespace CyberApp.Tests.Unit;

public sealed class CsvAuditLogStoreTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"audit-{Guid.NewGuid():N}.csv");

    public void Dispose()
    {
        try { File.Delete(_path); } catch (Exception) { /* ignore */ }
    }

    private CsvAuditLogStore NewStore() =>
        new(Options.Create(new AuditLogOptions { FilePath = _path, ResolveHostnames = false }));

    private static AuditRecord Record(string description = "Login successful.", string user = "jan", string action = "LOGIN_SUCCESS", string result = "SUCCESS", DateTime? at = null) =>
        new(at ?? DateTime.UtcNow, user, "10.0.0.5", "", action, description, result);

    private async Task<CsvAuditLogStore> SeedAsync(int rows)
    {
        var store = NewStore();
        for (var i = 1; i <= rows; i++)
            await store.AppendAsync(Record($"entry number {i}"));
        return store;
    }

    private string[] Lines() => File.ReadAllLines(_path);

    private void WriteLines(IEnumerable<string> lines) => File.WriteAllText(_path, string.Join("\n", lines) + "\n");

    // ------------------------------------------------------------------ format

    [Fact]
    public async Task Rows_have_nine_columns_and_the_last_one_is_the_sha1_of_the_rest_of_the_line()
    {
        await SeedAsync(3);
        var lines = Lines();

        Assert.Equal("Seq,TimestampUtc,User,Ip,Host,Action,Description,Result,Sha1", lines[0]);
        Assert.Equal(4, lines.Length);

        foreach (var line in lines.Skip(1))
        {
            var cut = line.LastIndexOf(',');
            var body = line[..cut];
            var expected = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
            Assert.Equal(expected, line[(cut + 1)..]);
            Assert.Equal(40, expected.Length);
        }

        Assert.StartsWith("1,", lines[1]);
        Assert.StartsWith("3,", lines[3]);
    }

    [Fact]
    public async Task Untouched_log_verifies_as_intact()
    {
        var store = await SeedAsync(25);
        var result = await store.VerifyAsync();

        Assert.True(result.IsIntact);
        Assert.Equal(25, result.TotalRows);
        Assert.Empty(result.Findings);
    }

    [Fact]
    public async Task Empty_log_is_intact()
    {
        var result = await NewStore().VerifyAsync();
        Assert.True(result.IsIntact);
        Assert.Equal(0, result.TotalRows);
    }

    // ------------------------------------------------------------------ tamper detection

    [Fact]
    public async Task Changing_a_row_is_detected_and_pinpointed()
    {
        var store = await SeedAsync(10);
        var lines = Lines();
        lines[5] = lines[5].Replace("entry number 5", "entry number FIVE");
        WriteLines(lines);

        var result = await store.VerifyAsync();

        Assert.False(result.IsIntact);
        var finding = Assert.Single(result.Findings);
        Assert.Equal("HashMismatch", finding.Kind);
        Assert.Equal(6, finding.Line);   // header is line 1, entry #5 is line 6
        Assert.Equal(5, finding.Seq);
    }

    [Fact]
    public async Task Deleting_a_row_in_the_middle_is_detected_as_a_sequence_gap()
    {
        var store = await SeedAsync(10);
        WriteLines(Lines().Where((_, i) => i != 4)); // removes entry #4

        var result = await store.VerifyAsync();

        Assert.False(result.IsIntact);
        var finding = Assert.Single(result.Findings);
        Assert.Equal("SequenceGap", finding.Kind);
        Assert.Equal(5, finding.Seq);
        Assert.Contains("#3", finding.Detail);
    }

    [Fact]
    public async Task Deleting_the_first_rows_is_detected()
    {
        var store = await SeedAsync(5);
        WriteLines(Lines().Where((_, i) => i is 0 or > 2));  // removes #1 and #2

        var result = await store.VerifyAsync();

        Assert.False(result.IsIntact);
        Assert.Contains(result.Findings, f => f.Kind == "SequenceGap" && f.Seq == 3);
    }

    [Fact]
    public async Task Duplicated_or_reordered_rows_are_detected()
    {
        var store = await SeedAsync(5);
        var lines = Lines().ToList();
        lines.Insert(4, lines[2]); // a copy of entry #2 after #3
        WriteLines(lines);

        var result = await store.VerifyAsync();

        Assert.False(result.IsIntact);
        Assert.Contains(result.Findings, f => f.Kind == "DuplicateSequence");
    }

    [Fact]
    public async Task A_forged_row_with_a_wrong_hash_is_detected()
    {
        var store = await SeedAsync(3);
        var lines = Lines().ToList();
        lines.Add("4,2026-01-01T00:00:00.000Z,\"mallory\",\"1.2.3.4\",\"\",\"LOGIN_SUCCESS\",\"forged\",SUCCESS," + new string('0', 40));
        WriteLines(lines);

        var result = await store.VerifyAsync();

        Assert.Contains(result.Findings, f => f.Kind == "HashMismatch" && f.Seq == 4);
    }

    [Fact]
    public async Task A_malformed_row_and_a_changed_header_are_reported()
    {
        var store = await SeedAsync(3);
        var lines = Lines().ToList();
        lines[0] = "Seq,Time,User";
        lines[2] = "this is not a log row";
        WriteLines(lines);

        var result = await store.VerifyAsync();

        Assert.Contains(result.Findings, f => f.Kind == "BadHeader" && f.Line == 1);
        Assert.Contains(result.Findings, f => f.Kind == "MalformedRow" && f.Line == 3);
    }

    // ------------------------------------------------------------------ log injection

    [Fact]
    public async Task Line_breaks_in_user_data_cannot_forge_additional_entries()
    {
        var store = NewStore();
        var entry = await store.AppendAsync(Record(
            description: "bad\r\n999,2026-01-01T00:00:00.000Z,\"admin\",\"\",\"\",\"LOGIN_SUCCESS\",\"forged\",SUCCESS," + new string('a', 40),
            user: "evil\nuser"));

        var lines = Lines();
        Assert.Equal(2, lines.Length);                 // header + exactly one record
        Assert.DoesNotContain('\n', entry.Description);
        Assert.DoesNotContain('\r', entry.Description);
        Assert.DoesNotContain('\n', entry.User);
        Assert.True((await store.VerifyAsync()).IsIntact);
    }

    [Theory]
    [InlineData("=HYPERLINK(\"http://evil\")")]
    [InlineData("+cmd|' /C calc'!A0")]
    [InlineData("-2+3")]
    [InlineData("@SUM(A1)")]
    public async Task Spreadsheet_formulas_are_neutralised(string payload)
    {
        var store = NewStore();
        var entry = await store.AppendAsync(Record(description: payload, user: payload));

        Assert.StartsWith("'", entry.Description);
        Assert.StartsWith("'", entry.User);
        Assert.True((await store.VerifyAsync()).IsIntact);
    }

    [Fact]
    public async Task Quotes_commas_and_unicode_round_trip()
    {
        var store = NewStore();
        var entry = await store.AppendAsync(Record(description: "she said \"hi\", then left — zażółć gęślą jaźń", user: "ł,ukasz"));

        var page = await store.QueryAsync(new AuditLogFilter(), 1, 10);
        var read = Assert.Single(page.Items);
        Assert.Equal(entry.Description, read.Description);
        Assert.Equal("ł,ukasz", read.User);
        Assert.True((await store.VerifyAsync()).IsIntact);
    }

    [Fact]
    public async Task Invisible_formatting_characters_and_overlong_values_are_cleaned()
    {
        var store = NewStore();
        var entry = await store.AppendAsync(Record(description: "abc‮def" + new string('x', 2000)));

        Assert.DoesNotContain('‮', entry.Description);
        Assert.True(entry.Description.Length <= 500);
    }

    // ------------------------------------------------------------------ viewer / export / persistence

    [Fact]
    public async Task Query_filters_by_user_action_result_and_time_and_returns_newest_first()
    {
        var store = NewStore();
        var t0 = new DateTime(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);
        await store.AppendAsync(Record("a", "jan", "LOGIN_SUCCESS", "SUCCESS", t0));
        await store.AppendAsync(Record("b", "ewa", "LOGIN_FAILED", "FAILURE", t0.AddHours(1)));
        await store.AppendAsync(Record("c", "jan", "LOGIN_FAILED", "FAILURE", t0.AddHours(2)));
        await store.AppendAsync(Record("d", "jan", "LOGOUT", "SUCCESS", t0.AddHours(3)));

        var all = await store.QueryAsync(new AuditLogFilter(), 1, 10);
        Assert.Equal(new[] { 4L, 3, 2, 1 }, all.Items.Select(i => i.Seq));

        Assert.Equal(3, (await store.QueryAsync(new AuditLogFilter(User: "jan"), 1, 10)).Total);
        Assert.Equal(2, (await store.QueryAsync(new AuditLogFilter(Action: "LOGIN_FAILED"), 1, 10)).Total);
        Assert.Equal(2, (await store.QueryAsync(new AuditLogFilter(Result: "failure"), 1, 10)).Total);
        Assert.Equal(2, (await store.QueryAsync(new AuditLogFilter(FromUtc: t0.AddHours(1), ToUtc: t0.AddHours(2)), 1, 10)).Total);

        var page2 = await store.QueryAsync(new AuditLogFilter(), 2, 3);
        Assert.Single(page2.Items);
        Assert.Equal(4, page2.Total);
    }

    [Fact]
    public async Task Export_keeps_the_original_rows_so_it_can_be_verified_offline()
    {
        var store = await SeedAsync(6);
        var (content, rows) = await store.ExportAsync(new AuditLogFilter());
        Assert.Equal(6, rows);

        var exportPath = Path.Combine(Path.GetTempPath(), $"export-{Guid.NewGuid():N}.csv");
        try
        {
            await File.WriteAllBytesAsync(exportPath, content);
            var exported = new CsvAuditLogStore(Options.Create(new AuditLogOptions { FilePath = exportPath }));
            Assert.True((await exported.VerifyAsync()).IsIntact);
        }
        finally
        {
            File.Delete(exportPath);
        }
    }

    [Fact]
    public async Task Sequence_continues_after_a_restart()
    {
        await SeedAsync(3);

        var restarted = NewStore();
        var entry = await restarted.AppendAsync(Record("after restart"));

        Assert.Equal(4, entry.Seq);
        Assert.True((await restarted.VerifyAsync()).IsIntact);
    }

    [Fact]
    public async Task Parallel_writers_produce_a_gap_free_intact_log()
    {
        var store = NewStore();
        await Task.WhenAll(Enumerable.Range(0, 60).Select(i => store.AppendAsync(Record($"parallel {i}"))));

        var result = await store.VerifyAsync();
        Assert.True(result.IsIntact, string.Join(";", result.Findings.Select(f => f.Detail)));
        Assert.Equal(60, result.TotalRows);
    }
}
