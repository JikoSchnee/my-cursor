using System;
using System.Drawing;
using System.Windows.Forms;


sealed partial class ConsoleWindow
{
    readonly Voice voice;
    readonly Output audio;
    const int Github=351;
    void Speaker(int x,int y,bool off) {
        Line(x-8,y-3,x-8,y+3,ink,1.6f);
        foreach(int sign in new[]{-1,1}) {
            Line(x-8,y+sign*3,x-5,y+sign*3,ink,1.5f);
            Line(x-5,y+sign*3,x,y+sign*7,ink,1.5f);
        }
        Line(x,y-7,x,y+7,ink,1.5f);
        if(off) {Line(x+4,y-3,x+10,y+3,ink,1.6f);Line(x+10,y-3,x+4,y+3,ink,1.6f);}
        else using(var pen=new Pen(ink,1.6f)) {g.DrawArc(pen,x-3,y-5,8,10,-55,110);g.DrawArc(pen,x-6,y-9,15,18,-52,104);}
    }
    const int Master=113, FileSlider=120, Mute=200;
    int Channel(int h) {
        if(h==Master)return 0;

        return h>=FileSlider?Voice.Ids[h-FileSlider]:35+h-100;
    }
    int StartX(int h) {
        if(h==Master)return 296;

        return h>=FileSlider?271:572+(h-100)%2*161;
    }
    int WidthOf(int h) {return h==Master?450:h>=FileSlider?95:78;}
    void Bar(int h,int y) {
        int id=Channel(h),x=StartX(h),w=WidthOf(h),end=x+(int)Math.Round(w*voice.Level[id]/100.0);
        bool small=h<Master;
        Color c=voice.Muted[id]||voice.Muted[0]?muted:gold;
        Line(x,y,x+w,y,Color.FromArgb(221,217,208),small?3:5);
        if(end>x)Line(x,y,end,y,c,small?3:5);
        int r=(small?4:6)+(hover==h||drag==h?1:0);
        Fill(c,end-r,y-r,2*r,2*r,r);
        if(!small)Fill(Color.White,end-2,y-2,4,4,2);
    }
    void DrawActions() {
        DrawPreview();
        for(int i=0;i<names.Length;i++) {
            int x=512+i%2*161,y=83+i/2*58;
            bool on=i==selected, has=Voice.Actions[i]!=null;
            if(on||hover==i||hover==100+i||hover==Mute+i)Fill(on?tint:soft,x,y,155,54,14);
            double still=i==11?.99:i==4||i==7?.17:i==9?.22:i==10?.19:.48;
            Sprite(i,hover==i?clock.Elapsed.TotalSeconds:still,x+27,y+28,48);
            TextAt(names[i],x+55,y+(has?16:27),14,ink,on);
            if(i==9||i==10)Pic(i==9?11:12,x+118,y+27,14);
            if(has){
                Bar(100+i,y+38);
                TextAt(voice.Muted[35+i]?"静音":voice.Level[35+i]+"%",x+131,y+16,11,muted,false,true);
            }
        }
        Fill(hover==Github||available!=null?tint:soft,32,504,132,38,15);
        using(var pen=new Pen(ink,1.55f)) {
            pen.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
            pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
            g.DrawBeziers(pen,new Point[]{new Point(48,531),new Point(48,528),new Point(48,527),new Point(49,526),
                new Point(44,526),new Point(41,521),new Point(45,518),new Point(44,516),new Point(45,514),new Point(45,514),
                new Point(46,514),new Point(48,515),new Point(49,516),new Point(50,515),new Point(52,515),new Point(53,516),
                new Point(54,515),new Point(56,514),new Point(57,514),new Point(57,514),new Point(58,516),new Point(57,518),
                new Point(61,521),new Point(58,526),new Point(53,526),new Point(54,527),new Point(54,528),new Point(54,531)});
            g.DrawBezier(pen,48,529,43,530,45,527,42,526);
        }

        TextAt(installing?"...":available==null?"v"+Installed.ToString(3):"↑ v"+available.ToString(3),111,523,13,available==null?muted:ink,true,true);
        Fill(soft,176,504,652,38,15);
        Speaker(201,523,voice.Muted[0]);TextAt("总音量",222,523,15,ink,true);
        Bar(Master,523);TextAt(voice.Level[0]+"%",786,523,14,ink,true,true);
        if(!audio.Available||voice.SaveFailed)TextAt(voice.SaveFailed?"保存失败":"无音频设备",758,475,13,Color.Firebrick,false,true);
    }
    void DrawPreview() {
        Sprite(selected,t,272,248,selected==4||selected==7?212:290);
        TextAt(names[selected],272,412,22,ink,true,true);
        TextAt(Hint(selected),272,445,14,muted,false,true);
        Fill(hover==30?tint:soft,32,204,38,38,15);Pic(16+(int)Math.Round(10*blend),51,223,18);
        Fill(hover==31?tint:soft,32,254,38,38,15);Pic(2,51,273,18);
    }
    void SelectAction(int index) {
        StopPreview();selected=index;t=0;paused=false;
        if(Voice.Actions[index]!=null){audio.Flush();voice.PreviewAction(index);}
    }
    int ActionHit(int x,int y) {
        if(y>=504&&y<542) {
            
            if(x>=32&&x<164)return Github;

            if(x>=282&&x<=760)return Master;
            if(x>=184&&x<=273)return Mute+13;
        }
        if(x>=512&&x<828&&y>=83&&y<489) {
            int i=(y-83)/58*2+(x-512)/161;
            if(i>=names.Length || (x-512)%161>=155 || (y-83)%58>=54)return -1;
            int dx=(x-512)%161,dy=(y-83)%58;
            if(Voice.Actions[i]!=null && dx>=49 && dx<=150) {
                if(dy>=26&&dy<=51)return 100+i;
                if(dx>=108&&dy<26)return Mute+i;
            }
            return i;
        }
        if(x>=32&&x<70) {
            if(y>=204&&y<242)return 30;
            if(y>=254&&y<292)return 31;
        }
        return -1;
    }
    string AudioTip(int h) {
        if(h==Github)return status;
        if(h>=Mute)return "静音 / 恢复";
        return h==Master?"总音量":h>=FileSlider?"语音音量":"动作音量";
    }
    void SoundSlide(int x) {
        int level=(int)Math.Round(100.0*(x-StartX(drag))/WidthOf(drag));
        voice.Level[Channel(drag)]=Math.Max(0,Math.Min(100,level));
        Invalidate();
    }
    void SaveSlider() { if(settings)Save();else voice.Save(); }
    void StopPreview() { if(voice.Preview){voice.Reset();audio.Flush();} }
    void SoundClick(int h,int x) {
        if(h==Github){OpenGitHub();return;}
        if(h<Mute){drag=h;Capture=true;SoundSlide(x);}
        else{int id=Channel(h-100);voice.Muted[id]=!voice.Muted[id];voice.Save();}
        Invalidate();
    }
#if VERIFY
    internal void VerifySounds() {
        Snapshot(false,1075,"build/action-sound.png");
        int partialPixels=0;
        for(int x=0;x<40;x++)for(int y=0;y<40;y++){
            int a=surface.GetPixel(x,y).A;if(a>0&&a<255)partialPixels++;
        }
        Console.WriteLine("Corner pixels with partial alpha: "+partialPixels);
        if(partialPixels<10||surface.GetPixel(0,0).A!=0||surface.GetPixel(100,100).A!=255)throw new InvalidOperationException("panel alpha");
        if(Hit(new Point(51,523))!=Github||Hit(new Point(116,523))!=Github||Hit(new Point(168,523))!=-1||Hit(new Point(740,523))!=Master||Hit(new Point(786,523))!=-1||Newer("v0.0.0")!=null||Newer("v65534.0.0")==null||Newer("v1.0.0-beta")!=null)throw new InvalidOperationException("footer");
        for(int i=0;i<names.Length;i++) {
            SelectAction(Hit(new Point(540+i%2*161,104+i/2*58)));
            if(selected!=i || voice.Preview!=(Voice.Actions[i]!=null))throw new InvalidOperationException("auto preview");
            if(Voice.Actions[i]==null)continue;
            int hit=Hit(new Point(572+i%2*161,121+i/2*58));
            if(hit!=100+i || Channel(hit)!=35+i)throw new InvalidOperationException("action volume");
            drag=hit;SoundSlide(StartX(hit)+39);drag=-1;
            if(voice.ActionGain(i)!=.5)throw new InvalidOperationException("slider");
            voice.Level[35+i]=100;
            if(Array.IndexOf(Voice.Actions[i],voice.Current)<0)throw new InvalidOperationException("wrong preview");
            StopPreview();
        }
        if(Hit(new Point(51,223))!=30 || Hit(new Point(51,273))!=31 || Hit(new Point(180,442))!=-1)throw new InvalidOperationException("preview controls");
    }
#endif
}
