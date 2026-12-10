using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RiffLadder;
public sealed class Store
{
 public static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
 public string Root { get; }
 public string MainPath => Path.Combine(Root,"ladder.json");
 public string MediaDir => Path.Combine(Root,"media");
 public string? Recovery { get; private set; }
 public Store(string path) { Root = path; Directory.CreateDirectory(path); Directory.CreateDirectory(MediaDir); }
 public static AppData Parse(string json)
 {
  var d = JsonSerializer.Deserialize<AppData>(json, Json) ?? throw new InvalidDataException("Boş yedek.");
  if (d.Version != 1 || d.Riffs is null || d.Attempts is null) throw new InvalidDataException("Desteklenmeyen dosya biçimi.");
  if (d.Riffs.GroupBy(r=>r.Id).Any(g=>g.Key==Guid.Empty || g.Count()>1) || d.Attempts.GroupBy(r=>r.Id).Any(g=>g.Key==Guid.Empty || g.Count()>1)) throw new InvalidDataException("Kayıt kimlikleri geçersiz.");
  foreach(var r in d.Riffs)
  {
   if (string.IsNullOrWhiteSpace(r.Name) || r.Name.Length>100 || r.Bpm is <30 or >240 || r.Goal is <30 or >240 || r.Step is <1 or >30 || r.Bars is <1 or >16 || r.Best is <0 or >240 || r.Image is null || (r.Image.Length>0 && !Regex.IsMatch(r.Image,@"^media/[a-f0-9]{32}\.(png|jpg|jpeg|bmp)$"))) throw new InvalidDataException("Riff kartı geçersiz.");
   if (!new[]{r.CropX,r.CropY,r.CropW,r.CropH}.All(double.IsFinite) || r.CropX<0 || r.CropY<0 || r.CropW<=0 || r.CropH<=0 || r.CropX+r.CropW>1.00001 || r.CropY+r.CropH>1.00001) throw new InvalidDataException("TAB seçimi geçersiz.");
   if (r.Video is null || r.Video.Length>2048 || r.Video.Length>0 && (!Uri.TryCreate(r.Video,UriKind.Absolute,out var uri) || uri.Scheme is not ("https" or "http")) || r.StartSeconds<0 || r.EndSeconds<=r.StartSeconds || r.EndSeconds>86400) throw new InvalidDataException("Video aralığı geçersiz.");
  }
  if (d.Attempts.Any(a=>a.RiffId==Guid.Empty || a.Bpm is <30 or >240 || a.Bars is <1 or >16 || !d.Riffs.Any(r=>r.Id==a.RiffId))) throw new InvalidDataException("Tur bilgisi geçersiz.");
  if (d.Active is {} active && (!d.Riffs.Any(r=>r.Id==active.RiffId) || active.Id==Guid.Empty || active.Bpm is <30 or >240 || active.Bars is <1 or >16 || !double.IsFinite(active.ElapsedMs) || active.ElapsedMs<0 || active.ElapsedMs>active.DurationMs+1)) throw new InvalidDataException("Yarım tur bilgisi geçersiz.");
  if (!double.IsFinite(d.Volume) || d.Volume<0 || d.Volume>1) throw new InvalidDataException("Ses düzeyi geçersiz.");
  return d;
 }
 public AppData Load()
 {
  var backups=Path.Combine(Root,"backups"); var candidates=new List<string>{MainPath+".bak"};
  if(Directory.Exists(backups)) candidates.AddRange(Directory.GetFiles(backups,"*.json"));
  bool any=false;
  foreach(var path in new[]{MainPath}.Concat(candidates.Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc)).Where(File.Exists))
  {
   any=true; AppData d; try{d=Parse(File.ReadAllText(path));}catch(Exception ex) when(ex is JsonException or InvalidDataException){continue;}
   if(path!=MainPath){if(File.Exists(MainPath))File.Copy(MainPath,MainPath+".corrupt-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),true);AtomicWrite(MainPath,JsonSerializer.Serialize(d,Json));Recovery="Ana dosya okunamadı. En yeni sağlam yedek geri yüklendi.";}
   return d;
  }
  if(any)throw new InvalidDataException("Günlük ve yedekler okunamadı. Dosyalar korundu. Klasör: "+Root);
  return new AppData();
 }
 public void Save(AppData data)
 {
  var json=JsonSerializer.Serialize(data,Json);Parse(json);AtomicWrite(MainPath,json);
  try{var dir=Path.Combine(Root,"backups");Directory.CreateDirectory(dir);File.Copy(MainPath,Path.Combine(dir,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+".json"));foreach(var old in Directory.GetFiles(dir,"*.json").OrderByDescending(File.GetLastWriteTimeUtc).Skip(30))File.Delete(old);}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 public static void AtomicWrite(string path,string text)
 {
  var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{using(var fs=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,4096,FileOptions.WriteThrough))using(var w=new StreamWriter(fs,new UTF8Encoding(false))){w.Write(text);w.Flush();fs.Flush(true);}if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);}finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public static T Clone<T>(T data) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(data,Json),Json)!;
 public string CopyImage(string source)
 {
  var ext=Path.GetExtension(source).ToLowerInvariant();if(ext is not (".png" or ".jpg" or ".jpeg" or ".bmp"))throw new InvalidDataException("PNG, JPG veya BMP seç.");
  if(new FileInfo(source).Length>30_000_000)throw new InvalidDataException("TAB görseli 30 MB'den küçük olmalı.");
  var name="media/"+Guid.NewGuid().ToString("N")+ext;File.Copy(source,Path.Combine(Root,name));return name;
 }
 public void Export(string path,AppData data)
 {
  var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try
  {
   using(var archive=ZipFile.Open(temp,ZipArchiveMode.Create))
   {
    var entry=archive.CreateEntry("ladder.json");using(var writer=new StreamWriter(entry.Open(),new UTF8Encoding(false)))writer.Write(JsonSerializer.Serialize(data,Json));
    foreach(var media in data.Riffs.Select(r=>r.Image).Where(s=>s.Length>0).Distinct())
    {var full=Path.Combine(Root,media);if(!File.Exists(full))throw new FileNotFoundException("Bir TAB görseli bulunamadı: "+media);archive.CreateEntryFromFile(full,media);}
   }
   if(File.Exists(path))File.Replace(temp,path,path+".bak");else File.Move(temp,path);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 public AppData Import(string path,AppData current,out int added)
 {
  using var archive=ZipFile.OpenRead(path);var meta=archive.GetEntry("ladder.json")??throw new InvalidDataException("Yedekte günlük yok.");
  if(meta.Length>20_000_000 || archive.Entries.Sum(e=>e.Length)>250_000_000)throw new InvalidDataException("Yedek çok büyük.");
  AppData incoming;using(var reader=new StreamReader(meta.Open()))incoming=Parse(reader.ReadToEnd());
  var candidate=Clone(current);added=0;
  foreach(var card in incoming.Riffs.Where(r=>candidate.Riffs.All(x=>x.Id!=r.Id)))
  {
   if(card.Image.Length>0)
   {
    var e=archive.GetEntry(card.Image)??throw new InvalidDataException("Yedekte TAB görseli eksik.");
    if(e.Length>30_000_000)throw new InvalidDataException("TAB görseli çok büyük.");
    var name="media/"+Guid.NewGuid().ToString("N")+Path.GetExtension(card.Image);using(var output=File.Create(Path.Combine(Root,name)))using(var input=e.Open())input.CopyTo(output);card.Image=name;
   }
   candidate.Riffs.Add(card);added++;
  }
  var ids=candidate.Attempts.Select(a=>a.Id).ToHashSet();candidate.Attempts.AddRange(incoming.Attempts.Where(a=>ids.Add(a.Id)));
  foreach(var r in candidate.Riffs)r.Best=Math.Max(r.Best,candidate.Attempts.Where(a=>a.RiffId==r.Id&&a.Clean).Select(a=>a.Bpm).DefaultIfEmpty(0).Max());
  Parse(JsonSerializer.Serialize(candidate,Json));return candidate;
 }
}
