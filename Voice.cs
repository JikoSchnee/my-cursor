#if HONEY
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

sealed class Voice
{
    public static readonly int[] Ids = {0,13,1,2,9,16,12,23,34};
    public readonly int[] Level = new int[48];
    public readonly bool[] Muted = new bool[48];
    readonly short[][] clips = new short[35][];
    readonly Random random = new Random();
    readonly string settings;
    static readonly int[] Channels = {0,13,1,2,9,16,12,23,34,35,38,39,40,41,42,46,47};
    public static readonly int[][] Actions = {
        new[]{12,23},null,null,new[]{9},new[]{9},new[]{1,2},new[]{1,2},new[]{1,2},null,null,null,new[]{16},new[]{9}
    };
    int action=-1;
    int offset;
    bool wasFaint;
    double nextIdle;
    public int Current { get; private set; }
    public bool Preview { get; private set; }
    public bool Crying { get; private set; }
    public bool SaveFailed { get; private set; }

    public Voice(string path)
    {
        settings = path;
        foreach (int id in Channels)
        {
            Level[id] = id == 0 ? 60 : 100;
            if (id == 0 || id>=35) continue;
            using (var reader = new BinaryReader(typeof(Voice).Assembly.GetManifestResourceStream(id.ToString("00") + ".wav")))
            {
                reader.BaseStream.Position = 20;
                if (reader.ReadInt16()!=1 || reader.ReadInt16()!=1 || reader.ReadInt32()!=24000)
                    throw new InvalidDataException("语音需要 24 kHz 单声道 PCM");
                reader.BaseStream.Position = 34;
                if (reader.ReadInt16()!=16 || reader.ReadInt32()!=0x61746164) throw new InvalidDataException();
                int length = reader.ReadInt32();
                clips[id] = new short[length/2];
                Buffer.BlockCopy(reader.ReadBytes(length),0,clips[id],0,length);
            }
        }
        try {
            if (File.Exists(path)) foreach (string line in File.ReadAllLines(path)) {
                string[] fields = line.Split(',');
                int id, value;
                if (fields.Length==3 && int.TryParse(fields[0],out id) && Array.IndexOf(Channels,id)>=0 &&
                    int.TryParse(fields[1],out value) && value>=0 && value<=100) {
                    Level[id]=value;
                    Muted[id]=fields[2]=="1";
                }
            }
        } catch (IOException) { SaveFailed=true; } catch (UnauthorizedAccessException) { SaveFailed=true; }
    }

    public void Save()
    {
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(settings));
            File.WriteAllLines(settings,Array.ConvertAll(Channels,id=>id+","+Level[id]+","+(Muted[id]?1:0)));
            SaveFailed=false;
        } catch (IOException) { SaveFailed=true; } catch (UnauthorizedAccessException) { SaveFailed=true; }
    }

    public double Gain(int id) { return Muted[0] || Muted[id] ? 0 : Level[0]*Level[id]/10000.0; }
    public double ActionGain(int index) { return index<0 ? 1 : Muted[35+index] ? 0 : Level[35+index]/100.0; }
    public void Play(int id, bool preview=false, int index=-1) { action=index; Current=id; Preview=preview; offset=0; }
    public void PreviewAction(int index) {
        int[] ids=Actions[index];
        Play(ids[random.Next(ids.Length)],true,index);
    }
    public void Reset() { Play(0); nextIdle=0; Crying=wasFaint=false; }
    public void Update(double dt, Pose pose, bool click, int button=0, bool chasing=false, bool panelInput=false)
    {
        if (Preview) return;
        if(panelInput && pose!=Pose.Dizzy && pose!=Pose.Snack) {
            if(Current==9) Play(0);
            pose=Pose.Idle; chasing=false; click=false;
        }
        // An active pursuit owns one continuous playback cursor, even through walk and turn frames.
        bool continuing=Current==9 && chasing && pose!=Pose.Dizzy && pose!=Pose.Snack;
        Crying = continuing || pose==Pose.Run || pose==Pose.Jump || pose==Pose.Typing;
        bool fell=pose==Pose.Dizzy && !wasFaint;
        wasFaint=pose==Pose.Dizzy;
        bool idle=pose==Pose.Snack && !click;
        nextIdle=idle ? nextIdle-dt : 0;
        if (fell) Play(16,false,11);
        if (wasFaint) return;
        if (click && !continuing) { Play(random.Next(1,3),false,button==4?7:button==2?6:5); return; }
        if ((Current==9 && !Crying) || ((Current==12 || Current==23) && !idle)) Play(0);
        int cryingAction=pose==Pose.Typing?12:pose==Pose.Jump?4:3;
        if (Current==9 && (pose==Pose.Run || pose==Pose.Jump || pose==Pose.Typing)) action=cryingAction;
        if (Current!=0) return;
        if (Crying) Play(9,false,cryingAction);
        else if (idle && nextIdle<=0) {
            Play(random.Next(2)==0 ? 12 : 23,false,0);
            nextIdle=random.Next(60,121);
        }
    }

    public void Render(short[] buffer)
    {
        int pos=0;
        while (Current!=0 && pos<buffer.Length) {
            short[] src=clips[Current];
            double gain=Gain(Current)*ActionGain(action);
            int end=pos+Math.Min(buffer.Length-pos,src.Length-offset);
            while(pos<end) buffer[pos++]=(short)(src[offset++]*gain);
            if (offset==src.Length) {
                if (!Preview && Current==9 && Crying) offset=0;
                else Play(0);
            }
        }
        Array.Clear(buffer,pos,buffer.Length-pos);
    }
}

