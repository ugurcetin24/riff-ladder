using System.Globalization;
using System.Text.RegularExpressions;

namespace RiffLadder;
public sealed class Riff
{
 public Guid Id { get; set; } = Guid.NewGuid();
 public string Name { get; set; } = "";
 public string Song { get; set; } = "";
 public string Section { get; set; } = "";
 public string Notes { get; set; } = "";
 public int Bpm { get; set; } = 60;
 public int Goal { get; set; } = 100;
 public int Step { get; set; } = 5;
 public int Bars { get; set; } = 4;
 public int Best { get; set; }
 public string Image { get; set; } = "";
 public double CropX { get; set; }
 public double CropY { get; set; }
 public double CropW { get; set; } = 1;
 public double CropH { get; set; } = 1;
 public string Video { get; set; } = "";
 public int StartSeconds { get; set; }
 public int EndSeconds { get; set; } = 30;
 public DateTimeOffset Created { get; set; } = DateTimeOffset.Now;
 public string Subtitle => string.IsNullOrWhiteSpace(Song) ? (string.IsNullOrWhiteSpace(Section) ? "Kendi ritminde ilerle." : Section) : Song;
 public string TempoLabel => $"{Bpm} / {Goal} BPM";
 public string BestLabel => Best > 0 ? $"En iyi {Best} BPM" : "İlk temiz turunu bekliyor";
 public double Progress => Best == 0 ? 0 : Math.Clamp(Best * 100.0 / Goal, 0, 100);
 public string AttachmentLabel => (Image.Length > 0 ? "TAB" : "") + (Image.Length > 0 && Video.Length > 0 ? "  ·  " : "") + (Video.Length > 0 ? "VİDEO" : "") + (Image.Length == 0 && Video.Length == 0 ? "SERBEST ÇALIŞMA" : "");
 public string RangeLabel => $"{TimeText(StartSeconds)} – {TimeText(EndSeconds)}";
 public static string TimeText(int seconds) => seconds >= 3600 ? TimeSpan.FromSeconds(seconds).ToString(@"h\:mm\:ss") : $"{seconds / 60:00}:{seconds % 60:00}";
 public static bool TryTime(string value, out int seconds)
 {
  seconds = 0; var parts = value.Trim().Split(':');
  if (parts.Length is < 1 or > 3 || parts.Any(p => !int.TryParse(p, out var n) || n < 0)) return false;
  var nums = parts.Select(int.Parse).ToArray();
  if (parts.Length > 1 && nums[^1] > 59 || parts.Length == 3 && nums[1] > 59) return false;
  long sum = 0; foreach(var n in nums) sum = sum * 60 + n;
  if (sum > 86400) return false; seconds = (int)sum; return true;
 }
 public static string? YouTubeId(string input)
 {
  if (!Uri.TryCreate(input, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return null;
  var host = uri.Host.ToLowerInvariant(); string? id = null;
  if (host is "youtu.be" or "www.youtu.be") id = uri.AbsolutePath.Trim('/').Split('/')[0];
  else if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com" or "youtube-nocookie.com" or "www.youtube-nocookie.com")
  {
   var path = uri.AbsolutePath.Trim('/').Split('/');
   if (path.Length >= 2 && path[0] is "embed" or "shorts" or "live") id = path[1];
   else id = uri.Query.TrimStart('?').Split('&').Select(x => x.Split('=',2)).FirstOrDefault(x => x.Length == 2 && x[0] == "v")?.Last();
  }
  return id is not null && Regex.IsMatch(id, "^[A-Za-z0-9_-]{11}$") ? id : null;
 }
}
public sealed class Attempt
{
 public Guid Id { get; set; } = Guid.NewGuid();
 public Guid RiffId { get; set; }
 public string Name { get; set; } = "";
 public int Bpm { get; set; }
 public int Bars { get; set; }
 public bool Clean { get; set; }
 public DateTimeOffset At { get; set; } = DateTimeOffset.Now;
 public string AtLabel => At.ToLocalTime().ToString("dd MMM · HH:mm", App.Turkish);
 public string ResultLabel => Clean ? "✓  Temiz" : "↺  Tekrar";
 public string TempoLabel => $"{Bpm} BPM";
}
public sealed class ActiveRound
{
 public Guid Id { get; set; } = Guid.NewGuid();
 public Guid RiffId { get; set; }
 public int Bpm { get; set; }
 public int Bars { get; set; }
 public bool CountIn { get; set; }
 public double ElapsedMs { get; set; }
 public bool Completed { get; set; }
 public DateTimeOffset At { get; set; } = DateTimeOffset.Now;
 public double DurationMs => (Bars * 4 + (CountIn ? 4 : 0)) * 60000.0 / Bpm;
}
public sealed class AppData
{
 public int Version { get; set; } = 1;
 public List<Riff> Riffs { get; set; } = [];
 public List<Attempt> Attempts { get; set; } = [];
 public ActiveRound? Active { get; set; }
 public bool CountIn { get; set; } = true;
 public double Volume { get; set; } = .55;
}
public sealed class RoundClock(Func<double> now)
{
 private double elapsed, started;
 public bool Running { get; private set; }
 public double ElapsedMs => elapsed + (Running ? Math.Max(0, now() - started) : 0);
 public void Restore(double ms) { elapsed = Math.Max(0, ms); Running = false; }
 public void Start() { if (!Running) { started = now(); Running = true; } }
 public void Pause() { elapsed = ElapsedMs; Running = false; }
}
