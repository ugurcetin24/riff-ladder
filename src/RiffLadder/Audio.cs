using System.Runtime.InteropServices;

namespace RiffLadder;
// One PCM buffer contains the whole round: beat spacing follows the audio sample clock, not UI ticks.
public sealed class MetronomeAudio : IDisposable
{
 public const int SampleRate=44100;
 private IntPtr device,buffer,header;
 [StructLayout(LayoutKind.Sequential,Pack=2)] private struct Format { public ushort tag,channels;public uint rate,bytesPerSecond;public ushort blockAlign,bits,extra; }
 [StructLayout(LayoutKind.Sequential)] private struct Header { public IntPtr data;public uint length,recorded;public UIntPtr user;public uint flags,loops;public IntPtr next;public UIntPtr reserved; }
 [DllImport("winmm.dll")]private static extern uint waveOutOpen(out IntPtr h,uint id,ref Format format,IntPtr callback,IntPtr instance,uint flags);
 [DllImport("winmm.dll")]private static extern uint waveOutPrepareHeader(IntPtr h,IntPtr header,uint size);
 [DllImport("winmm.dll")]private static extern uint waveOutWrite(IntPtr h,IntPtr header,uint size);
 [DllImport("winmm.dll")]private static extern uint waveOutReset(IntPtr h);
 [DllImport("winmm.dll")]private static extern uint waveOutUnprepareHeader(IntPtr h,IntPtr header,uint size);
 [DllImport("winmm.dll")]private static extern uint waveOutClose(IntPtr h);
 public static byte[] Render(int bpm,int bars,bool countIn,double volume)
 {
  if(bpm is <30 or >240 || bars is <1 or >16 || !double.IsFinite(volume)||volume<0||volume>1)throw new ArgumentOutOfRangeException(nameof(bpm));
  var beats=bars*4+(countIn?4:0);var beatSamples=SampleRate*60.0/bpm;
  var samples=(int)Math.Ceiling(beats*beatSamples);var pcm=new byte[samples*2];
  for(int beat=0;beat<beats;beat++)
  {
   int offset=(int)Math.Round(beat*beatSamples);bool accent=beat%4==0;
   var freq=countIn&&beat<4?880:(accent?1760:1200);
   for(int i=0;i<1323&&offset+i<samples;i++)
   {
    var t=i/(double)SampleRate;var sample=(short)(Math.Sin(2*Math.PI*freq*t)*Math.Exp(-t*150)*volume*(accent?24000:17000));
    pcm[(offset+i)*2]=(byte)(sample&255);pcm[(offset+i)*2+1]=(byte)((sample>>8)&255);
   }
  }
  return pcm;
 }
 public void Play(int bpm,int bars,bool countIn,double volume,double offsetMs)
 {
  Dispose();var all=Render(bpm,bars,countIn,volume);var skip=Math.Clamp((int)(offsetMs*SampleRate/1000)*2,0,all.Length);
  if(skip==all.Length)return;
  var format=new Format{tag=1,channels=1,rate=SampleRate,bytesPerSecond=SampleRate*2,blockAlign=2,bits=16};
  try
  {
   Check(waveOutOpen(out device,uint.MaxValue,ref format,IntPtr.Zero,IntPtr.Zero,0));
   buffer=Marshal.AllocHGlobal(all.Length-skip);Marshal.Copy(all,skip,buffer,all.Length-skip);
   var value=new Header{data=buffer,length=(uint)(all.Length-skip)};header=Marshal.AllocHGlobal(Marshal.SizeOf<Header>());Marshal.StructureToPtr(value,header,false);
   Check(waveOutPrepareHeader(device,header,(uint)Marshal.SizeOf<Header>()));Check(waveOutWrite(device,header,(uint)Marshal.SizeOf<Header>()));
  }catch{Dispose();throw;}
 }
 private static void Check(uint result){if(result!=0)throw new InvalidOperationException("Ses aygıtı açılamadı ("+result+"). Bilgisayarın ses çıkışını kontrol et.");}
 public void Dispose()
 {
  if(device!=IntPtr.Zero){waveOutReset(device);if(header!=IntPtr.Zero)waveOutUnprepareHeader(device,header,(uint)Marshal.SizeOf<Header>());waveOutClose(device);device=IntPtr.Zero;}
  if(header!=IntPtr.Zero){Marshal.FreeHGlobal(header);header=IntPtr.Zero;}if(buffer!=IntPtr.Zero){Marshal.FreeHGlobal(buffer);buffer=IntPtr.Zero;}
 }
}