// Three 32 ms PCM buffers. All state changes and writes run on the WinForms thread.
sealed class Output : IDisposable
{
    [StructLayout(LayoutKind.Sequential, Pack=2)]
    struct Format { public ushort type,channels; public uint rate,bytes; public ushort align,bits,extra; }
    [StructLayout(LayoutKind.Sequential)]
    struct Header {
        public IntPtr data; public uint length,recorded; public IntPtr user;
        public uint flags,loops; public IntPtr next,reserved;
    }
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr device,int id,ref Format format,IntPtr callback,IntPtr instance,uint flags);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr d,IntPtr h,int size);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr d,IntPtr h,int size);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr d,IntPtr h,int size);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr d);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr d);
    readonly int size=Marshal.SizeOf(typeof(Header));
    readonly IntPtr[] blocks=new IntPtr[3];
    readonly short[] samples=new short[768];
    readonly Timer timer=new Timer {Interval=12};
    readonly Voice voice;
    IntPtr device;
    int index;
    public bool Available { get { return device!=IntPtr.Zero; } }
    public Output(Voice voice)
    {
        this.voice=voice;
        timer.Tick+=delegate { Pump(); };
        var format=new Format {type=1,channels=1,rate=24000,bytes=48000,align=2,bits=16};
        if (waveOutOpen(out device,-1,ref format,IntPtr.Zero,IntPtr.Zero,0)!=0) { device=IntPtr.Zero; return; }
        for(int i=0;i<blocks.Length;i++) {
            IntPtr block=Marshal.AllocHGlobal(size+samples.Length*2);
            var header=new Header {data=block+size,length=(uint)samples.Length*2};
            Marshal.StructureToPtr(header,block,false);
            if (waveOutPrepareHeader(device,block,size)!=0) { Marshal.FreeHGlobal(block); Close(); return; }
            blocks[i]=block;
        }
        timer.Start();
    }
    public void Pump()
    {
        if (!Available) return;
        for (int i=0;i<blocks.Length && voice.Current!=0;i++) {
            IntPtr block=blocks[index];
            Header header=(Header)Marshal.PtrToStructure(block,typeof(Header));
            if ((header.flags & 16)!=0) break; // WHDR_INQUEUE
            voice.Render(samples);
            Marshal.Copy(samples,0,header.data,samples.Length);
            if (waveOutWrite(device,block,size)!=0) { Close(); return; }
            index=(index+1)%blocks.Length;
        }
    }
    public void Flush() { if (Available) waveOutReset(device); index=0; }
    void Close()
    {
        timer.Stop();
        if (!Available) return;
        Flush();
        foreach (var block in blocks) if (block!=IntPtr.Zero) {
            waveOutUnprepareHeader(device,block,size);
            Marshal.FreeHGlobal(block);
        }
        waveOutClose(device);
        device=IntPtr.Zero;
    }
    public void Dispose() { Close(); timer.Dispose(); }
}
#endif
