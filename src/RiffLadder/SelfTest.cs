using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace RiffLadder;
public static class SelfTest
{
 public static void Run()
 {
  var lines=new List<string>();void Check(bool pass,string label){if(!pass)throw new Exception("FAIL: "+label);lines.Add("PASS: "+label);}
  double now=0;var clock=new RoundClock(()=>now);clock.Start();now=1234;clock.Pause();now=9000;Check(clock.ElapsedMs==1234,"Pause excludes paused time");clock.Start();now+=8766;Check(clock.ElapsedMs==10000,"Resume uses monotonic elapsed time");clock.Restore(3000);Check(!clock.Running&&clock.ElapsedMs==3000,"Interrupted round restores paused");
  Check(Riff.TryTime("01:12",out var start)&&start==72&&Riff.TryTime("1:02:03",out var hour)&&hour==3723,"Video timestamps parse minutes and hours");Check(!Riff.TryTime("01:99",out _)&&!Riff.TryTime("-1:20",out _),"Invalid timestamp boundaries rejected");
  Check(Riff.YouTubeId("https://youtu.be/M7lc1UVf-VE?t=4")=="M7lc1UVf-VE"&&Riff.YouTubeId("https://www.youtube.com/watch?v=M7lc1UVf-VE")=="M7lc1UVf-VE","YouTube short and watch links recognized");Check(Riff.YouTubeId("https://youtube.com.evil.test/watch?v=M7lc1UVf-VE")==null,"Lookalike video domains rejected");
  var pcm=MetronomeAudio.Render(120,4,true,.5);Check(pcm.Length==20*22050*2,"PCM duration includes one preparation bar");Check(pcm.Skip(2).Take(500).Any(x=>x!=0)&&pcm.Skip(44100).Take(500).Any(x=>x!=0),"Metronome beat waveforms occur at sample-clock positions");Check(MetronomeAudio.Render(60,1,false,0).All(x=>x==0),"Zero volume produces silent PCM");
  var dir=Path.Combine(AppContext.BaseDirectory,"test-data-"+Guid.NewGuid().ToString("N"));var store=new Store(dir);var r=new Riff{Name="Test solo",Bpm=60,Goal=80,Step=5};var d=new AppData{Riffs=[r]};store.Save(d);Check(new Store(dir).Load().Riffs.Single().Name=="Test solo","Riff cards survive restart");
  d.Active=new ActiveRound{RiffId=r.Id,Bpm=60,Bars=4,CountIn=true,ElapsedMs=3500};store.Save(d);Check(new Store(dir).Load().Active?.ElapsedMs==3500,"Interrupted practice round persists");
  d.Active.Completed=true;d.Active.ElapsedMs=d.Active.DurationMs;d.Attempts.Add(new Attempt{RiffId=r.Id,Name=r.Name,Bpm=60,Bars=4,Clean=true});r.Best=60;r.Bpm=65;store.Save(d);Check(new Store(dir).Load().Riffs.Single().Best==60&&new Store(dir).Load().Attempts.Count==1,"Clean score and next tempo persist together");
  File.WriteAllText(store.MainPath,"corrupt");var recovery=new Store(dir);var restored=recovery.Load();Check(restored.Attempts.Count==1&&recovery.Recovery is not null,"Corrupt main file restores newest committed snapshot");Check(Directory.GetFiles(dir,"*.corrupt-*").Length==1,"Damaged main file preserved");
  // A generated TAB fixture lets the real image loader, crop and backup paths run without personal files.
  var bytes=TabFixture();var media="media/"+Guid.NewGuid().ToString("N")+".png";File.WriteAllBytes(Path.Combine(dir,media),bytes);d.Riffs[0].Image=media;d.Active=null;store.Save(d);
  var zip=Path.Combine(dir,"backup.zip");store.Export(zip,d);var other=new Store(Path.Combine(dir,"restored"));var imported=other.Import(zip,new AppData(),out var added);other.Save(imported);Check(added==1&&File.ReadAllBytes(Path.Combine(other.Root,imported.Riffs[0].Image)).SequenceEqual(bytes),"ZIP backup restores cards and copied TAB images");
  var merged=other.Import(zip,imported,out added);Check(added==0&&merged.Attempts.Count==1&&merged.Riffs.Count==1,"Repeated backup import does not duplicate cards or attempts");
  var bad=Store.Clone(d);bad.Riffs[0].Image="../../outside.png";bool rejected=false;try{Store.Parse(JsonSerializer.Serialize(bad,Store.Json));}catch(InvalidDataException){rejected=true;}Check(rejected,"Unsafe media paths rejected before import");
  bad=Store.Clone(d);bad.Riffs[0].CropW=2;rejected=false;try{Store.Parse(JsonSerializer.Serialize(bad,Store.Json));}catch(InvalidDataException){rejected=true;}Check(rejected,"Out-of-bounds TAB crop rejected");
  var html=MainWindow.PlayerHtml("M7lc1UVf-VE",72,87,true);Check(html.Contains("start=72, end=87")&&html.Contains("strict-origin-when-cross-origin")&&html.Contains("shouldLoop=true"),"Video wrapper retains exact A-B boundaries and referrer identity");
  var window=new MainWindow(store,store.Load()){Opacity=0,ShowInTaskbar=false};window.Show();window.UpdateLayout();System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);Check(true,"Saved riff card renders through the WPF layout and binding pipeline");
  window.VerifyPracticeFlow();Check(true,"Real metronome starts silently; clean result increases tempo and retry preserves tempo");
  window.UpdateLayout();var content=(System.Windows.FrameworkElement)window.Content;var preview=new System.Windows.Media.Imaging.RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);preview.Render(content);var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(preview));using(var file=File.Create(Path.Combine(AppContext.BaseDirectory,"test-ui-preview.png")))encoder.Save(file);
  window.Close();
  File.WriteAllLines(Path.Combine(AppContext.BaseDirectory,"test-results.txt"),lines);
 }
 private static byte[] TabFixture()
 {
  var visual=new System.Windows.Media.DrawingVisual();using(var dc=visual.RenderOpen())
  {
   dc.DrawRectangle(System.Windows.Media.Brushes.FloralWhite,null,new System.Windows.Rect(0,0,800,300));
   for(int row=0;row<6;row++){double y=70+row*33;dc.DrawLine(new System.Windows.Media.Pen(System.Windows.Media.Brushes.DimGray,1),new System.Windows.Point(40,y),new System.Windows.Point(760,y));for(int col=0;col<8;col++)if(row<3){var t=new System.Windows.Media.FormattedText(((col+row)%4+5).ToString(),System.Globalization.CultureInfo.InvariantCulture,System.Windows.FlowDirection.LeftToRight,new System.Windows.Media.Typeface("Consolas"),22,System.Windows.Media.Brushes.Black,1);dc.DrawRectangle(System.Windows.Media.Brushes.FloralWhite,null,new System.Windows.Rect(65+col*88,y-14,20,28));dc.DrawText(t,new System.Windows.Point(68+col*88,y-14));}}
  }
  var image=new System.Windows.Media.Imaging.RenderTargetBitmap(800,300,96,96,System.Windows.Media.PixelFormats.Pbgra32);image.Render(visual);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));using var stream=new MemoryStream();png.Save(stream);return stream.ToArray();
 }
}
public partial class MainWindow
{
 internal void VerifyPracticeFlow()
 {
  void Require(bool condition,string message){if(!condition)throw new Exception(message);}
  OpenCard(data.Riffs[0].Id);Require(TabImage.Source is System.Windows.Media.Imaging.CroppedBitmap,"Copied TAB image failed to load");
  var cropped=Store.Clone(data);cropped.Riffs[0].CropX=.1;cropped.Riffs[0].CropY=.2;cropped.Riffs[0].CropW=.5;cropped.Riffs[0].CropH=.4;Require(Commit(cropped),"Crop save failed");LoadTab();Require(TabImage.Source is System.Windows.Media.Imaging.CroppedBitmap image&&image.PixelWidth==400&&image.PixelHeight==120,"Saved TAB selection rendered incorrect bounds");
  VolumeSlider.Value=0;var before=Selected!.Bpm;var count=data.Attempts.Count;
  ToggleRound(null,null);Require(clock.Running&&data.Active is not null,"Metronome failed to start: "+StatusText.Text);
  clock.Restore(data.Active!.DurationMs);clock.Start();Tick();Require(data.Active?.Completed==true,"Round did not complete");
  SaveOutcome(true);Require(data.Active is null&&data.Attempts.Count==count+1&&Selected!.Bpm==Math.Min(Selected.Goal,before+Selected.Step),"Clean outcome did not advance tempo");
  var tempo=Selected!.Bpm;ToggleRound(null,null);Require(clock.Running,"Second round failed to start");clock.Restore(data.Active!.DurationMs);clock.Start();Tick();SaveOutcome(false);
  Require(data.Active is null&&Selected!.Bpm==tempo&&data.Attempts.Count==count+2,"Retry changed the tempo or lost the log");
 }
}
