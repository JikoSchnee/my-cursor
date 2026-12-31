using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class Pet : Form
{
#if HONEY
    const string NameTag = "天素罗 · 蜜绒";
#elif CHIBI
    const string NameTag = "天素罗 Q 版";
#elif SULUO
    const string NameTag = "天素罗";
#else
    const string NameTag = "橘芽";
#endif
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr source);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UpdateLayeredWindow(IntPtr window, IntPtr target, ref Point pos,
        ref Size size, IntPtr dc, ref Point source, uint key, ref uint blend, uint flags);

    [STAThread]
    static void Main()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        bool first;
        using (var mutex = new System.Threading.Mutex(true, @"Local\SproutCursorPet", out first))
        {
            if (!first) return;
            using (var pet = new Pet()) pet.Run();
        }
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            // Layered, click-through, tool window, never activate.
            p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x08000000;
            return p;
        }
    }

    readonly IntPtr dc, sheet, previous;
    readonly Stopwatch clock = new Stopwatch();
    readonly Preferences prefs=new Preferences();
    ConsoleWindow panel;
    readonly Voice voice=new Voice(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Preferences.FileName),"volume.csv"));
    Output audio;
    int clicked; bool menuActive;
    bool PanelInput { get { return panel!=null && !panel.IsDisposed && panel.Visible && panel.WindowState!=FormWindowState.Minimized && (panel.Bounds.Contains(Cursor.Position) || panel.Capture); } }

    int lastSize;
    void OpenPanel(){
        if(panel==null || panel.IsDisposed) panel=new ConsoleWindow(prefs,voice,audio);
        panel.Show(); panel.WindowState=FormWindowState.Normal; panel.Activate();
    }
    Motion motion;
    Point lastPosition, lastSource;

    [StructLayout(LayoutKind.Sequential)]
    struct Device { public ushort page, usage; public uint flags; public IntPtr target; }
    [DllImport("user32.dll", SetLastError=true)]
    static extern bool RegisterRawInputDevices([In] Device[] device, uint count, uint size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        var keyboard = new Device { page=1, usage=6, flags=0x100, target=Handle };
        var mouse = new Device { page=1, usage=2, flags=0x100, target=Handle };
        if (!RegisterRawInputDevices(new Device[]{keyboard,mouse}, 2, (uint)Marshal.SizeOf(typeof(Device))))
            throw new Win32Exception();
    }

    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr input, uint command, IntPtr data, ref uint size, uint header);
    readonly byte[] inputBuffer = new byte[64];
    protected override void WndProc(ref Message msg)
    {
        if (msg.Msg == 0x00FF && Visible && motion != null) {
            uint header = (uint)(8+2*IntPtr.Size), size=header;
            var pin=GCHandle.Alloc(inputBuffer,GCHandleType.Pinned);
            try {
                IntPtr data=pin.AddrOfPinnedObject();
                if (GetRawInputData(msg.LParam,0x10000005,data,ref size,header)==header) {
                    int type=Marshal.ReadInt32(data);
                    if (type==1) motion.KeyboardActivity(); // Only the header for keyboard events.
                    if (type==0) {
                        size=(uint)inputBuffer.Length;
                        uint n=GetRawInputData(msg.LParam,0x10000003,data,ref size,header);
                        if (n<=64 && n>=header+8 && (Marshal.ReadInt16(data,(int)header+4)&0x15)!=0 && !PanelInput && !menuActive) clicked=Marshal.ReadInt16(data,(int)header+4)&0x15;
                        if (n<=64 && n>=header+8 && (Marshal.ReadInt16(data,(int)header+4)&0x400)!=0)
                            motion.Wheel(Marshal.ReadInt16(data,(int)header+6));
                    }
                }
            } finally { pin.Free(); }
        }
        base.WndProc(ref msg);
    }

    public Pet()
    {
        prefs.Read(Preferences.FileName);
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(Motion.Size, Motion.Size);
        // Upload the whole atlas once. UpdateLayeredWindow reads a subrectangle in premultiplied BGRA.
        using (var stream = typeof(Pet).Assembly.GetManifestResourceStream("sprout.png"))
        using (var png = new Bitmap(stream))
        using (var pixels = new Bitmap(png.Width, png.Height, PixelFormat.Format32bppPArgb))
        {
            if (png.Width != Motion.Size * (Motion.Frames+7) || png.Height != Motion.Size * ((int)Pose.Typing * Motion.Directions + 2))
                throw new InvalidOperationException("图集尺寸有误");
            using (Graphics g = Graphics.FromImage(pixels)) g.DrawImageUnscaled(png, 0, 0);
            sheet = pixels.GetHbitmap(Color.FromArgb(0));
        }
        dc = CreateCompatibleDC(IntPtr.Zero);
        previous = SelectObject(dc, sheet);
        ResetPosition();
    }

    void ResetPosition()
    {
        var mouse = Cursor.Position;
        motion = new Motion(mouse, Screen.FromPoint(mouse).Bounds,prefs);
        lastSource = new Point(-1, -1);
        clock.Restart();
        Step();
    }

    IntPtr fallSheet;
    int fallView=-1;
    bool falling;
    internal static IntPtr LoadFall(int view)
    {
        using (var stream=typeof(Pet).Assembly.GetManifestResourceStream("fall"+view+".png"))
        using (var png=new Bitmap(stream))
        using (var pixels=new Bitmap(png.Width,png.Height,PixelFormat.Format32bppPArgb)) {
            if (png.Width!=Motion.Size || png.Height!=116*Motion.Size) throw new InvalidOperationException();
            using (Graphics g=Graphics.FromImage(pixels)) g.DrawImageUnscaled(png,0,0);
            return pixels.GetHbitmap(Color.FromArgb(0));
        }
    }

    void Step()
    {
        double seconds = clock.Elapsed.TotalSeconds;
        clock.Restart();
        int buttons=(GetAsyncKeyState(1)<0?1:0)|(GetAsyncKeyState(2)<0?2:0)|(GetAsyncKeyState(4)<0?4:0);
        motion.Update(Cursor.Position,buttons,seconds);
        if (audio!=null && !voice.Preview) {
            if (menuActive) { if(voice.Current!=0) voice.Reset(); }
            else voice.Update(seconds,motion.Action,clicked!=0,(clicked&16)!=0?4:(clicked&4)!=0?2:1,motion.OutsideFollowDistance,PanelInput);
        }
        clicked=0;
        Point pos = motion.Center, source = motion.Tile.Location;
        bool dizzy=motion.Action==Pose.Dizzy;
        if (dizzy && fallView!=motion.Facing) {
            IntPtr next=LoadFall(motion.Facing);
            SelectObject(dc,next);
            if (fallSheet!=IntPtr.Zero) DeleteObject(fallSheet);
            fallSheet=next; fallView=motion.Facing; lastSource=new Point(-1,-1);
        }
        if (falling!=dizzy) {
            SelectObject(dc,dizzy ? fallSheet : sheet);
            falling=dizzy; lastSource=new Point(-1,-1);
        }
        if (dizzy) source.X=0;
        int side=(Motion.Size*prefs.V[0]+50)/100;
        var screen=Screen.FromPoint(pos).Bounds;
        pos.Offset(-side/2,-side/2);
        if (motion.Lift > 0)
            pos.Y -= motion.Lift*side/Motion.Size;
        pos.X=Math.Max(screen.Left,Math.Min(screen.Right-side,pos.X));
        pos.Y=Math.Max(screen.Top,Math.Min(screen.Bottom-side,pos.Y));
        if (lastPosition == pos && lastSource == source && lastSize==side) return;
        Size size = new Size(side,side);
        uint blend = 0x01FF0000; // AC_SRC_ALPHA, fully opaque global alpha
        Point src=source;
        IntPtr frameDC=dc;
        if(side!=Motion.Size){
            if(side!=lastSize) PrepareScale(side);
            if(!BitBlt(raw,0,0,112,112,dc,source.X,source.Y,0x00CC0020))throw new Win32Exception();
            GdiFlush();
            using(var painter=Graphics.FromImage(output)) {
                painter.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                painter.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                painter.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                painter.DrawImage(input,new Rectangle(0,0,side,side));
            }
            src=Point.Empty;frameDC=scaled;
        }
        if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref pos, ref size, frameDC, ref src, 0, ref blend, 2))
            throw new Win32Exception();
        lastSize=side;
        lastPosition = pos;
        lastSource = source;
    }

    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,int[] info,uint use,out IntPtr data,IntPtr section,uint offset);
    [DllImport("gdi32.dll")] static extern bool GdiFlush();
    [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr dst,int x,int y,int w,int h,IntPtr src,int sx,int sy,uint op);
    IntPtr scaled,scaleBitmap,oldScale,raw,rawBitmap,oldRaw;
    Bitmap input,output;
    static Bitmap Surface(int side,out IntPtr context,out IntPtr handle,out IntPtr prev){
        IntPtr bits;
        context=CreateCompatibleDC(IntPtr.Zero);
        handle=CreateDIBSection(context,new int[]{40,side,-side,0x200001,0,0,0,0,0,0},0,out bits,IntPtr.Zero,0);
        if(handle==IntPtr.Zero)throw new Win32Exception();
        prev=SelectObject(context,handle);
        return new Bitmap(side,side,4*side,PixelFormat.Format32bppPArgb,bits);
    }
    void ReleaseScale(){
        if(scaled==IntPtr.Zero)return;
        input.Dispose();output.Dispose();
        SelectObject(raw,oldRaw);DeleteObject(rawBitmap);DeleteDC(raw);
        SelectObject(scaled,oldScale);DeleteObject(scaleBitmap);DeleteDC(scaled);scaled=IntPtr.Zero;
    }
    void PrepareScale(int side){
        ReleaseScale();input=Surface(112,out raw,out rawBitmap,out oldRaw);
        output=Surface(side,out scaled,out scaleBitmap,out oldScale);
    }
