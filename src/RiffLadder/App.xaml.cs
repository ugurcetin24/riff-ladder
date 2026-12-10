using System.Globalization;
using System.IO;
using System.Windows;

namespace RiffLadder;
public partial class App : Application
{
 public static readonly CultureInfo Turkish=CultureInfo.GetCultureInfo("tr-TR");private Mutex? gate;
 protected override void OnStartup(StartupEventArgs e)
 {
  base.OnStartup(e);
  if(e.Args.Contains("--video-test"))
  {
   ShutdownMode=ShutdownMode.OnExplicitShutdown;
   DispatcherUnhandledException+=(_,args)=>{args.Handled=true;Abort(args.Exception,Path.Combine(AppContext.BaseDirectory,"video-test-failure.txt"));};
   RunVideoTest();return;
  }
  if(e.Args.Contains("--self-test"))
  {
   ShutdownMode=ShutdownMode.OnExplicitShutdown;
   DispatcherUnhandledException+=(_,args)=>{args.Handled=true;Abort(args.Exception,Path.Combine(AppContext.BaseDirectory,"test-failure.txt"));};
   try{SelfTest.Run();Shutdown(0);}catch(Exception ex){Abort(ex,Path.Combine(AppContext.BaseDirectory,"test-failure.txt"));}return;
  }
  int index=Array.IndexOf(e.Args,"--data-dir");var path=index>=0&&index+1<e.Args.Length?Path.GetFullPath(e.Args[index+1]):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RiffLadder");
  var key=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(path.ToUpperInvariant())))[..24];
  gate=new Mutex(true,"Local\\RiffLadder-"+key,out bool first);if(!first){MessageBox.Show("Riff Ladder zaten açık. Görev çubuğundaki pencereyi kullanabilirsin.","Riff Ladder");Shutdown();return;}
  // A rendering fault must never spawn a modal dialog loop or continue retrying a broken visual tree.
  DispatcherUnhandledException+=(_,args)=>
  {
   args.Handled=true;
   try{(MainWindow as MainWindow)?.EmergencyStop();}catch{}
   Abort(args.Exception,Path.Combine(path,"last-error.txt"));
  };
  try{var store=new Store(path);new MainWindow(store,store.Load()).Show();}catch(Exception ex){MessageBox.Show("Uygulama başlatılamadı. Dosyaların korundu.\n\n"+ex.Message,"Riff Ladder");Shutdown(1);}
 }
 protected override void OnExit(ExitEventArgs e){gate?.Dispose();base.OnExit(e);}
 private static void Abort(Exception exception,string log)
 {
  try{File.WriteAllText(log,exception.ToString());}catch{}
  Environment.Exit(1);
 }
 private async void RunVideoTest()
 {
  try{await VideoTest.RunAsync();Shutdown(0);}catch(Exception ex){Abort(ex,Path.Combine(AppContext.BaseDirectory,"video-test-failure.txt"));}
 }
}
