namespace PromptAnalyzer.Models;

public class GitCommit
{
    public string Hash { get; set; } = "";
    public string ShortHash { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTimeOffset Date { get; set; }
    public string Author { get; set; } = ""
    ;
    public List<string> ChangedFiles { get; set; } = [];

    public string DateStr => Date == DateTimeOffset.MinValue ? "" : Date.ToString("yyyy-MM-dd HH:mm");

    public void ApplyTimeZone(TimeInfo tz)
    {
        Date = Date.ToOffset(tz.Offset);
    }

    public override string ToString() => $"[{ShortHash}] {Message}";
}

public class TimeInfo
{
    public string Id { get; set; } = TimeZoneInfo.Local.Id;
    public TimeSpan Offset { get; set; } = TimeZoneInfo.Local.GetUtcOffset(DateTimeOffset.Now);

    public static TimeInfo FromId(string id)
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(id);
            var offset = tz.GetUtcOffset(DateTimeOffset.Now);
            return new TimeInfo { Id = id, Offset = offset };
        }
        catch
        {
            return new TimeInfo();
        }
    }
}
