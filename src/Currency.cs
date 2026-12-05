using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace ConvertPlugin;

public sealed class RateCache
{
    public string Date { get; set; } = "";
    public DateTime FetchedUtc { get; set; }
    public Dictionary<string, double> Rates { get; set; } = new();
}

/// <summary>Daily ECB rates (via frankfurter.dev), cached on disk, refreshed in the background.</summary>
public sealed class CurrencyService
{
    const string Url = "https://api.frankfurter.dev/v1/latest?base=EUR";
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    readonly string cacheFile;
    int refreshing;
    DateTime lastAttemptUtc = DateTime.MinValue;

    public RateCache? Current { get; private set; }
    public event Action? Updated;

    public CurrencyService(string cacheDir)
    {
        Directory.CreateDirectory(cacheDir);
        cacheFile = Path.Combine(cacheDir, "rates.json");
        try
        {
            if (File.Exists(cacheFile))
                Current = JsonSerializer.Deserialize<RateCache>(File.ReadAllText(cacheFile));
            if (Current != null && Current.Rates.Count == 0) Current = null;
        }
        catch { Current = null; }
    }

    /// <summary>Maximum cache age in hours; 0 = never refresh automatically (only when nothing is cached).</summary>
    public int MaxAgeHours { get; set; } = 12;

    public bool IsStale =>
        Current == null ||
        (MaxAgeHours > 0 && DateTime.UtcNow - Current.FetchedUtc > TimeSpan.FromHours(MaxAgeHours));

    public void RefreshIfStale()
    {
        // at most one automatic attempt per minute, so failures (offline) do not cause a request per keystroke
        if (!IsStale || DateTime.UtcNow - lastAttemptUtc < TimeSpan.FromMinutes(1)) return;
        lastAttemptUtc = DateTime.UtcNow;
        _ = RefreshAsync();
    }

    public async Task<bool> RefreshAsync()
    {
        if (Interlocked.Exchange(ref refreshing, 1) == 1) return false;
        try
        {
            using var stream = await Http.GetStreamAsync(Url);
            using var doc = await JsonDocument.ParseAsync(stream);
            var root = doc.RootElement;
            var rates = new Dictionary<string, double> { ["EUR"] = 1.0 };
            foreach (var p in root.GetProperty("rates").EnumerateObject())
                if (p.Value.TryGetDouble(out var d) && d > 0) rates[p.Name.ToUpperInvariant()] = d;
            if (rates.Count < 5) return false;

            var cache = new RateCache
            {
                Date = root.TryGetProperty("date", out var dt) ? dt.GetString() ?? "" : "",
                FetchedUtc = DateTime.UtcNow,
                Rates = rates
            };
            Current = cache;
            try { File.WriteAllText(cacheFile, JsonSerializer.Serialize(cache)); } catch { }
            Updated?.Invoke();
            return true;
        }
        catch { return false; }
        finally { Interlocked.Exchange(ref refreshing, 0); }
    }
}
