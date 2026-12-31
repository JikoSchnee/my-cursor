using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;

sealed class Preferences {
    public bool Enabled=true,Fullscreen=true,Maximized,Pointer;
    public readonly List<string> Excluded=new List<string>();
    public bool Contains(string file){return Excluded.Exists(x=>string.Equals(file,x,StringComparison.OrdinalIgnoreCase));}
    public void Add(string file){if(file.Length>4 && file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&!Contains(file))Excluded.Add(file);}
    public static readonly int[] Min={50,1,30,0}, Max={200,60,180,2};
    public readonly int[] V={100,3,60,1};
    public double Turns {get{return new double[]{3,2,1.5}[V[3]];}}
    public static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Suluo","settings.txt");
    public void Read(string path) {
        try {var lines=File.ReadAllLines(path);for(int i=0;i<Math.Min(4,lines.Length);i++){
            int x;if(int.TryParse(lines[i],out x)&&x>=Min[i]&&x<=Max[i])V[i]=x;
        }
        if(lines.Length>=8){
            Enabled=lines[4]!="0";Fullscreen=lines[5]!="0";Maximized=lines[6]=="1";Pointer=lines[7]=="1";
            Excluded.Clear();for(int i=8;i<lines.Length;i++)Add(lines[i]);
        }}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public bool Save(string path){try{
        var lines=new List<string>(Array.ConvertAll(V,x=>x.ToString()));
        foreach(bool flag in new[]{Enabled,Fullscreen,Maximized,Pointer})lines.Add(flag?"1":"0");
        lines.AddRange(Excluded);
        Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllLines(path,lines);return true;
    }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}}
}

