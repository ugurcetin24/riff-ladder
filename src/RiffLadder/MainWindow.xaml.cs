using Microsoft.Win32;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace RiffLadder;
public partial class MainWindow : Window
{
 private readonly Store store;private AppData data;private Guid? selectedId;
 private readonly RoundClock clock=new(()=>Stopwatch.GetTimestamp()*1000.0/Stopwatch.Frequency);
 private readonly MetronomeAudio audio=new();private readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(35)};
 private double lastCheckpoint;private bool ready;private Riff? Selected=>data.Riffs.FirstOrDefault(r=>r.Id==selectedId);
 private static Brush B(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
 [DllImport("dwmapi.dll")]private static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 public MainWindow(Store store,AppData data)
 {
  this.store=store;this.data=data;InitializeComponent();CountInCheck.IsChecked=data.CountIn;VolumeSlider.Value=data.Volume;
  SourceInitialized+=(_,_)=>{int dark=1;DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,20,ref dark,sizeof(int));};
  ready=true;timer.Tick+=(_,_)=>Tick();timer.Start();RefreshLibrary();RefreshHistory();SelectPage("library");
  if(data.Active is {} active){selectedId=active.RiffId;clock.Restore(active.ElapsedMs);OpenCard(active.RiffId);StatusText.Text=active.Completed?"Son turun sonucu seni bekliyor. Temizdi veya Tekrar çalış ile kaydet.":"Yarım kalan turun korundu. Devam et ile sürdürebilirsin.";}
  if(store.Recovery is {} recovery)StatusText.Text=recovery;
 }
 private bool Commit(AppData candidate)
 {
  try{store.Save(candidate);data=candidate;SaveBadge.Text="●  Yerel kayıt · Otomatik yedek";return true;}
  catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or InvalidDataException){SaveBadge.Text="●  Kayıt hatası · Tekrar dene";MessageBox.Show(this,"Kayıt tamamlanamadı. Sonuç korunuyor; tekrar deneyebilirsin.\n\n"+ex.Message,"Kayıt hatası",MessageBoxButton.OK,MessageBoxImage.Warning);return false;}
 }
 private void Capture(AppData candidate)
 {
  candidate.CountIn=CountInCheck.IsChecked==true;candidate.Volume=VolumeSlider.Value;
  if(candidate.Active is {} active)active.ElapsedMs=Math.Min(active.DurationMs,clock.ElapsedMs);
 }
 private bool Checkpoint(){var candidate=Store.Clone(data);Capture(candidate);return Commit(candidate);}
 private void Pause()
 {
  if(!clock.Running)return;clock.Pause();audio.Dispose();Checkpoint();UpdatePractice();
 }
 private void Tick()
 {
  if(data.Active is not {} active||!clock.Running)return;
  if(clock.ElapsedMs>=active.DurationMs)
  {
   clock.Pause();clock.Restore(active.DurationMs);audio.Dispose();active.Completed=true;Checkpoint();StatusText.Text="Tur tamam. Temiz çaldıysan bir basamak daha çık.";UpdatePractice();return;
  }
  if(clock.ElapsedMs-lastCheckpoint>=5000){lastCheckpoint=clock.ElapsedMs;if(!Checkpoint()){clock.Pause();audio.Dispose();StatusText.Text="Kayıt hatası nedeniyle tur duraklatıldı.";}}
  UpdateRoundDisplay();
 }
 private void SelectPage(string page)
 {
  LibraryPage.Visibility=page=="library"?Visibility.Visible:Visibility.Collapsed;HistoryPage.Visibility=page=="history"?Visibility.Visible:Visibility.Collapsed;PracticePage.Visibility=page=="practice"?Visibility.Visible:Visibility.Collapsed;
  BackButton.Visibility=page=="practice"?Visibility.Visible:Visibility.Collapsed;
  LibraryNav.Background=B(page!="history"?"#35212A":"#141219");LibraryNav.Foreground=B(page!="history"?"#F57683":"#958B9D");HistoryNav.Background=B(page=="history"?"#35212A":"#141219");HistoryNav.Foreground=B(page=="history"?"#F57683":"#958B9D");
  if(page!="practice")CloseVideo();
  if(page=="library"){PageTitle.Text="Kendi ritminde yüksel.";PageSubtitle.Text="Bir bölüm seç. Temiz çal. Bir basamak daha çık.";RefreshLibrary();}
  if(page=="history"){PageTitle.Text="Her tur bir iz bırakır.";PageSubtitle.Text="Temiz tekrarların ve tempo basamakların burada.";RefreshHistory();}
 }
 private void ShowLibrary(object sender,RoutedEventArgs e){Pause();SelectPage("library");}
 private void ShowHistory(object sender,RoutedEventArgs e){Pause();SelectPage("history");}
 private void OpenRiffCommand(object sender,ExecutedRoutedEventArgs e){if(e.Parameter is Riff r)OpenCard(r.Id);}
 private void OpenCard(Guid id)
 {
  Pause();
  if(data.Active is {} active&&active.RiffId!=id){StatusText.Text="Önce yarım kalan turu tamamla veya sıfırla.";id=active.RiffId;}
  CloseVideo();selectedId=id;SelectPage("practice");RefreshSelected();SelectReference(Selected?.Image.Length>0?"tab":Selected?.Video.Length>0?"video":"notes");UpdatePractice();
 }
 private void RefreshLibrary()
 {
  RiffStat.Text=data.Riffs.Count.ToString();TodayStat.Text=data.Attempts.Count(a=>a.At.LocalDateTime.Date==DateTime.Today).ToString();GoalStat.Text=data.Riffs.Count(r=>r.Best>=r.Goal).ToString();
  RiffCards.ItemsSource=data.Riffs.OrderByDescending(r=>r.Created).ToList();LibraryCount.Text=$"{data.Riffs.Count} kart";EmptyLibrary.Visibility=data.Riffs.Count==0?Visibility.Visible:Visibility.Collapsed;
 }
 private void RefreshSelected()
 {
  if(Selected is not {} r)return;PageTitle.Text=r.Name;PageTitle.TextTrimming=TextTrimming.CharacterEllipsis;PageTitle.TextWrapping=TextWrapping.NoWrap;PageTitle.MaxWidth=650;PageTitle.HorizontalAlignment=HorizontalAlignment.Left;
  PageSubtitle.Text=string.Join("  ·  ",new[]{r.Song,r.Section}.Where(s=>!string.IsNullOrWhiteSpace(s)));if(PageSubtitle.Text.Length==0)PageSubtitle.Text="Bugün bir basamak daha.";
  NotesText.Text=string.IsNullOrWhiteSpace(r.Notes)?"Bu riff için henüz not eklemedin. Kartı düzenleyerek parmak pozisyonlarını veya takıldığın noktaları yazabilirsin.":r.Notes;
  LoadTab();VideoRangeLabel.Text=r.Video.Length>0?r.RangeLabel:"";
  VideoDescription.Text=r.Video.Length==0?"Kartı düzenleyerek video bağlantısı ve zaman aralığı ekle.":Riff.YouTubeId(r.Video)is not null?"Video yüklendiğinde oynat düğmesine bas. Seçili aralık döngüde tekrar eder.":"Bu bağlantıyı Tarayıcıda aç ile görüntüleyebilirsin.";
  LoadVideoButton.Visibility=Riff.YouTubeId(r.Video)is not null?Visibility.Visible:Visibility.Collapsed;
  BestLabel.Text=r.Best>0?$"En iyi: {r.Best} BPM":"İlk temiz turunu bekliyor";
  var recent=data.Attempts.Where(a=>a.RiffId==r.Id).OrderByDescending(a=>a.At).Take(5).ToList();RecentAttempts.ItemsSource=recent;EmptyAttempts.Visibility=recent.Count==0?Visibility.Visible:Visibility.Collapsed;
 }
 private void NewRiff(object sender,RoutedEventArgs e)
 {
  Pause();var editor=new CardEditor(this,store);if(editor.ShowDialog()!=true||editor.Result is not {} r)return;
  var candidate=Store.Clone(data);Capture(candidate);candidate.Riffs.Add(r);if(!Commit(candidate))return;RefreshLibrary();
  if(data.Active is null)OpenCard(r.Id);else{SelectPage("library");StatusText.Text="Kart eklendi. Yarım kalan turun da korunuyor.";}
 }
 private void EditRiff(object sender,RoutedEventArgs e)
 {
  if(Selected is not {} r)return;Pause();if(data.Active is not null){StatusText.Text="Kartı düzenlemek için önce bu turu tamamla veya sıfırla.";return;}
  var editor=new CardEditor(this,store,r);if(editor.ShowDialog()!=true||editor.Result is not {} changed)return;
  var candidate=Store.Clone(data);Capture(candidate);candidate.Riffs[candidate.Riffs.FindIndex(x=>x.Id==r.Id)]=changed;if(!Commit(candidate))return;OpenCard(changed.Id);StatusText.Text="✓  Riff kartın güncellendi.";
 }
 private void ToggleRound(object? sender,RoutedEventArgs? e)
 {
  if(Selected is not {} r||data.Active?.Completed==true)return;
  if(clock.Running){Pause();StatusText.Text="Tur duraklatıldı. Hazır olduğunda devam et.";return;}
  if(data.Active is null)
  {
   var candidate=Store.Clone(data);Capture(candidate);candidate.Active=new ActiveRound{RiffId=r.Id,Bpm=r.Bpm,Bars=r.Bars,CountIn=CountInCheck.IsChecked==true};if(!Commit(candidate))return;clock.Restore(0);lastCheckpoint=0;
  }
  var active=data.Active!;
  try{audio.Play(active.Bpm,active.Bars,active.CountIn,VolumeSlider.Value,clock.ElapsedMs);clock.Start();Keyboard.ClearFocus();Focus();StatusText.Text="Temiz çal. Her ölçü bir adım.";}
  catch(Exception ex){audio.Dispose();StatusText.Text=ex.Message;}
  UpdatePractice();
 }
 private void UpdatePractice()
 {
  if(Selected is not {} r)return;var active=data.Active;bool has=active is not null,complete=active?.Completed==true;
  BpmLabel.Text=(active?.Bpm??r.Bpm).ToString();GoalLabel.Text=$"Hedef {r.Goal} BPM";GoalProgress.Value=r.Progress;
  TempoControls.IsEnabled=!has;CountInCheck.IsEnabled=!has;VolumeSlider.IsEnabled=!clock.Running;
  StartButton.Visibility=complete?Visibility.Collapsed:Visibility.Visible;StartButton.Content=clock.Running?"Ⅱ  Duraklat":has?"▶  Devam et":"▶  Turu başlat";
  CancelButton.IsEnabled=has;OutcomePanel.Visibility=complete?Visibility.Visible:Visibility.Collapsed;
  CleanButton.Content=r.Bpm>=r.Goal?"✓  Temizdi · Hedefteyim":$"✓  Temizdi · {Math.Min(r.Goal,r.Bpm+r.Step)} BPM'ye çık";
  StepHint.Text=$"Temiz tur: +{r.Step} BPM. Tekrar çalış: aynı tempo. Değerlendirmeyi sen yaparsın.";UpdateRoundDisplay();
 }
 private void UpdateRoundDisplay()
 {
  if(Selected is not {} r)return;var active=data.Active;var elapsed=active is null?0:Math.Min(clock.ElapsedMs,active.DurationMs);
  double beatMs=60000.0/(active?.Bpm??r.Bpm);int beat=(int)(elapsed/beatMs);int countIn=active?.CountIn==true?4:0;
  bool preparing=active is not null&&beat<countIn;var fraction=elapsed%beatMs/beatMs;
  for(int i=0;i<4;i++)((System.Windows.Shapes.Ellipse)BeatLights.Children[i]).Fill=B(clock.Running&&beat%4==i&&fraction<.50?"#F34A5B":"#39232D");
  RoundLabel.Text=active?.Completed==true?"Tur tamamlandı  ✓":preparing?$"Hazırlık  {Math.Min(4,beat+1)} / 4":$"{(active is null?0:Math.Min(active.Bars,(Math.Max(0,beat-countIn)/4)+1))} / {active?.Bars??r.Bars} ölçü · 4/4";
  RoundHint.Text=active?.Completed==true?"Sonucu işaretle, bir sonraki tura geç.":clock.Running?(preparing?"Hazırlan, bir ölçü sonra gir.":$"Vuruş {beat%4+1} / 4 · Kendi ritminde kal."):active is not null?"Tur korundu · Devam edebilirsin.":$"{r.Bars} ölçü · Yaklaşık {Math.Round(r.Bars*4*60.0/r.Bpm)} saniye";
  RoundProgress.Value=active is null?0:elapsed/active.DurationMs*100;
 }
 private void CancelRound(object sender,RoutedEventArgs e)
 {
  if(data.Active is null)return;Pause();if(MessageBox.Show(this,"Bu tur kaydedilmeden sıfırlansın mı? Önceki turların korunacak.","Turu sıfırla",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
  var candidate=Store.Clone(data);Capture(candidate);candidate.Active=null;if(!Commit(candidate))return;clock.Restore(0);UpdatePractice();StatusText.Text="Yeni tur için hazırsın.";
 }
 private void MarkClean(object sender,RoutedEventArgs e)=>SaveOutcome(true);
 private void MarkRepeat(object sender,RoutedEventArgs e)=>SaveOutcome(false);
 private void SaveOutcome(bool clean)
 {
  if(data.Active is not {Completed:true} active||Selected is not {} r)return;
  var candidate=Store.Clone(data);Capture(candidate);
  if(candidate.Attempts.All(a=>a.Id!=active.Id))candidate.Attempts.Add(new Attempt{Id=active.Id,RiffId=r.Id,Name=r.Name,Bpm=active.Bpm,Bars=active.Bars,Clean=clean,At=active.At});
  var card=candidate.Riffs.Single(x=>x.Id==r.Id);if(clean){card.Best=Math.Max(card.Best,active.Bpm);card.Bpm=active.Bpm>=card.Goal?active.Bpm:Math.Min(card.Goal,active.Bpm+card.Step);}candidate.Active=null;
  if(!Commit(candidate))return;clock.Restore(0);RefreshSelected();RefreshLibrary();UpdatePractice();StatusText.Text=clean?$"✓  {active.Bpm} BPM temiz tur kaydedildi. Sıradaki tempo {card.Bpm} BPM.":$"↺  {active.Bpm} BPM turu kaydedildi. Aynı tempoda tekrar çalışabilirsin.";
 }
 private void ChangeBpm(int delta)
 {
  if(Selected is not {} r||data.Active is not null)return;var candidate=Store.Clone(data);Capture(candidate);candidate.Riffs.Single(x=>x.Id==r.Id).Bpm=Math.Clamp(r.Bpm+delta,30,240);if(Commit(candidate))UpdatePractice();
 }
 private void DecreaseBpm(object sender,RoutedEventArgs e)=>ChangeBpm(-1);
 private void IncreaseBpm(object sender,RoutedEventArgs e)=>ChangeBpm(1);
 private void LoadTab()
 {
  if(Selected is not {} r)return;TabImage.Source=null;EmptyTab.Visibility=Visibility.Visible;CropButton.IsEnabled=FullTabButton.IsEnabled=r.Image.Length>0;
  if(r.Image.Length==0)return;
  try
  {
   var image=CardEditor.LoadImage(System.IO.Path.Combine(store.Root,r.Image));
   int x=Math.Clamp((int)(r.CropX*image.PixelWidth),0,image.PixelWidth-1),y=Math.Clamp((int)(r.CropY*image.PixelHeight),0,image.PixelHeight-1);
   var rect=new Int32Rect(x,y,Math.Clamp((int)Math.Round(r.CropW*image.PixelWidth),1,image.PixelWidth-x),Math.Clamp((int)Math.Round(r.CropH*image.PixelHeight),1,image.PixelHeight-y));
   TabImage.Source=new CroppedBitmap(image,rect);EmptyTab.Visibility=Visibility.Collapsed;
  }catch(Exception ex){StatusText.Text="TAB görseli açılamadı: "+ex.Message;}
 }
 private void CropTab(object sender,RoutedEventArgs e)
 {
  if(Selected is not {} r||r.Image.Length==0)return;Pause();try{var image=CardEditor.LoadImage(System.IO.Path.Combine(store.Root,r.Image));var dialog=new CropWindow(this,image,r);if(dialog.ShowDialog()!=true)return;var c=Store.Clone(data);Capture(c);var card=c.Riffs.Single(x=>x.Id==r.Id);card.CropX=dialog.Selection.X;card.CropY=dialog.Selection.Y;card.CropW=dialog.Selection.Width;card.CropH=dialog.Selection.Height;if(Commit(c)){LoadTab();StatusText.Text="✓  Çalışacağın TAB bölgesi kaydedildi.";}}catch(Exception ex){StatusText.Text="Bölge seçilemedi: "+ex.Message;}
 }
 private void ResetCrop(object sender,RoutedEventArgs e)
 {
  if(Selected is not {} r)return;var c=Store.Clone(data);Capture(c);var card=c.Riffs.Single(x=>x.Id==r.Id);card.CropX=card.CropY=0;card.CropW=card.CropH=1;if(Commit(c))LoadTab();
 }
 private void SelectReference(string tab)
 {
  TabPanel.Visibility=tab=="tab"?Visibility.Visible:Visibility.Collapsed;VideoPanel.Visibility=tab=="video"?Visibility.Visible:Visibility.Collapsed;NotesPanel.Visibility=tab=="notes"?Visibility.Visible:Visibility.Collapsed;
  TabActions.Visibility=tab=="tab"?Visibility.Visible:Visibility.Collapsed;VideoActions.Visibility=tab=="video"?Visibility.Visible:Visibility.Collapsed;
  TabButton.Foreground=B(tab=="tab"?"#F57683":"#A397AE");VideoButton.Foreground=B(tab=="video"?"#F57683":"#A397AE");NotesButton.Foreground=B(tab=="notes"?"#F57683":"#A397AE");
  if(tab!="video")PauseVideo();
 }
 private void ShowTab(object sender,RoutedEventArgs e)=>SelectReference("tab");private void ShowVideo(object sender,RoutedEventArgs e)=>SelectReference("video");private void ShowNotes(object sender,RoutedEventArgs e)=>SelectReference("notes");
 private void RefreshHistory()
 {
  var rows=data.Attempts.OrderByDescending(a=>a.At).ToList();HistoryList.ItemsSource=rows;EmptyHistory.Visibility=rows.Count==0?Visibility.Visible:Visibility.Collapsed;HistoryTotal.Text=$"{rows.Count} tur · {rows.Count(a=>a.Clean)} temiz";ActivityBars.Children.Clear();
  var counts=Enumerable.Range(0,14).Select(i=>rows.Count(a=>a.At.LocalDateTime.Date==DateTime.Today.AddDays(i-13))).ToArray();var max=Math.Max(1,counts.Max());
  for(int i=0;i<14;i++){var day=DateTime.Today.AddDays(i-13);var p=new Grid{Margin=new Thickness(5,0,5,0),ToolTip=$"{day:dd.MM}: {counts[i]} tur"};p.RowDefinitions.Add(new RowDefinition());p.RowDefinitions.Add(new RowDefinition{Height=new GridLength(22)});p.Children.Add(new Border{Background=B(counts[i]>0?"#F34A5B":"#322831"),Height=Math.Max(5,counts[i]*85.0/max),CornerRadius=new CornerRadius(4),VerticalAlignment=VerticalAlignment.Bottom});var t=new TextBlock{Text=day.ToString("dd"),Foreground=B("#958B9D"),FontSize=10,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,6,0,0)};Grid.SetRow(t,1);p.Children.Add(t);ActivityBars.Children.Add(p);}
 }
 private void ExportBackup(object sender,RoutedEventArgs e)
 {
  Pause();var dialog=new SaveFileDialog{Filter="Riff Ladder yedeği (*.zip)|*.zip",FileName=$"riff-ladder-yedek-{DateTime.Now:yyyy-MM-dd}.zip"};if(dialog.ShowDialog(this)!=true)return;
  try{var c=Store.Clone(data);Capture(c);store.Export(dialog.FileName,c);StatusText.Text="✓  Kartlar, TAB görselleri ve çalışma geçmişi yedeklendi.";}catch(Exception ex){MessageBox.Show(this,"Yedek tamamlanamadı.\n"+ex.Message,"Yedek al");}
 }
 private void ImportBackup(object sender,RoutedEventArgs e)
 {
  Pause();var dialog=new OpenFileDialog{Filter="Riff Ladder yedeği (*.zip)|*.zip"};if(dialog.ShowDialog(this)!=true)return;
  try{var c=store.Import(dialog.FileName,data,out int added);Capture(c);if(!Commit(c))return;RefreshLibrary();RefreshHistory();if(Selected is not null)RefreshSelected();StatusText.Text=$"✓  {added} riff kartı eklendi. Mevcut kartların ve turların korundu.";}catch(Exception ex){MessageBox.Show(this,"Yedek yüklenemedi. Mevcut kartların korundu.\n"+ex.Message,"Yedek yükle");}
 }
 private void OpenDataFolder(object sender,RoutedEventArgs e)=>Process.Start(new ProcessStartInfo("explorer.exe",store.Root){UseShellExecute=true});
 private void OnKeyDown(object sender,KeyEventArgs e)
 {
  if(e.Key==Key.Space&&PracticePage.Visibility==Visibility.Visible&&Keyboard.FocusedElement is not TextBoxBase&&Keyboard.FocusedElement is not CheckBox&&Keyboard.FocusedElement is not Slider&&videoView?.IsKeyboardFocusWithin!=true){ToggleRound(null,null);e.Handled=true;}
  if(e.Key==Key.Escape&&clock.Running){Pause();e.Handled=true;}
 }
 private void OnClosing(object? sender,CancelEventArgs e)
 {
  clock.Pause();audio.Dispose();if(!Checkpoint()){e.Cancel=true;UpdatePractice();return;}timer.Stop();CloseVideo();
 }
 internal void EmergencyStop()
 {
  timer.Stop();clock.Pause();audio.Dispose();
  try{var candidate=Store.Clone(data);Capture(candidate);store.Save(candidate);}catch{}
 }
}
