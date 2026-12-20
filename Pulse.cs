// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Net.WebSockets;
using System.Threading;
using System.Text;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using D = System.Collections.Generic.Dictionary<string, object>;
class Pulse
{
    static JavaScriptSerializer json = new JavaScriptSerializer();
    static D data; static DateTime stamp;
    static string root = Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex"), "sessions");

    static readonly object gate = new object();
    static HashSet<string> pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static Dictionary<string, long> positions = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    static FileSystemWatcher watcher;
    static bool scan = true;
    static DateTime allowed = DateTime.MinValue;
    static void Mark(string path)
    {
        lock (gate)
            pending.Add(path);
    }
    static void Watch()
    {
        watcher = new FileSystemWatcher(root, "*.jsonl")
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite,
            InternalBufferSize = 32768
        };
        watcher.Created += (o, e) => Mark(e.FullPath);
        watcher.Changed += (o, e) => Mark(e.FullPath);
        watcher.Renamed += (o, e) => Mark(e.FullPath);
        watcher.Error += (o, e) => { lock (gate) scan = true; };
        watcher.EnableRaisingEvents = true;
    }
    static void Parse(string line)
    {
        if (!line.StartsWith("{") || !line.Contains("\"token_count\""))
            return;
        try
        {
            var e = json.Deserialize<D>(line);
            var p = (D)e["payload"];
            if (S(p, "type") != "token_count") return;
            var t = DateTimeOffset.Parse((string)e["timestamp"]).UtcDateTime;
            var r = Obj(p, "rate_limits");
            if ((string)p["type"] != "token_count" || r == null || (r.ContainsKey("limit_id") && (string)r["limit_id"] != "codex") || (Obj(r, "primary") == null && Obj(r, "secondary") == null))
                return;
            if (t >= stamp)
            {
                stamp = t;
                data = r;
            }
        }
        catch (ArgumentException) { }
        catch (Exception) { }
    }
    static void Tail(string path)
    {
        try
        {
            using (var s = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long end = s.Length, start;
                if (!positions.TryGetValue(path, out start) || start > end)
                    start = Math.Max(0, end - 2097152);
                s.Position = start;
                byte[] buf = new byte[32768];
                using (var line = new MemoryStream())
                {
                    while (s.Position < end)
                    {
                        int n = s.Read(buf, 0, (int)Math.Min(end - s.Position, buf.Length));
                        if (n == 0)
                            break;
                        int offset = 0;
                        for (int i = 0; i < n; i++)
                            if (buf[i] == 10)
                            {
                                if (line.Length <= 2097152)
                                {
                                    line.Write(buf, offset, i - offset);
                                    Parse(Encoding.UTF8.GetString(line.GetBuffer(), 0, (int)line.Length));
                                }
                                line.SetLength(0);
                                offset = i + 1;
                                start = s.Position - n + offset;
                            }
                        if (line.Length <= 2097152)
                            line.Write(buf, offset, n - offset);
                    }
                    positions[path] = start;
                    lengths[path] = end;
                }
            }
        }
        catch (FileNotFoundException) { positions.Remove(path); }
        catch (DirectoryNotFoundException) { positions.Remove(path); }
        catch (IOException) { Mark(path); }
        catch (UnauthorizedAccessException) { }
    }
    // Windows may defer LastWriteTime and watcher events while Codex holds a log open.
    static readonly Dictionary<string, long> lengths = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
    static DateTime nextSizeCheck = DateTime.MinValue;
    static void CheckLengths()
    {
        foreach (var item in lengths.ToArray())
        {
            try
            {
                using (var stream = File.Open(item.Key, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    if (stream.Length != item.Value)
                        Mark(item.Key);
            }
            catch (FileNotFoundException) { lengths.Remove(item.Key); positions.Remove(item.Key); }
            catch (DirectoryNotFoundException) { lengths.Remove(item.Key); positions.Remove(item.Key); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
    static bool Read()
    {
        if (DateTime.UtcNow < allowed)
            return false;
        if (DateTime.UtcNow >= nextSizeCheck)
        {
            CheckLengths();
            nextSizeCheck = DateTime.UtcNow.AddMinutes(1);
        }
        HashSet<string> batch;
        bool full;
        lock (gate)
        {
            if (!scan && pending.Count == 0)
                return false;
            full = scan;
            scan = false;
            batch = pending;
            pending = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
        allowed = nextSizeCheck = DateTime.UtcNow.AddMinutes(1);
        if (full)
        {
            try
            {
                if (watcher == null || !watcher.EnableRaisingEvents)
                    Watch();
                foreach (var f in new DirectoryInfo(root).EnumerateFiles("*.jsonl", SearchOption.AllDirectories).OrderByDescending(x => x.LastWriteTimeUtc).Take(20))
                {
                    Tail(f.FullName);
                    batch.Remove(f.FullName);
                }
            }
            catch (Exception) { lock (gate) scan = true; }
        }
        foreach (string path in batch)
            Tail(path);
        return true;
    }
    static System.Threading.Tasks.Task<D> refresh;
    static bool failed;
    static string client = null;
    static System.Diagnostics.Process Launch(string file, string args)
    {
        var info = new System.Diagnostics.ProcessStartInfo(file, args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };
        var p = System.Diagnostics.Process.Start(info);
        p.BeginErrorReadLine();
        return p;
    }
    static D Reply(System.Diagnostics.Process p, int id)
    {
        var codec = new JavaScriptSerializer();
        string line;
        while ((line = p.StandardOutput.ReadLine()) != null)
        {
            var msg = codec.Deserialize<D>(line);
            if (!msg.ContainsKey("id") || Convert.ToInt32(msg["id"]) != id)
                continue;
            return (D)msg["result"];
        }
        throw new EndOfStreamException();
    }
    static D Fetch()
    {
        try
        {
            if (!File.Exists(client))
            {
                using (var ps = Launch(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"), "-NoProfile -NonInteractive -Command \"(Get-AppxPackage OpenAI.Codex | Select-Object -First 1).InstallLocation\""))
                {
                    if (!ps.WaitForExit(5000))
                    {
                        ps.Kill();
                        return null;
                    }
                    var dir = ps.StandardOutput.ReadToEnd().Trim();
                    if (!Path.IsPathRooted(dir))
                        return null;
                    client = Path.Combine(dir, @"app\resources\codex.exe");
                }
            }
            using (var p = Launch(client, "app-server"))
            using (var timeout = new Timer(_ => { try { if (!p.HasExited) p.Kill(); } catch { } }, null, 12000, Timeout.Infinite))
            {
                try
                {
                    var input = p.StandardInput;
                    input.AutoFlush = true;
                    input.WriteLine("{\"id\":1,\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"codex_pulse\",\"version\":\"1.0.0\"}}}");
                    Reply(p, 1);
                    input.WriteLine("{\"method\":\"initialized\"}");
                    input.WriteLine("{\"id\":2,\"method\":\"account/rateLimits/read\",\"params\":{}}");
                    var result = Reply(p, 2);
                    if (Obj(result, "rateLimits") == null)
                        return null;
                    if (wantStats)
                        try
                        {
                            input.WriteLine("{\"id\":3,\"method\":\"account/usage/read\",\"params\":{}}");
                            result["extra"] = Reply(p, 3);
                        }
                        catch { }
                    return result;
                }
                finally { try { p.StandardInput.Close(); if (!p.WaitForExit(1500)) p.Kill(); } catch { } }
            }
        }
        catch { return null; }
    }

    static D Obj(D d, string k)
    {
        return d != null && d.ContainsKey(k) ? d[k] as D : null;
    }
    static string S(D d, string k, string fallback = "")
    {
        return d != null && d.ContainsKey(k) && d[k] != null ? d[k].ToString() : fallback;
    }
    static long Num(D d, string k, long fallback = -1)
    {
        long x;
        return long.TryParse(S(d, k), out x) ? x : fallback;
    }
    static D remote, groups, usage;
    static DateTime synced, attempt;
    static Dictionary<string, D> prefs = new Dictionary<string, D>();
    static bool wantStats, usageFailed;
    static DateTime usageSynced;
    static bool HasStats(D d)
    {
        return S(d, "view") == "stats" || S(d, "view") == "daily";
    }
    static void Start()
    {
        if (refresh != null) return;
        wantStats = prefs.Values.Any(HasStats);
        failed = false;
        attempt = DateTime.UtcNow;
        refresh = System.Threading.Tasks.Task.Run(new Func<D>(Fetch));
    }
    static readonly Dictionary<string,string> actions = new Dictionary<string,string>();
    static D Settings(string k, D payload)
    {
        D options = Obj(payload, "settings") ?? new D();
        string mode = actions[k].Split('.').Last();
        if (mode == "daily" || mode == "stats" || mode == "credits")
            options["view"] = mode;
        return options;
    }
    static string language = "en";
    static string LanguageFile()
    {
        return Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA") ??
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexPulse", "language.txt");
    }
    static void LoadLanguage()
    {
        try
        {
            string saved = File.ReadAllText(LanguageFile()).Trim();
            if (saved == "ru" || saved == "en") language = saved;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    static int interval = 15;
    static bool SetInterval(string value, bool persist)
    {
        if (value != "0" && value != "5" && value != "15" && value != "30") return false;
        try
        {
            if (persist)
            {
                string path = IntervalFile();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, value);
            }
            interval = int.Parse(value);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
    static void LoadInterval()
    {
        try
        {
            SetInterval(File.ReadAllText(IntervalFile()).Trim(), false);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
    static string IntervalFile()
    {
        return Path.Combine(Path.GetDirectoryName(LanguageFile()), "interval.txt");
    }
    static bool SaveLanguage(string value)
    {
        if (value != "en" && value != "ru") return false;
        try
        {
            string file = LanguageFile();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, value);
            language = value;
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
    static IEnumerable<D> UsageDays()
    {
        if (usage == null || !usage.ContainsKey("dailyUsageBuckets")) return Enumerable.Empty<D>();
        var rows = usage["dailyUsageBuckets"] as System.Collections.IEnumerable;
        return (rows ?? new object[0]).OfType<D>().Where(x => ValidDay(S(x, "startDate")))
            .GroupBy(x => S(x, "startDate")).OrderByDescending(g => g.Key, StringComparer.Ordinal).Select(g => g.First());
    }
    static bool ValidDay(string value)
    {
        DateTime day;
        return DateTime.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out day);
    }
    static string Duration(long seconds, bool ru)
    {
        if (seconds < 0) return "—";
        string d = ru ? "д" : "d", h = ru ? "ч" : "h", m = ru ? "м" : "m", sec = ru ? "с" : "s";
        if (seconds >= 86400) return seconds / 86400 + d + " " + seconds / 3600 % 24 + h;
        if (seconds >= 3600) return seconds / 3600 + h + " " + seconds / 60 % 60 + m;
        if (seconds >= 60) return seconds / 60 + m + " " + seconds % 60 + sec;
        return seconds + sec;
    }
    static void Status(string k, bool saveError = false)
    {
        bool statsKey = prefs.ContainsKey(k) && HasStats(prefs[k]);
        DateTime updated = statsKey ? usageSynced : synced;
        string note = refresh != null ? "Updating…" : (statsKey ? usageFailed : failed) ? "Refresh failed. Check sign-in and connection." : updated == DateTime.MinValue ? "No online update yet" : "Updated " + updated.ToLocalTime().ToString("dd.MM HH:mm");
        Send(new
        {
            @event = "sendToPropertyInspector",
            action = actions[k],
            context = k,
            payload = new
            {
                status = note, language = language, interval = interval, saveError = saveError,
                dates = UsageDays().Take(7).Select(x => S(x, "startDate")).ToArray(),
                groups = groups == null ? new string[0] : groups.Keys.ToArray()
            }
        });
    }
    static string Compact(long n, bool ru)
    {
        if (n < 0)
            return "—";
        var unit = ru ? new[] { "", " тыс", " млн", " млрд", " трлн" } : new[] { "", "K", "M", "B", "T" };
        int i = 0;
        double v = n;
        while (v >= 1000 && i < 4)
        {
            i++;
            v /= 1000;
        }
        return v.ToString("0.#") + unit[i];
    }
    static string Span(long mins, bool ru)
    {
        if (mins <= 0)
            return "—";
        return mins % 1440 == 0 ? mins / 1440 + (ru ? "д" : "d") : mins % 60 == 0 ? mins / 60 + (ru ? "ч" : "h") : mins + (ru ? "м" : "m");
    }
    static string Left(DateTime t, bool ru)
    {
        var x = t - DateTime.UtcNow;
        if (x.TotalDays >= 1)
            return x.Days + (ru ? "д " : "d ") + x.Hours + (ru ? "ч" : "h");
        return x.Hours + (ru ? "ч " : "h ") + x.Minutes + (ru ? "м" : "m");
    }
    static byte[] Draw(bool detail, D o = null)
    {
        bool ru = language == "ru";
        Func<string,string,string> L = (en, localized) => ru ? localized : en;
        string view = S(o, "view", "both"), group = S(o, "group", "auto");
        bool both = view == "both", used = S(o, "basis") == "used", ring = S(o, "style", "ring") == "ring", count = S(o, "clock", "count") == "count";
        D src = group == "auto" ? data : Obj(groups, group);
        var time = HasStats(o) ? usageSynced : group == "auto" && view != "credits" ? stamp : synced;
        bool error = HasStats(o) ? usageFailed : failed;
        var age = DateTime.UtcNow - time;
        bool old = time != DateTime.MinValue && age.TotalMinutes >= 15;
        using (var b = new Bitmap(144, 144))
        using (var g = Graphics.FromImage(b))
        using (var m = new MemoryStream())
        {
            g.Clear(Color.FromArgb(12, 19, 32));
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Action<string, int, int, int, Brush> text = (v, x, y, z, c) =>
            {
                using (var fmt = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                using (var f = new Font("Segoe UI", z, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    float fit = Math.Min(1, Math.Min(2 * Math.Min(144 - x, x) - 4, 138) / Math.Max(1f, g.MeasureString(v, f).Width));
                    using (var font = new Font("Segoe UI", z * fit, FontStyle.Bold, GraphicsUnit.Pixel))
                        g.DrawString(v, font, c, x, y, fmt);
                }
            };
            var white = Brushes.White;
            var mint = Brushes.Turquoise;
            var blue = Brushes.DeepSkyBlue;
            bool card = HasStats(o) || view == "credits";
            string title = card ? view == "daily" ? L("TOKENS", "ТОКЕНЫ") : view == "stats" ? L("ACTIVITY", "АКТИВНОСТЬ") : L("CREDITS", "КРЕДИТЫ") : used ? L("USED", "РАСХОД") : "CODEX";
            if (old)
                title = (used && !card ? L("USED · ", "РАСХОД · ") : "")
                    + (age.TotalHours >= 1 ? (int)age.TotalHours + L("h", "ч") : (int)age.TotalMinutes + L("m", "м"))
                    + L(" ago", " назад");
            if (error)
                title = L("SYNC !", "ОШИБКА");
            if (detail)
                title = refresh != null ? L("SYNC …", "ОБМЕН …") : error ? L("CHECK LOGIN", "ПРОВЕРЬ ВХОД") : !both ? L("SYNC ✓", "ГОТОВО ✓") : L("RESET ✓", "СБРОС ✓");
            text(title, 72, 14, 20, error ? Brushes.Salmon : old ? Brushes.Gold : Brushes.LightSteelBlue);
            if (card)
            {
                string a = "—", caption = L("Press to sync", "Нажми кнопку"), footer = "";
                if (view == "credits")
                {
                    var lim = Obj(remote, "rateLimits");
                    var cr = Obj(lim, "credits");
                    if (remote != null)
                    {
                        a = S(cr, "unlimited") == "True" ? "∞" : S(cr, "balance", "—");
                        caption = S(lim, "spendControlReached") == "True" ? L("Spend cap hit", "Лимит трат") : L("Balance", "Баланс");
                        footer = L("Resets ", "Сбросы ") + S(Obj(remote, "rateLimitResetCredits"), "availableCount", "—");
                    }
                }
                else if (usage != null)
                {
                    if (view == "stats")
                    {
                        var field = S(o, "stat", "currentStreakDays");
                        long n = Num(Obj(usage, "summary"), field);
                        bool duration = field == "longestRunningTurnSec";
                        a = duration ? Duration(n, ru) : Compact(n, ru);
                        caption = field == "currentStreakDays" ? L("Streak", "Серия") : field == "longestStreakDays" ? L("Best streak", "Рекорд серии") : field == "lifetimeTokens" ? L("All tokens", "Всего") : field == "peakDailyTokens" ? L("Peak tokens", "Пик за день") : L("Longest turn", "Макс. запрос");
                        footer = field.EndsWith("Days") ? L("days", "дн.") : duration ? (n >= 86400 ? Duration(n % 3600, ru) : n >= 3600 && n % 60 > 0 ? Duration(n % 60, ru) : "") : L("tokens", "токенов");
                    }
                    else
                    {
                        string selected = S(o, "day", "0");
                        int offset = selected == "0" ? 0 : selected == "yesterday" ? 1 : selected == "before" ? 2 : -1;
                        if (offset >= 0) selected = DateTime.Today.AddDays(-offset).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                        var day = ValidDay(selected)
                            ? UsageDays().FirstOrDefault(x => S(x, "startDate") == selected)
                            : UsageDays().Skip((int)Math.Min(6, Math.Max(0, Num(o, "day", 0)))).FirstOrDefault();
                        a = Compact(Num(day, "tokens"), ru);
                        string iso = S(day, "startDate", ValidDay(selected) ? selected : "");
                        caption = !ValidDay(iso) ? L("No entry", "Нет записи") :
                            offset == 0 ? L("Today", "Сегодня") :
                            offset == 1 ? L("Yesterday", "Вчера") :
                            offset == 2 ? L("Day before yesterday", "Позавчера") :
                            ru ? string.Join(".", iso.Split('-').Reverse()) : iso;
                        footer = day == null ? L("No entry", "Нет данных") : L("daily total", "за день");
                    }
                }
                else if (synced != DateTime.MinValue)
                    caption = L("Press to retry", "Повторить");
                text(caption, 72, 44, 21, blue);
                text(a, 72, 82, 41, white);
                text(footer, 72, 124, 20, mint);
            }
            else if (src == null)
            {
                text(group == "auto" ? L("Press to sync", "Нажми кнопку") : L("No group", "Нет группы"), 72, 77, 22, white);
            }
            else
                for (int i = 0; i < (both ? 2 : 1); i++)
                {
                    bool second = both ? i == 1 : view == "secondary";
                    var w = Obj(src, second ? "secondary" : "primary");
                    long dur = Num(w, "window_minutes", Num(w, "windowDurationMins"));
                    long epoch = Num(w, "resets_at", Num(w, "resetsAt"));
                    DateTime reset = epoch > 0 && epoch < 253402300799 ? DateTimeOffset.FromUnixTimeSeconds(epoch).UtcDateTime : DateTime.MinValue;
                    double pct;
                    bool ok = double.TryParse(S(w, "used_percent", S(w, "usedPercent")), out pct) && pct >= 0 && pct <= 100 && dur > 0 && (epoch < 0 || reset > DateTime.UtcNow);
                    string tag = Span(dur, ru), clock = reset <= DateTime.UtcNow ? "—" : count ? Left(reset, ru) : reset.ToLocalTime().ToString("dd.MM HH:mm");
                    int y = both ? 53 + 56 * i : 78;
                    if (!ok)
                    {
                        text(both ? L("Unavailable", "Недоступно") : L("No window", "Нет окна"), 72, y, 20, Brushes.Gray);
                        continue;
                    }
                    int left = (int)Math.Round(100 - pct), n = used ? 100 - left : left;
                    var c = left <= Num(o, "critical", 10) ? Brushes.Salmon : left <= Num(o, "warn", 20) ? Brushes.Gold : second ? blue : mint;
                    if (detail && both)
                    {
                        text(tag, 72, y - 11, 19, c);
                        text(clock, 72, y + 12, 21, white);
                        continue;
                    }
                    if (!both)
                    {
                        text(tag, 72, 33, 17, c);
                        text(clock, 72, 130, 18, white);
                    }
                    if (ring)
                    {
                        int size = both ? 46 : 62, x = both ? 36 : 72;
                        using (var bg = new Pen(Color.FromArgb(43, 60, 78), 6))
                        using (var pen = new Pen(c, 6))
                        {
                            g.DrawEllipse(bg, x - size / 2, y - size / 2, size, size);
                            if (n > 0)
                                g.DrawArc(pen, x - size / 2, y - size / 2, size, size, -90, n * 3.6f);
                        }
                        if (both)
                            text(tag, x, y, 18, c);
                        text(n + "%", both ? 103 : 72, y, both ? 30 : 23, white);
                    }
                    else
                    {
                        if (both)
                            text(tag, 24, y, 23, c);
                        text(n + "%", both ? 92 : 72, y - 3, both ? 34 : 43, white);
                        g.FillRectangle(Brushes.DarkSlateGray, 9, y + 20, 126, 6);
                        g.FillRectangle(c, 9, y + 20, 126 * n / 100, 6);
                    }
                }
            b.Save(m, ImageFormat.Png);
            return m.ToArray();
        }
    }


    static ClientWebSocket ws = new ClientWebSocket();
    static void Send(object o)
    {
        var bytes = Encoding.UTF8.GetBytes(json.Serialize(o));
        ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None).Wait();
    }
    static void Main(string[] args)
    {
        if (args.Length == 0)
            return;
        try
        {
            Func<string, string> arg = k => args[Array.IndexOf(args, "-" + k) + 1];
            LoadLanguage();
            LoadInterval();
            ws.ConnectAsync(new Uri("ws://127.0.0.1:" + int.Parse(arg("port"))), CancellationToken.None).Wait();
            Send(new
            {
                @event = arg("registerEvent"),
                uuid = arg("pluginUUID")
            });
            DateTime startupDue = DateTime.MaxValue;
            var pressed = new HashSet<string>();
            var keys = new Dictionary<string, DateTime>();
            var buf = new byte[65536];
            var ct = CancellationToken.None;
            var recv = ws.ReceiveAsync(new ArraySegment<byte>(buf), ct);
            var next = DateTime.MinValue;
            var last = new Dictionary<string, string>();
            while (ws.State == WebSocketState.Open)
            {
                var now = DateTime.UtcNow;
                var wake = keys.Count == 0 ? DateTime.MaxValue : next;
                if (keys.Count > 0 && attempt == DateTime.MinValue && startupDue < wake) wake = startupDue;
                int wait = (int)Math.Max(1, Math.Min(500, Math.Ceiling((wake - now).TotalMilliseconds)));
                if (recv.Wait(wait))
                {
                    int n = 0;
                    while (true)
                    {
                        var a = recv.Result;
                        if (a.MessageType == WebSocketMessageType.Close)
                            return;
                        n += a.Count;
                        if (a.EndOfMessage)
                            break;
                        recv = ws.ReceiveAsync(new ArraySegment<byte>(buf, n, buf.Length - n), ct);
                    }
                    var msg = json.Deserialize<D>(Encoding.UTF8.GetString(buf, 0, n));
                    recv = ws.ReceiveAsync(new ArraySegment<byte>(buf), ct);
                    if (msg.ContainsKey("context"))
                    {
                        string k = (string)msg["context"];
                        var payload = Obj(msg, "payload");
                        if (k == null)
                            continue;
                        if (msg.ContainsKey("action") || !actions.ContainsKey(k))
                            actions[k] = S(msg, "action", "com.dequrio.codexpulse.remaining");
                        switch ((string)msg["event"])
                        {
                            case "propertyInspectorDidAppear":
                                Status(k);
                                break;
                            case "sendToPlugin":
                                if (S(payload, "cmd") == "language" || S(payload, "cmd") == "interval")
                                {
                                    bool saved = S(payload, "cmd") == "interval"
                                        ? SetInterval(S(payload, "value"), true)
                                        : SaveLanguage(S(payload, "value"));
                                    next = DateTime.MinValue;
                                    foreach (var target in keys.Keys)
                                        if (target != k) Status(target);
                                    Status(k, !saved);
                                    break;
                                }
                                if (S(payload, "cmd") == "refresh")
                                {
                                    Start();
                                    next = DateTime.MinValue;
                                }
                                Status(k);
                                break;
                            case "didReceiveSettings":
                                if (keys.ContainsKey(k))
                                {
                                    prefs[k] = Settings(k, payload);
                                    next = DateTime.MinValue;
                                }
                                break;
                            case "willDisappear":
                                actions.Remove(k);
                                prefs.Remove(k);
                                pressed.Remove(k);
                                keys.Remove(k);
                                last.Remove(k);
                                break;
                            case "willAppear":
                                // Allow AJAZZ to register all visible keys before the first shared refresh.
                                if (attempt == DateTime.MinValue && keys.Count == 0)
                                    startupDue = DateTime.UtcNow.AddSeconds(1);
                                prefs[k] = Settings(k, payload);
                                last.Remove(k);
                                keys[k] = DateTime.MinValue;
                                next = DateTime.MinValue;
                                break;
                            case "keyDown":
                                if (!keys.ContainsKey(k))
                                    break;
                                pressed.Add(k);
                                Start();
                                keys[k] = DateTime.MinValue;
                                next = DateTime.MinValue;
                                break;
                        }
                    }
                }
                if (refresh != null && refresh.IsCompleted)
                {
                    var result = refresh.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? refresh.Result : null;
                    refresh = null;
                    if (wantStats)
                    {
                        var incoming = Obj(result, "extra");
                        usageFailed = incoming == null || (Obj(incoming, "summary") == null && !incoming.ContainsKey("dailyUsageBuckets"));
                        if (!usageFailed)
                        {
                            usage = incoming;
                            usageSynced = DateTime.UtcNow;
                        }
                    }
                    failed = result == null;
                    if (!failed)
                    {
                        remote = result;
                        groups = Obj(result, "rateLimitsByLimitId");
                        data = Obj(groups, "codex") ?? Obj(result, "rateLimits");
                        stamp = synced = DateTime.UtcNow;
                    }
                    else
                    {
                        remote = groups = null;
                        synced = DateTime.MinValue;
                    }
                    foreach (var key in keys.Keys)
                        Status(key);
                    foreach (var k in pressed)
                        if (keys.ContainsKey(k))
                            keys[k] = DateTime.UtcNow.AddSeconds(S(prefs[k], "view", "both") == "both" ? 10 : 3);
                    pressed.Clear();
                    next = DateTime.MinValue;
                }
                if (keys.Count > 0 && (attempt == DateTime.MinValue
                    ? DateTime.UtcNow >= startupDue
                    : interval > 0 && (DateTime.UtcNow - attempt).TotalMinutes >= interval))
                    Start();
                bool changed = keys.Count > 0 && Read();
                if (keys.Count > 0 && (changed || DateTime.UtcNow >= next))
                {
                    next = DateTime.UtcNow.AddSeconds(60);
                    foreach (var kv in keys)
                    {
                        bool detail = kv.Value > DateTime.UtcNow || pressed.Contains(kv.Key);
                        if (detail && kv.Value > DateTime.UtcNow && kv.Value < next)
                            next = kv.Value;
                        string png = Convert.ToBase64String(Draw(detail, prefs[kv.Key]));
                        if (last.ContainsKey(kv.Key) && last[kv.Key] == png)
                            continue;
                        Send(new
                        {
                            @event = "setImage",
                            context = kv.Key,
                            payload = new
                            {
                                image = "data:image/png;base64," + png,
                                target = 0
                            }
                        });
                        last[kv.Key] = png;
                    }
                }
            }
        }
        catch (Exception e) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "CodexPulse-error.txt"), e.GetBaseException().GetType().Name); }
    }
}


