using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace RiffLadder;
public partial class MainWindow
{
 private WebView2? videoView;
 private async void LoadVideo(object sender,RoutedEventArgs e)=>await LoadVideoAsync();
 private async Task LoadVideoAsync()
 {
  if(Selected is not {} card||Riff.YouTubeId(card.Video)is not {} id)return;
  CloseVideo();var view=new WebView2{DefaultBackgroundColor=System.Drawing.Color.FromArgb(23,21,28)};videoView=view;VideoSurface.Children.Add(view);VideoPlaceholder.Visibility=Visibility.Collapsed;
  try
  {
   var environment=await CoreWebView2Environment.CreateAsync(null,Path.Combine(store.Root,"browser"));
   if(videoView!=view)return;
   await view.EnsureCoreWebView2Async(environment);if(videoView!=view)return;
   var dir=Path.Combine(store.Root,"web");Directory.CreateDirectory(dir);
   File.WriteAllText(Path.Combine(dir,"player.html"),PlayerHtml(id,card.StartSeconds,card.EndSeconds,LoopCheck.IsChecked==true));
   view.CoreWebView2.SetVirtualHostNameToFolderMapping("riff-ladder.local",dir,CoreWebView2HostResourceAccessKind.DenyCors);
   view.CoreWebView2.Settings.IsStatusBarEnabled=false;
   view.CoreWebView2.NewWindowRequested+=(_,args)=>{args.Handled=true;if(Uri.TryCreate(args.Uri,UriKind.Absolute,out var uri)&&uri.Scheme is "https" or "http")Process.Start(new ProcessStartInfo(uri.ToString()){UseShellExecute=true});};
   view.CoreWebView2.WebMessageReceived+=(_,args)=>
   {
    if(!args.Source.StartsWith("https://riff-ladder.local/",StringComparison.Ordinal))return;
    try{var message=JsonDocument.Parse(args.WebMessageAsJson);if(message.RootElement.TryGetProperty("error",out var error))StatusText.Text=$"Video oynatılamadı ({error}). Tarayıcıda aç düğmesini kullanabilirsin.";}catch(JsonException){}
   };
   view.CoreWebView2.Navigate("https://riff-ladder.local/player.html?v="+Guid.NewGuid().ToString("N"));
   StatusText.Text="Videoda oynat düğmesine bas. Seçtiğin aralık döngüde tekrar eder.";
  }
  catch(Exception ex){if(videoView==view){CloseVideo();StatusText.Text="Video yüklenemedi. Tarayıcıda aç ile deneyebilirsin. "+ex.Message;}}
 }
 internal static string PlayerHtml(string id,int start,int end,bool loop)
 {
  if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^[A-Za-z0-9_-]{11}$")||start<0||end<=start||end>86400)throw new ArgumentException("Geçersiz video aralığı.");
  return """
  <!doctype html><html><head><meta charset="utf-8"><meta name="referrer" content="strict-origin-when-cross-origin"><meta name="viewport" content="width=device-width,initial-scale=1"><style>html,body{height:100%;margin:0;background:#17151c;color:#c4b5c9;font:13px 'Segoe UI',sans-serif}#player{width:100%;height:100%}</style></head><body><div id="player"></div><script>
  let player, shouldLoop=__LOOP__, start=__START__, end=__END__;window.playerError=null;window.playerReady=false;
  window.setLoop=value=>{shouldLoop=!!value};window.pauseRiff=()=>{if(player&&player.pauseVideo)player.pauseVideo()};
  function onYouTubeIframeAPIReady(){player=new YT.Player('player',{host:'https://www.youtube-nocookie.com',videoId:'__ID__',playerVars:{start:start,end:end,playsinline:1,rel:0,origin:'https://riff-ladder.local'},events:{onReady:()=>window.playerReady=true,onStateChange:e=>{if(e.data===0&&shouldLoop){player.seekTo(start,true);player.playVideo()}},onError:e=>{window.playerError=e.data;window.chrome.webview.postMessage({error:e.data})}}})}
  setInterval(()=>{if(player&&player.getPlayerState&&player.getPlayerState()===1&&shouldLoop&&player.getCurrentTime()>=end-.1){player.seekTo(start,true);player.playVideo()}},100);
  var tag=document.createElement('script');tag.src='https://www.youtube.com/iframe_api';document.body.appendChild(tag);
  </script></body></html>
  """.Replace("__ID__",id).Replace("__LOOP__",loop?"true":"false").Replace("__START__",start.ToString()).Replace("__END__",end.ToString());
 }
 private async void LoopChanged(object sender,RoutedEventArgs e)
 {
  if(!ready||videoView?.CoreWebView2 is not {} core)return;
  try{await core.ExecuteScriptAsync("window.setLoop&&window.setLoop("+(LoopCheck.IsChecked==true?"true":"false")+")");}catch(Exception){}
 }
 private async void PauseVideo(){if(videoView?.CoreWebView2 is not {} core)return;try{await core.ExecuteScriptAsync("window.pauseRiff&&window.pauseRiff()");}catch(Exception){}}
 private void CloseVideo(){videoView?.Dispose();videoView=null;VideoSurface?.Children.Clear();if(VideoPlaceholder is not null)VideoPlaceholder.Visibility=Visibility.Visible;}
 private void OpenVideoExternal(object sender,RoutedEventArgs e)
 {
  if(Selected is not {} r||r.Video.Length==0){StatusText.Text="Önce karta bir video bağlantısı ekle.";return;}
  Pause();PauseVideo();var url=Riff.YouTubeId(r.Video)is {} id?$"https://www.youtube.com/watch?v={id}&t={r.StartSeconds}s":r.Video;
  Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
 }
}