#if VERIFY
    public bool CheckScale(int percent) {
        prefs.V[0]=percent;Step();
        return output.Width==lastSize && output.GetPixel(0,0).A==0 && output.GetPixel(lastSize/2,lastSize/2).A>200;
    }
#endif
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd,out NativeRect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd,ref Point pt);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder name,int count);
    struct NativeRect { public int left,top,right,bottom; }
    static bool Desktop(IntPtr hwnd){
        if(hwnd==IntPtr.Zero||hwnd==GetShellWindow())return true;
        var name=new System.Text.StringBuilder(64);GetClassName(hwnd,name,name.Capacity);
        switch(name.ToString()){case "WorkerW":case "Progman":case "Shell_TrayWnd":case "Shell_SecondaryTrayWnd":return true;}
        return false;
    }
    static bool Excluded(Preferences options,IntPtr hwnd){
        if(options.Excluded.Count==0||Desktop(hwnd))return false;
        int pid;GetWindowThreadProcessId(hwnd,out pid);
        try{using(var process=Process.GetProcessById(pid))return options.Contains(process.ProcessName+".exe");}
        catch(ArgumentException){}catch(InvalidOperationException){}catch(Win32Exception){}
        return false;
    }
    internal static bool ShouldHide(Preferences options,IntPtr active,IntPtr under){
        if(!options.Enabled||Excluded(options,active)||options.Pointer&&Excluded(options,under))return true;
        if(Desktop(active))return false;
        if(options.Maximized&&IsZoomed(active))return true;
        NativeRect r;Point origin=Point.Empty;
        if(!options.Fullscreen||!GetClientRect(active,out r)||!ClientToScreen(active,ref origin))return false;
        var bounds=Screen.FromHandle(active).Bounds;
        return new Rectangle(origin,new Size(r.right,r.bottom)).Contains(bounds);
    }
    void RefreshVisibility(){
        bool hide=ShouldHide(prefs,GetForegroundWindow(),prefs.Pointer?WindowFromPoint(Cursor.Position):IntPtr.Zero);
        if(hide){if(Visible){Hide();clicked=0;if(!voice.Preview){voice.Reset();audio.Flush();}}}
        else if(!Visible){ResetPosition();Show();}
    }
    void Run()
    {
        using (audio=new Output(voice))
        using (var timer = new Timer { Interval = 15 })
        using (var menu = new ContextMenuStrip())
        using (var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
        using (var tray = new NotifyIcon { Icon = icon, Text = NameTag + " · 右键暂停或退出", ContextMenuStrip = menu })
        {
            tray.MouseClick+=delegate(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Left)OpenPanel();};
            menu.Items.Add("控制面板",null,delegate{OpenPanel();});
              var pause = menu.Items.Add("关闭桌宠");
              menu.Closed+=delegate{menuActive=false;};
              menu.Opening+=delegate{menuActive=true;pause.Text=prefs.Enabled?"关闭桌宠":"开启桌宠";};
            pause.Click += delegate {
                  prefs.Enabled=!prefs.Enabled;prefs.Save(Preferences.FileName);RefreshVisibility();
                  if(panel!=null&&!panel.IsDisposed)panel.Invalidate();
            };
            menu.Items.Add("退出", null, delegate { Close(); });
            tray.Visible = true;
            ConsoleWindow.CheckAtStartup();
              var check=Stopwatch.StartNew();
              timer.Tick += delegate {
                  if(check.ElapsedMilliseconds>=120){RefreshVisibility();check.Restart();timer.Interval=Visible?15:125;}
                  if(Visible)Step();
              };
              FormClosed+=delegate{Application.ExitThread();};
              if(Array.IndexOf(Environment.GetCommandLineArgs(),"--panel")>=0)OpenPanel();
              RefreshVisibility();
              if(Visible) voice.Play(13);
            timer.Start();
              Application.Run();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            if(panel!=null && !panel.IsDisposed)panel.Dispose();
            ReleaseScale();
            SelectObject(dc, previous);
            DeleteDC(dc);
            if (fallSheet!=IntPtr.Zero) DeleteObject(fallSheet);
            DeleteObject(sheet);
        }
        base.Dispose(disposing);
    }
}