sealed partial class ConsoleWindow : Form {
    readonly Preferences prefs;
    readonly Timer timer=new Timer{Interval=16};
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly Bitmap atlas=ReadImage("gallery.png"), icons=ReadImage("icons.png");
    readonly ToolTip tip=new ToolTip();
    static Bitmap ReadImage(string name){using(var stream=typeof(ConsoleWindow).Assembly.GetManifestResourceStream(name))using(var im=new Bitmap(stream))return new Bitmap(im);}
    static readonly string[] names={"吃薯片","走路","转身","哭着跑","猛跳","抬左脚","抬右脚","原地跳","注视","顺时针","逆时针","晕倒","敲键盘"};
    static readonly string[] hints={"","移动鼠标","改变方向","快速移动","甩远鼠标","按住左键","按住右键","按下中键","按住左键或右键拖动","滚轮向上","滚轮向下","","键盘输入"};
    static readonly string[] labels={"大小","待机时间","跟随距离","晕倒灵敏度"}, units={"%"," 秒"," px",""}, levels={"低","标准","高"};
    static readonly int[] symbols={8,5,6,7};
    readonly Color ink=Color.FromArgb(47,45,41),muted=Color.FromArgb(105,102,94),gold=Color.FromArgb(236,163,39),tint=Color.FromArgb(255,237,195),soft=Color.FromArgb(243,241,235);
    int selected,hover=-1,setting,drag=-1;bool settings,paused,failed;double t,prev,blend;
    float scale,ox,oy;
    public ConsoleWindow(Preferences prefs,Voice voice,Output audio){
        Shown+=delegate{CheckRelease();};this.voice=voice;this.audio=audio;FormClosed+=delegate{StopPreview();};
        this.prefs=prefs;Text="天素罗";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);SetStyle(ControlStyles.Opaque,true);ResizeRedraw=true;BackColor=Color.FromArgb(253,252,249);StartPosition=FormStartPosition.CenterScreen;
        FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;MinimumSize=new Size(680,470);
        using(var gr=CreateGraphics()){var work=Screen.FromPoint(Cursor.Position).WorkingArea;float s=Math.Min(gr.DpiX/96,Math.Min((work.Width-30)/860f,(work.Height-60)/560f));ClientSize=new Size((int)(860*s),(int)(560*s));}
        timer.Tick+=delegate{double now=clock.Elapsed.TotalSeconds,dt=now-prev;prev=now;if(!paused)t+=dt;blend=Math.Max(0,Math.Min(1,blend+(paused?1:-1)*dt*6));double target=WindowState==FormWindowState.Maximized?1:0;bool moving=maxBlend!=target;maxBlend+=Math.Sign(target-maxBlend)*Math.Min(Math.Abs(target-maxBlend),dt*7);if(WindowState!=FormWindowState.Minimized && (moving||!paused||blend<1||hover>=0||settings||voice.Preview))Invalidate();};timer.Start();
    }
    protected override void Dispose(bool disposing){if(disposing){ReleaseFrame();timer.Dispose();if(detail!=null)detail.Dispose();pack.Dispose();atlas.Dispose();icons.Dispose();tip.Dispose();}base.Dispose(disposing);}
    protected override CreateParams CreateParams {
        get { var cp=base.CreateParams;cp.ExStyle|=0x80000;return cp; } // WS_EX_LAYERED
    }
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc,int[] header,uint usage,out IntPtr bits,IntPtr section,uint offset);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr window,IntPtr target,IntPtr position,ref Size size,IntPtr dc,ref Point origin,int key,ref int blend,int flags);
    Bitmap surface;
    IntPtr frameDC,dib,original;
    void ReleaseFrame(){
        if(surface!=null){surface.Dispose();surface=null;}
        if(original!=IntPtr.Zero)SelectObject(frameDC,original);
        if(dib!=IntPtr.Zero)DeleteObject(dib);
        if(frameDC!=IntPtr.Zero)DeleteDC(frameDC);
        frameDC=dib=original=IntPtr.Zero;
    }
    void RenderFrame(){
        int w=ClientSize.Width,h=ClientSize.Height;
        if(surface==null||surface.Size!=ClientSize){
            ReleaseFrame();
            // A top-down 32-bit DIB shares premultiplied pixels with GDI+.
            frameDC=CreateCompatibleDC(IntPtr.Zero);
            IntPtr bits;
            dib=CreateDIBSection(frameDC,new[]{40,w,-h,1|(32<<16),0,0,0,0,0,0},0,out bits,IntPtr.Zero,0);
            if(frameDC==IntPtr.Zero||dib==IntPtr.Zero){ReleaseFrame();throw new OutOfMemoryException();}
            original=SelectObject(frameDC,dib);
            surface=new Bitmap(w,h,w*4,System.Drawing.Imaging.PixelFormat.Format32bppPArgb,bits);
        }
        using(var canvas=Graphics.FromImage(surface)){
            if(WindowState==FormWindowState.Maximized)canvas.Clear(BackColor);
            else {
                canvas.Clear(Color.Transparent);
                canvas.SmoothingMode=SmoothingMode.AntiAlias;
                canvas.PixelOffsetMode=PixelOffsetMode.Half;
                using(var path=Shape(0,0,w,h,28*Math.Min(w/860f,h/560f)))
                using(var brush=new SolidBrush(BackColor))canvas.FillPath(brush,path);
                canvas.PixelOffsetMode=PixelOffsetMode.Default;
            }
            DrawPanel(canvas);
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        if(WindowState==FormWindowState.Minimized||ClientSize.Width<=0||ClientSize.Height<=0)return;
        RenderFrame();
        Point origin=Point.Empty;Size size=ClientSize;
        int blend=0x01ff0000; // AC_SRC_ALPHA, full opacity
        if(!UpdateLayeredWindow(Handle,IntPtr.Zero,IntPtr.Zero,ref size,frameDC,ref origin,0,ref blend,2))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
    }
    static GraphicsPath Shape(float x,float y,float w,float h,float r){var p=new GraphicsPath();float a=x+w,b=y+h,k=r*.28f;
        p.AddBezier(x,y+r,x,y+k,x+k,y,x+r,y);p.AddBezier(a-r,y,a-k,y,a,y+k,a,y+r);p.AddBezier(a,b-r,a,b-k,a-k,b,a-r,b);p.AddBezier(x+r,b,x+k,b,x,b-k,x,b-r);p.CloseFigure();return p;}
    Graphics g;
    void Fill(Color c,float x,float y,float w,float h,float r){using(var b=new SolidBrush(c))using(var p=Shape(x,y,w,h,r))g.FillPath(b,p);}
    void TextAt(string s,float x,float y,float size,Color c,bool bold=false,bool center=false){using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))using(var b=new SolidBrush(c))using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,LineAlignment=StringAlignment.Center})g.DrawString(s,f,b,new PointF(x,y),fmt);}
    void Pic(int n,int x,int y,int w=20){g.DrawImage(icons,new Rectangle(x-w/2,y-w/2,w,w),72*n,0,72,72,GraphicsUnit.Pixel);}
    void Line(float x,float y,float a,float b,Color c,float w=1){using(var pen=new Pen(c,w){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(pen,x,y,a,b);}
    public static int Frame(int id,double time,out double lift){
        lift=0;double p=time%2.8;int j=(int)(time*24)%12;
        switch(id){
        case 0:return 116+(int)(p*60)%168;
        case 1:return 384+j;
        case 2:return 288+(int)(24+23.9*Math.Cos(time*2.9));
        case 3:return 400+(int)(time*36)%12;
        case 4:case 7:double q=(time%(id==4?.384:1.25))/.384;if(q>=1)return 288;
            double air=Math.Min(1,Math.Max(0,(q-.125)/.75));lift=4*air*(1-air);return (id==4?416:432)+(int)(q*12+.5)%12;
        case 5:case 6:return (id==5?464:480)+Math.Min(4,(int)(Math.Min(time%1.5,1.5-time%1.5)*20));
        case 8:return 336+(48+(int)(10*Math.Sin(time*3)))%48;
        case 9:case 10:return 288+(48+(id==9?1:-1)*((int)(time*45)%48))%48;
        case 11:return Math.Min(115,(int)(time%2.3*60));
        default:return 448+(int)(time*30)%12;}
    }
    readonly BinaryReader pack=new BinaryReader(typeof(ConsoleWindow).Assembly.GetManifestResourceStream("preview.pack"));
    Bitmap detail;
    int lastFrame=-1;
    Bitmap PreviewFrame(int n){
        if(n==lastFrame)return detail;
        pack.BaseStream.Position=n*4;
        int first=pack.ReadInt32(),length=pack.ReadInt32()-first;
        pack.BaseStream.Position=first;
        using(var bytes=new MemoryStream(pack.ReadBytes(length)))
        using(var frame=new Bitmap(bytes)){
            if(detail!=null)detail.Dispose();
            detail=new Bitmap(frame);lastFrame=n;
        }
        return detail;
    }
    void Sprite(int id,double time,int x,int y,int size){
        double lift;int n=Frame(id,time,out lift);
        var rect=new Rectangle(x-size/2,y-size/2-(int)(lift*size*.35),size,size);
        if(size<=51)g.DrawImage(atlas,rect,n%16*112,n/16*112,112,112,GraphicsUnit.Pixel);
        else {
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(PreviewFrame(n),rect);
            g.PixelOffsetMode=PixelOffsetMode.Default;
        }
    }
    void DrawPanel(Graphics canvas){g=canvas;scale=Math.Min(ClientSize.Width/860f,ClientSize.Height/560f);ox=(ClientSize.Width-860*scale)/2;oy=(ClientSize.Height-560*scale)/2;g.TranslateTransform(ox,0);g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        TextAt("天素罗",28-edge,36,23,ink,true);
        Switch(136,36,prefs.Enabled);TextAt(prefs.Enabled?"已开启":"已关闭",165,36,13,muted);
        for(int i=0;i<3;i++){int x=310+i*98;bool on=i==(display?2:settings?1:0);Pic(i==2?38:i,x,36,19);TextAt(i==0?"动作":i==1?"设置":"显示",x+16,36,15,on?ink:muted,on);if(on)Line(x-6,58,x+49,58,gold,3);}
        for(int i=0;i<3;i++){
            int x=right-110+42*i;
            if(hover==80+i)Fill(i==2?Color.FromArgb(255,221,216):soft,x-18,19,36,34,11);
            Pic(i==0?15:i==1?27+(int)Math.Round(maxBlend*10):14,x,36,i==1?16:19);
        }
        Line(32-edge,72,right-32,72,soft,2);g.TranslateTransform(0,oy/scale);if(display)DrawDisplay();else if(settings)DrawSettings();else DrawActions();
    }
    string Hint(int id){return id==0?"待机 "+prefs.V[1]+" 秒":id==11?"快速画 "+prefs.Turns+" 圈":hints[id];}
    void DrawSettings(){
        int[] v=prefs.V;
        if(setting==2){int x=242-v[2]/2;Sprite(1,t,x,276,112);Line(x,353,x+v[2],353,gold,2);Pic(4,x+v[2],276,28);}
        else Sprite(setting==1?0:setting==3?11:2,setting==0?0:t,249,267,setting==0?112*v[0]/100:232);
        TextAt(labels[setting],249,421,22,ink,true,true);
        TextAt(setting==3?"快速画 "+prefs.Turns+" 圈":v[setting]+units[setting],249,461,16,muted,false,true);
        for(int i=0;i<4;i++){
            int y=127+i*96;Pic(symbols[i],489,y,20);TextAt(labels[i],509,y,16,ink,i==setting);
            if(i==3)break;
            TextAt(v[i]+units[i],785,y,15,muted,false,true);
            float x=487+315f*(v[i]-Preferences.Min[i])/(Preferences.Max[i]-Preferences.Min[i]);
            Line(487,y+36,802,y+36,Color.FromArgb(225,222,215),5);Line(487,y+36,x,y+36,gold,5);Fill(gold,x-9,y+27,18,18,9);Fill(Color.White,x-4,y+32,8,8,4);
        }
        for(int j=0;j<3;j++){
            int x=477+114*j;if(v[3]==j)Fill(tint,x,438,104,44,15);
            for(int n=0;n<3-j;n++)using(var pen=new Pen(ink,1.5f))g.DrawEllipse(pen,x+17+n*4,453,14,14);
            TextAt(levels[j],x+50,460,14,ink);
        }
        Pic(2,715,520,17);TextAt("恢复默认",730,520,14,muted);if(failed)TextAt("保存失败",481,520,13,Color.Firebrick);
    }
    bool display,picking;
    int page;
    readonly List<string> running=new List<string>();
    List<string> Apps {get{return picking?running:prefs.Excluded;}}
    void Switch(int x,int y,bool on){
        Fill(on?gold:Color.FromArgb(204,201,193),x-20,y-11,40,22,11);
        Fill(Color.White,x+(on?1:-17),y-8,16,16,8);
    }
    void DrawDisplay(){
        TextAt("自动隐藏",50,126,21,ink,true);
        string[] titles={"全屏时隐藏","窗口最大化时隐藏","鼠标移入排除软件时也隐藏"};
        for(int i=0;i<3;i++){
            int y=198+68*i;
            Pic(i==0?39:i==1?40:44,64,y,20);TextAt(titles[i],88,y,15,ink);
            Switch(348,y,i==0?prefs.Fullscreen:i==1?prefs.Maximized:prefs.Pointer);
        }
        if(failed)TextAt("保存失败",50,490,14,Color.Firebrick);
        TextAt(picking?"运行中的软件":"软件排除",446,126,21,ink,true);
        if(picking){Pic(42,695,126);TextAt("浏览",710,126,15,ink);TextAt("完成",778,126,15,ink,true);}
        else {Fill(hover==33?gold:tint,726,108,88,36,15);Pic(41,748,126,18);TextAt("添加",762,126,15,ink,true);}
        if(Apps.Count==0){Pic(picking?42:46,630,281,34);TextAt(picking?"可浏览选择 .exe 文件":"暂无排除软件",630,329,15,muted,false,true);}
        for(int i=0;i<6 && page*6+i<Apps.Count;i++){
            int y=196+50*i;string name=Apps[page*6+i];
            if(hover==54+i)Fill(soft,440,y-22,376,44,13);
            Pic(40,462,y,19);
            using(var font=new Font("Microsoft YaHei UI",15,GraphicsUnit.Pixel))
            using(var color=new SolidBrush(ink))
            using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisPath,FormatFlags=StringFormatFlags.NoWrap})
                g.DrawString(name,font,color,new RectangleF(484,y-18,280,36),fmt);
            Pic(picking?(prefs.Contains(name)?43:41):14,796,y,18);
        }
        if(Apps.Count>6){if(page>0)Pic(45,558,504);TextAt((page+1)+" / "+((Apps.Count+5)/6),630,504,14,muted,false,true);if((page+1)*6<Apps.Count)Pic(10,702,504);}
    }
    int DisplayHit(int x,int y){
        if(x>=48&&x<=371&&y>=164&&y<368)return 24+(y-164)/68;
        if(y>=103&&y<149){if(picking&&x>=678&&x<755)return 34;if(x>=(picking?755:722)&&x<820)return 33;}
        if(y>=171&&y<471&&x>=(picking?440:774)&&x<818){int row=(y-171)/50;if(page*6+row<Apps.Count)return 54+row;}
        if(y>=483&&y<526){if(page>0&&Math.Abs(x-558)<22)return 35;if((page+1)*6<Apps.Count&&Math.Abs(x-702)<22)return 36;}
        return -1;
    }
    void DisplayClick(int h){
        if(h==24)prefs.Fullscreen=!prefs.Fullscreen;
        else if(h==25)prefs.Maximized=!prefs.Maximized;
        else if(h==26)prefs.Pointer=!prefs.Pointer;
        else if(h==33){
            page=0;picking=!picking;if(!picking)return;
            running.Clear();
            foreach(var process in Process.GetProcesses())using(process){
                try{if(process.MainWindowHandle==IntPtr.Zero)continue;
                    string file=process.ProcessName+".exe";
                    if(!running.Contains(file)&&!file.Equals(Path.GetFileName(Application.ExecutablePath),StringComparison.OrdinalIgnoreCase))running.Add(file);
                }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
            running.Sort(StringComparer.OrdinalIgnoreCase);return;
        }else if(h==34){
            using(var dialog=new OpenFileDialog{Filter="应用程序 (*.exe)|*.exe",Multiselect=true,RestoreDirectory=true}){
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                foreach(string file in dialog.SafeFileNames)prefs.Add(file);
                picking=false;page=Math.Max(0,(Apps.Count-1)/6);
            }
        }else if(h==35||h==36){page+=h==35?-1:1;return;}
        else if(h>=54&&h<=59){string file=Apps[page*6+h-54];
            if(prefs.Contains(file))prefs.Excluded.RemoveAll(n=>n.Equals(file,StringComparison.OrdinalIgnoreCase));else prefs.Add(file);
            if(page>0&&page*6>=Apps.Count)page--;
        }else return;
        Save();
    }
    protected override void OnMouseWheel(MouseEventArgs e){if(display){page=Math.Max(0,Math.Min((Apps.Count-1)/6,page-Math.Sign(e.Delta)));Invalidate();}else base.OnMouseWheel(e);}
    double maxBlend;
    int pressed=-1;
    int edge {get{return (int)Math.Round(ox/scale);}}
    int right {get{return 860+edge;}}
    Point Logical(Point pt){return new Point((int)((pt.X-ox)/scale),pt.Y<72*scale?(int)(pt.Y/scale):Math.Max(72,(int)((pt.Y-oy)/scale)));}
    Point Map(MouseEventArgs e){return Logical(e.Location);}
    void ToggleSize(){
        var screen=Screen.FromControl(this);
        MaximizedBounds=new Rectangle(screen.WorkingArea.X-screen.Bounds.X,screen.WorkingArea.Y-screen.Bounds.Y,screen.WorkingArea.Width,screen.WorkingArea.Height);
        WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0xA3 && m.WParam.ToInt32()==2){ToggleSize();return;}
        if(m.Msg==0x84 && scale>0){
            Point pt=PointToClient(new Point(m.LParam.ToInt32()));
            int b=Math.Max(5,(int)(scale*5));
            int x=pt.X<b?-1:pt.X>=ClientSize.Width-b?1:0,y=pt.Y<b?-1:pt.Y>=ClientSize.Height-b?1:0;
            if(WindowState==FormWindowState.Normal && (x!=0||y!=0)){
                m.Result=(IntPtr)(y==0?(x<0?10:11):(y<0?12:15)+(x<0?1:x>0?2:0));return;
            }
            if(pt.Y<72*scale && Hit(Logical(pt))<0){m.Result=(IntPtr)2;return;}
        }
        base.WndProc(ref m);
    }
    int Hit(Point p){int x=p.X,y=p.Y;
        
        if(y>10&&y<66&&x>=283&&x<577)return 20+(x-283)/98;
        if(y>=15&&y<57&&x>=108&&x<218)return 23;
        if(y>=15&&y<57&&x>=right-131&&x<right-5)return 80+(x-right+131)/42;
        
        if(display)return DisplayHit(x,y);
        if(settings){if(x>690&&x<825&&y>497&&y<545)return 40;
            if(x>=475&&x<817&&y>=436&&y<486)return 50+(x-475)/114;
            if(x>=465&&x<=824&&y>=104&&y<435)return 60+(y-104)/96;
            if(setting==2&&x>=120&&x<=415&&y>=209&&y<=369)return 70;
        } else {
            return ActionHit(x,y);
        }return -1;
    }
    void Slide(int x){if(drag>=100){SoundSlide(x);return;}int i=setting;int value=drag==70?2*(x-242):Preferences.Min[i]+(int)Math.Round((x-487)/315.0*(Preferences.Max[i]-Preferences.Min[i]));prefs.V[i]=Math.Max(Preferences.Min[i],Math.Min(Preferences.Max[i],value));Invalidate();}
    void Save(){failed=!prefs.Save(Preferences.FileName);Invalidate();}
    protected override void OnMouseMove(MouseEventArgs e){Point p=Map(e);if(drag>=0){Slide(p.X);return;}int h=Hit(p);if(h==hover)return;hover=h;Cursor=h>=0?Cursors.Hand:Cursors.Default;tip.SetToolTip(this,h>=100?AudioTip(h):h==30?(paused?"播放":"暂停"):h==31?"重播":h>=0&&h<13?Hint(h):null);Invalidate();}
    protected override void OnMouseLeave(EventArgs e){hover=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button!=MouseButtons.Left)return;Point p=Map(e);int h=Hit(p);
        if(h>=100){SoundClick(h,p.X);return;}
        if(h>=80){pressed=h;Capture=true;return;}
        if(h>=20&&h<=22){StopPreview();display=h==22;settings=h==21;picking=false;page=0;t=0;paused=false;}
        else if(h==23){prefs.Enabled=!prefs.Enabled;Save();}
        else if(display){DisplayClick(h);}
        else if(h==30){paused=!paused;if(paused)StopPreview();}
        else if(h==31||h>=0&&h<13)SelectAction(h==31?selected:h);
        else if(h==40){new Preferences().V.CopyTo(prefs.V,0);Save();}
        else if(h>=50&&h<=52){setting=3;prefs.V[3]=h-50;Save();}
        else if(h>=60){setting=h==70?2:h-60;if(h==70||setting<3&&p.Y>=144+96*setting){drag=h;Capture=true;Slide(p.X);}}
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(pressed>=80 && e.Button==MouseButtons.Left){
            int h=pressed;pressed=-1;Capture=false;
            if(Hit(Map(e))==h){if(h==80)WindowState=FormWindowState.Minimized;else if(h==81)ToggleSize();else Close();}
            return;
        }
        if(drag>=0){drag=-1;Capture=false;SaveSlider();}}
    protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)pressed=-1;if(!Capture&&drag>=0){drag=-1;SaveSlider();}}
    internal void Snapshot(bool options,int width,string file){settings=options;ClientSize=new Size(width,width*560/860);t=.63;RenderFrame();surface.Save(file,System.Drawing.Imaging.ImageFormat.Png);}

}
