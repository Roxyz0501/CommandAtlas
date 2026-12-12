using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CommandAtlas;

internal sealed class TranslationCache : IDisposable
{
    internal sealed record Entry(string Text, DateTime Expires);
    private readonly object gate = new();
    private readonly object disposeGate = new();
    private int failures;
    private readonly Dictionary<string, Entry> cache = [];
    // Memoize only the disk key, never the translation or its availability.
    private readonly Dictionary<string, string> catalogKeys = new(StringComparer.Ordinal);
    private int sourceChars;
    public void ResetCatalogKeys()
    {
        lock (gate) { catalogKeys.Clear(); sourceChars = 0; }
    }
    private readonly Dictionary<string, string> queued = [];
    private readonly HashSet<string> pending = [];
    private readonly Func<string[], CancellationToken, Task<string[]>> translate;
    private readonly string path;
    private CancellationTokenSource cancellation = new();
    private Task? worker;
    private DateTime next;
    private bool active, disposed;
    private int revision;
    public int Revision { get { lock (gate) return revision; } }
    public string FontText { get { lock (gate) return string.Concat(cache.Values.Select(x => x.Text)); } }
    public string Status { get; private set; } = "TranslationReady";
    internal bool IsIdle { get { lock (gate) return worker == null || worker.IsCompleted; } }
    private static string Key(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("google-ja-v1:" + text)));
    public TranslationCache(string path, Func<string[], CancellationToken, Task<string[]>> translate)
    {
        this.path = path; this.translate = translate;
        try
        {
            if (File.Exists(path) && new FileInfo(path).Length <= 4 * 1024 * 1024)
                foreach (var (key, value) in JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(path)) ?? [])
                    if (cache.Count < 512 && key.Length == 64 && value.Text.Length <= 4000 && value.Expires > DateTime.UtcNow) cache[key] = value;
            Trim();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NullReferenceException) { cache.Clear(); }
    }
    public void SetActive(bool value)
    {
        lock (gate)
        {
            if (disposed || active == value) return;
            active = value;
            if (!value) { queued.Clear(); cancellation.Cancel(); }

        }
    }
    public void BeginFrame() { lock (gate) queued.Clear(); }
    public string Get(string text, bool request)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;
        lock (gate)
        {
            if (!request && cache.Count == 0) return text;
            if (!catalogKeys.TryGetValue(text, out var key))
            {
                key = Key(text);
                if (catalogKeys.Count < 4096 && text.Length <= 2000 && sourceChars + text.Length <= 400000)
                {
                    catalogKeys.Add(text, key);
                    sourceChars += text.Length;
                }
            }
            if (cache.TryGetValue(key, out var cached) && cached.Expires > DateTime.UtcNow) return cached.Text;
            if (active && request && text.Length <= 2000 && !text.Any(c => c is >= '\u3040' and <= '\u30ff') && !pending.Contains(key) && queued.Count < 64)
                queued.TryAdd(key, text);
            return text;
        }
    }
    public void Pump()
    {
        lock (gate)
        {
            if (!active || disposed || failures >= 3 || !IsIdle || next > DateTime.UtcNow || queued.Count == 0) return;
            cancellation.Dispose(); cancellation = new();
            var selected = new List<KeyValuePair<string, string>>(); int length = 0;
            foreach (var item in queued)
            {
                if (selected.Count == 8 || length + item.Value.Length > 3500) break;
                selected.Add(item); length += item.Value.Length;
            }
            foreach (var item in selected) { queued.Remove(item.Key); pending.Add(item.Key); }
            var token = cancellation.Token;
            Status = "Translating";
            worker = Task.Run(async () =>
            {
                try
                {
                    var translated = await translate(selected.Select(x => x.Value).ToArray(), token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    if (translated.Length != selected.Count || translated.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 4000)) throw new InvalidDataException("Invalid translation batch");
                    string json;
                    lock (gate)
                    {
                        for (var i = 0; i < selected.Count; i++) cache[selected[i].Key] = new(translated[i], DateTime.UtcNow.AddDays(90));
                        Trim(); revision++; Status = "TranslationReady"; next = DateTime.UtcNow.AddSeconds(2);
                        json = JsonSerializer.Serialize(cache);
                    }
                    // Once accepted, finish the bounded atomic cache save even if the UI closes.
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                        await File.WriteAllTextAsync(path + ".tmp", json).ConfigureAwait(false);
                        File.Move(path + ".tmp", path, true);
                        lock (gate) failures = 0;
                    }
                    finally { try { File.Delete(path + ".tmp"); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
                }
                catch (OperationCanceledException) { lock (gate) Status = "TranslationReady"; }
                catch (Exception) { lock (gate) { next = DateTime.UtcNow.AddMinutes(5); failures++; Status = failures >= 3 ? "CacheStopped" : "TranslationFailed"; queued.Clear(); } }
                finally { lock (gate) foreach (var item in selected) pending.Remove(item.Key); }
            });
        }
    }
    private void Trim()
    {
        foreach (var item in cache.Where(x => x.Value.Expires <= DateTime.UtcNow).ToArray()) cache.Remove(item.Key);
        var size = cache.Values.Sum(x => x.Text.Length);
        foreach (var item in cache.OrderBy(x => x.Value.Expires).ToArray())
        {
            if (cache.Count <= 512 && size <= 400000) break;
            cache.Remove(item.Key); size -= item.Value.Text.Length;
        }
    }
    public void Retry() { lock (gate) { if (disposed) return; failures = 0; next = default; Status = "TranslationReady"; } }
    public void Dispose()
    {
        lock (disposeGate)
        {
            Task? running;
            lock (gate) { if (disposed) return; disposed = true; active = false; queued.Clear(); cancellation.Cancel(); running = worker; }
            // Worker starts on the pool and never dispatches onto the UI thread.
            running?.GetAwaiter().GetResult();
            cancellation.Dispose();
        }
    }
}
