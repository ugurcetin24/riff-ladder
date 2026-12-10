using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace RiffLadder;
public sealed class CardEditor : Window
{
 public Riff? Result { get; private set; }
 private readonly Riff card;private readonly Store store;private string? imageSource;
 private readonly Dictionary<string,TextBox> fields=[];
 private static Brush B(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
 public CardEditor(Window owner,Store store,Riff? original=null)
 {
  this.store=store;card=original is null?new Riff():Store.Clone(original);WindowTheme.Apply(this);
  Owner=owner;Title=original is null?"Yeni riff kartı":"Riff kartını düzenle";Width=770;Height=800;MinHeight=650;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=B("#141219");Foreground=Brushes.White;FontFamily=owner.FontFamily;
  var outer=new Grid{Margin=new Thickness(28)};outer.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});outer.RowDefinitions.Add(new RowDefinition());outer.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  outer.Children.Add(new TextBlock{Text=Title,FontSize=26,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,22)});
  var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Grid.SetRow(scroll,1);outer.Children.Add(scroll);var p=new StackPanel{Margin=new Thickness(0,0,12,0)};scroll.Content=p;
  Add(p,"İsim","Name",card.Name,"Ör. Solonun giriş kısmı");
  var pair=new Grid();pair.ColumnDefinitions.Add(new ColumnDefinition());pair.ColumnDefinitions.Add(new ColumnDefinition());p.Children.Add(pair);
  var left=new StackPanel{Margin=new Thickness(0,0,8,0)};var right=new StackPanel{Margin=new Thickness(8,0,0,0)};Grid.SetColumn(right,1);pair.Children.Add(left);pair.Children.Add(right);
  Add(left,"Şarkı / sanatçı (isteğe bağlı)","Song",card.Song);Add(right,"Çalışacağın bölüm (isteğe bağlı)","Section",card.Section,"Ör. 1–4. ölçüler");
  var numbers=new UniformGrid{Columns=4};p.Children.Add(numbers);
  Add(numbers,"Çalışma BPM","Bpm",card.Bpm.ToString());Add(numbers,"Hedef BPM","Goal",card.Goal.ToString());Add(numbers,"Artış adımı","Step",card.Step.ToString());Add(numbers,"Tur: ölçü sayısı","Bars",card.Bars.ToString());
  p.Children.Add(new TextBlock{Text="BPM 30–240 · Artış 1–30 · Tur 1–16 ölçü (4/4)",Foreground=B("#958B9D"),FontSize=11,Margin=new Thickness(0,0,0,20)});
  Label(p,"TAB görseli (isteğe bağlı)");var imageRow=new DockPanel{Margin=new Thickness(0,0,0,7)};
  var choose=new Button{Content="Görsel seç",Padding=new Thickness(14,10,14,10)};DockPanel.SetDock(choose,Dock.Right);imageRow.Children.Add(choose);
  var imageLabel=new TextBlock{Text=card.Image.Length>0?"✓  TAB görseli ekli":"Henüz görsel seçilmedi",Foreground=B("#A89AAD"),VerticalAlignment=VerticalAlignment.Center,FontSize=12};imageRow.Children.Add(imageLabel);p.Children.Add(imageRow);
  choose.Click+=(_,_)=>{var dialog=new OpenFileDialog{Filter="TAB görselleri|*.png;*.jpg;*.jpeg;*.bmp"};if(dialog.ShowDialog(this)!=true)return;try{LoadImage(dialog.FileName);imageSource=dialog.FileName;imageLabel.Text="✓  "+System.IO.Path.GetFileName(imageSource);}catch(Exception ex){MessageBox.Show(this,"Görsel açılamadı.\n"+ex.Message,"TAB görseli");}};
  p.Children.Add(new TextBlock{Text="Görselin bir kopyası saklanır. Kaydettikten sonra Bölge seç ile ölçüleri işaretleyebilirsin.",Foreground=B("#958B9D"),FontSize=10,Margin=new Thickness(0,0,0,20)});
  Add(p,"Video bağlantısı (isteğe bağlı)","Video",card.Video,"YouTube veya başka bir video bağlantısı");
  var timeRow=new UniformGrid{Columns=2};p.Children.Add(timeRow);Add(timeRow,"Başlangıç · dk:sn","Start",Riff.TimeText(card.StartSeconds));Add(timeRow,"Bitiş · dk:sn","End",Riff.TimeText(card.EndSeconds));
  p.Children.Add(new TextBlock{Text="YouTube videolarını seçtiğin aralıkta uygulama içinde döndürebilirsin. Diğer bağlantılar tarayıcıda açılır.",Foreground=B("#958B9D"),FontSize=10,Margin=new Thickness(0,0,0,20)});
  Add(p,"Çalışma notları (isteğe bağlı)","Notes",card.Notes);fields["Notes"].AcceptsReturn=true;fields["Notes"].Height=90;fields["Notes"].TextWrapping=TextWrapping.Wrap;fields["Notes"].VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)};Grid.SetRow(footer,2);outer.Children.Add(footer);
  var cancel=new Button{Content="Vazgeç",IsCancel=true,Margin=new Thickness(0,0,10,0)};footer.Children.Add(cancel);var save=new Button{Content="Kartı kaydet  ↗",Style=(Style)FindResource("Primary"),IsDefault=true};footer.Children.Add(save);save.Click+=Save;
  Content=outer;Loaded+=(_,_)=>fields["Name"].Focus();
 }
 private static void Label(Panel panel,string text)=>panel.Children.Add(new TextBlock{Text=text,Foreground=B("#B7A8BD"),FontSize=11,Margin=new Thickness(0,0,0,7)});
 private void Add(Panel panel,string label,string key,string value,string? hint=null)
 {
  var p=new StackPanel{Margin=new Thickness(0,0,8,15)};Label(p,label);var t=new TextBox{Text=value,FontSize=14,MinHeight=43,ToolTip=hint??label,MaxLength=key=="Notes"?4000:key=="Video"?2048:100};System.Windows.Automation.AutomationProperties.SetName(t,label);fields[key]=t;p.Children.Add(t);panel.Children.Add(p);
 }
 private void Save(object sender,RoutedEventArgs e)
 {
  try
  {
   string F(string key)=>fields[key].Text.Trim();
   card.Name=F("Name");card.Song=F("Song");card.Section=F("Section");card.Video=F("Video");card.Notes=F("Notes");
   if(card.Name.Length is <1 or >100)throw new InvalidDataException("Kartına bir isim ver (en fazla 100 karakter).");
   if(!int.TryParse(F("Bpm"),out int bpm)||bpm is <30 or >240||!int.TryParse(F("Goal"),out int goal)||goal is <30 or >240||!int.TryParse(F("Step"),out int step)||step is <1 or >30||!int.TryParse(F("Bars"),out int bars)||bars is <1 or >16)throw new InvalidDataException("BPM 30–240, artış adımı 1–30 ve ölçü sayısı 1–16 arasında olmalı.");
   card.Bpm=bpm;card.Goal=goal;card.Step=step;card.Bars=bars;
   if(!Riff.TryTime(F("Start"),out int start)||!Riff.TryTime(F("End"),out int end)||end<=start)throw new InvalidDataException("Başlangıç ve bitişi 01:12 gibi yaz. Bitiş başlangıçtan sonra olmalı.");
   if(card.Video.Length>0&&(!Uri.TryCreate(card.Video,UriKind.Absolute,out var uri)||uri.Scheme is not("https" or "http")))throw new InvalidDataException("Geçerli bir http veya https video bağlantısı gir.");
   card.StartSeconds=start;card.EndSeconds=end;
   if(imageSource is not null){card.Image=store.CopyImage(imageSource);card.CropX=card.CropY=0;card.CropW=card.CropH=1;}
   Store.Parse(System.Text.Json.JsonSerializer.Serialize(new AppData{Riffs=[card]},Store.Json));Result=card;DialogResult=true;
  }catch(Exception ex)when(ex is InvalidDataException or IOException or UnauthorizedAccessException){MessageBox.Show(this,ex.Message,"Kartı kontrol et",MessageBoxButton.OK,MessageBoxImage.Information);}
 }
 public static BitmapImage LoadImage(string path)
 {
  if(new FileInfo(path).Length>30_000_000)throw new InvalidDataException("TAB görseli 30 MB'den küçük olmalı.");
  using var stream=File.OpenRead(path);var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);if((long)decoder.Frames[0].PixelWidth*decoder.Frames[0].PixelHeight>40_000_000)throw new InvalidDataException("Görsel 40 megapikselden küçük olmalı.");stream.Position=0;
  var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=stream;image.EndInit();image.Freeze();return image;
 }
}
public sealed class CropWindow : Window
{
 public Rect Selection {get;private set;}
 private readonly Canvas canvas;private readonly Rectangle rectangle;private Point? start;private readonly double w,h;
 public CropWindow(Window owner,BitmapSource image,Riff card)
 {
  Owner=owner;Title="Çalışacağın TAB bölgesini seç";WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;Background=(Brush)new BrushConverter().ConvertFromString("#141219")!;WindowTheme.Apply(this);
  double scale=Math.Min(900.0/image.PixelWidth,500.0/image.PixelHeight);w=image.PixelWidth*scale;h=image.PixelHeight*scale;Width=Math.Max(510,w+64);Height=h+195;
  var panel=new StackPanel{Margin=new Thickness(24)};panel.Children.Add(new TextBlock{Text="Fareyle çalışacağın ölçülerin etrafını çiz.",FontSize=16,Margin=new Thickness(0,0,0,17)});
  canvas=new Canvas{Width=w,Height=h,Background=Brushes.White,Cursor=Cursors.Cross};canvas.Children.Add(new Image{Source=image,Width=w,Height=h,Stretch=Stretch.Fill});
  rectangle=new Rectangle{Stroke=(Brush)new BrushConverter().ConvertFromString("#F34A5B")!,StrokeThickness=2,Fill=new SolidColorBrush(Color.FromArgb(45,243,74,91)),IsHitTestVisible=false};canvas.Children.Add(rectangle);panel.Children.Add(canvas);
  Selection=new Rect(card.CropX,card.CropY,card.CropW,card.CropH);Draw(new Rect(card.CropX*w,card.CropY*h,card.CropW*w,card.CropH*h));
  canvas.MouseLeftButtonDown+=(_,e)=>{start=Clamp(e.GetPosition(canvas));canvas.CaptureMouse();Draw(new Rect(start.Value,start.Value));};
  canvas.MouseMove+=(_,e)=>{if(start is {} s)Draw(new Rect(s,Clamp(e.GetPosition(canvas))));};
  canvas.MouseLeftButtonUp+=(_,e)=>{if(start is not {} s)return;var area=new Rect(s,Clamp(e.GetPosition(canvas)));start=null;canvas.ReleaseMouseCapture();if(area.Width>=4&&area.Height>=4)Selection=new Rect(area.X/w,area.Y/h,area.Width/w,area.Height/h);else Draw(new Rect(Selection.X*w,Selection.Y*h,Selection.Width*w,Selection.Height*h));};
  var button=new Button{Content="Bu bölgeyi kullan  ↗",Style=(Style)FindResource("Primary"),Margin=new Thickness(0,18,0,0),HorizontalAlignment=HorizontalAlignment.Right};button.Click+=(_,_)=>DialogResult=true;panel.Children.Add(button);Content=panel;
 }
 private Point Clamp(Point p)=>new(Math.Clamp(p.X,0,w),Math.Clamp(p.Y,0,h));
 private void Draw(Rect area){Canvas.SetLeft(rectangle,area.X);Canvas.SetTop(rectangle,area.Y);rectangle.Width=area.Width;rectangle.Height=area.Height;}
}
