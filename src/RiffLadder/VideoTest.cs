using System.IO;
using System.Text.Json;

namespace RiffLadder;
internal static class VideoTest
{
 public static async Task RunAsync()
 {
  var dir=Path.Combine(AppContext.BaseDirectory,"test-video-"+Guid.NewGuid().ToString("N"));var store=new Store(dir);
  var riff=new Riff{Name="Video integration test",Video="https://www.youtube.com/watch?v=M7lc1UVf-VE",StartSeconds=2,EndSeconds=5};
  var window=new MainWindow(store,new AppData{Riffs=[riff]}){Opacity=0,ShowInTaskbar=false};window.Show();
  try{await window.VerifyVideoAsync(riff.Id);File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"video-test-results.txt"),"PASS: Embedded YouTube initializes and muted playback loops inside the selected A-B range.");}finally{window.Close();}
 }
}
public partial class MainWindow
{
 internal async Task VerifyVideoAsync(Guid id)
 {
  OpenCard(id);SelectReference("video");await LoadVideoAsync();if(videoView?.CoreWebView2 is not {} core)throw new Exception(StatusText.Text);
  var deadline=DateTime.UtcNow.AddSeconds(20);bool loaded=false;
  while(DateTime.UtcNow<deadline)
  {
   var raw=await core.ExecuteScriptAsync("(()=>{if(window.playerError)return 'error:'+window.playerError;if(window.playerReady)return 'ready';return 'loading'})()");
   var state=JsonSerializer.Deserialize<string>(raw);if(state?.StartsWith("error:")==true)throw new Exception("Embedded player: "+state);if(state=="ready"){loaded=true;break;}await Task.Delay(400);
  }
  if(!loaded)
  {
   var diagnostic=await core.ExecuteScriptAsync("JSON.stringify({url:location.href,ready:window.playerReady,yt:typeof YT,frame:document.querySelector('iframe')?.src,html:document.documentElement.outerHTML,resources:performance.getEntriesByType('resource').map(x=>({name:x.name,duration:x.duration}))})");
   File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"video-test-diagnostic.json"),diagnostic);
   throw new Exception("Embedded player did not load within 20 seconds.");
  }
  await core.ExecuteScriptAsync("player.mute();player.seekTo(2,true);player.playVideo();");
  double previous=-1;bool looped=false;deadline=DateTime.UtcNow.AddSeconds(10);
  while(DateTime.UtcNow<deadline)
  {
   var raw=await core.ExecuteScriptAsync("JSON.stringify({state:player.getPlayerState(),time:player.getCurrentTime(),error:window.playerError})");
   var json=JsonSerializer.Deserialize<string>(raw)??"{}";using var parsed=JsonDocument.Parse(json);var root=parsed.RootElement;
   if(root.GetProperty("error").ValueKind!=JsonValueKind.Null)throw new Exception("Video playback error "+root.GetProperty("error"));
   var time=root.GetProperty("time").GetDouble();if(root.GetProperty("state").GetInt32()==1){if(previous>3.5&&time<previous-.8){looped=true;break;}previous=time;}await Task.Delay(400);
  }
  if(!looped)throw new Exception("Embedded player did not complete an A-B loop during muted playback.");
 }
}
