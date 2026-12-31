using System;
using System.Drawing;
using System.Runtime.InteropServices;

static class Tests
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);

    static void Check(bool success, string scenario)
    {
        if (!success) throw new Exception(scenario);
    }

    [STAThread]
    static void Main()
    {
        try { Run(); }
        catch (Exception error)
        {
            for (; error != null; error = error.InnerException)
                Console.Error.WriteLine(error.GetType().Name + " " + error.Message);
            Environment.ExitCode = 1;
        }
    }

    static void CheckVoices()
    {
        var path=System.IO.Path.GetTempFileName();
        try {
            var v=new Voice(path);
            var buf=new short[180000];
            using(var audio=new Output(v))
            using(var panel=new ConsoleWindow(new Preferences(),v,audio)) {
                panel.VerifySounds();
                var reference=new Voice(path);
                reference.Update(.016,Pose.Run,false);
                var expected=new short[768]; var actual=new short[768];
                for(int step=0;step<120;step++) {
                    Pose pose=new[]{Pose.Run,Pose.Jump,Pose.Walk,Pose.Idle,Pose.Walk,Pose.Jump}[step%6];
                    v.Update(.032,pose,false,0,true);
                    reference.Render(expected); v.Render(actual);
                    for(int k=0;k<actual.Length;k++) Check(expected[k]==actual[k],"cry playback position");
                }
                v.Update(.016,Pose.Idle,false);Check(v.Current==0,"caught pointer");
                var target=new Point(800,400);
                var chase=new Motion(new Point(100,400),new Rectangle(0,0,1920,1080));
                bool walking=false;
                for(int i=0;i<240;i++) {
                    chase.Update(target,false,.016);
                    v.Update(.016,chase.Action,false,0,chase.OutsideFollowDistance);
                    if(chase.Action==Pose.Walk && chase.OutsideFollowDistance) {
                        walking=true;Check(v.Current==9,"cry until follow distance");
                    }
                }
                Check(walking && !chase.OutsideFollowDistance && v.Current==0,"chase complete");
                foreach(int id in Voice.Ids) if(id>0) {
                    v.Play(id,true); v.Render(buf);
                    Check(!v.Preview && v.Current==0 && Array.Exists(buf,s=>s!=0),"sample "+id);
                }
                v.Level[0]=50;v.Level[9]=40;v.Muted[2]=true;v.Save();
                var loaded=new Voice(path);Check(loaded.Gain(9)==.2 && loaded.Gain(2)==0,"volume");
                foreach(Pose p in new[]{Pose.Run,Pose.Typing,Pose.Jump}) {
                    v.Update(.02,p,false);v.Render(buf);Check(v.Current==9,"loop");
                    v.Update(.02,Pose.Idle,false);Check(v.Current==0,"loop end");
                }
                v.Update(.02,Pose.Left,true);Check(v.Current==1||v.Current==2,"click");
                v.Update(.02,Pose.Dizzy,false);Check(v.Current==16,"fall");
                v.Render(buf);v.Update(.02,Pose.Dizzy,false);Check(v.Current==0,"fall once");
                v.Update(.02,Pose.Snack,false);Check(v.Current==12||v.Current==23,"idle");
                v.Update(.02,Pose.Idle,false,0,false,true);
                v.Update(.02,Pose.Dizzy,false,0,false,true);Check(v.Current==16,"panel fall");
                v.Render(buf);v.Update(.02,Pose.Snack,false,0,true,true);Check(v.Current==12||v.Current==23,"panel idle");
                v.Muted[0]=true;audio.Pump();audio.Flush();
                Console.WriteLine("Sound checks OK, device: "+audio.Available);
            }
        } finally { System.IO.File.Delete(path); }
    }
    static void Run()
    {
        CheckVoices();
        string target=System.IO.Path.GetTempFileName(),stage=target+".new";
        try {
            System.IO.File.WriteAllText(target,"old");System.IO.File.WriteAllText(stage,"new");
            try { Replace.Install(target,stage,"invalid",delegate{});throw new Exception("checksum bypass"); }
            catch(System.IO.InvalidDataException){}
            Check(System.IO.File.ReadAllText(target)=="old","bad download preserved app");
            try { Replace.Install(target,stage,Replace.Hash(stage),delegate{throw new InvalidOperationException();}); }
            catch(InvalidOperationException){}
            Check(System.IO.File.ReadAllText(target)=="old","rollback");
            System.IO.File.WriteAllText(stage,"new");
            Replace.Install(target,stage,Replace.Hash(stage),delegate{});
            Check(System.IO.File.ReadAllText(target)=="new"&&System.IO.File.ReadAllText(target+".bak")=="old","update and backup");
        }finally{foreach(string f in new[]{target,stage,target+".bak"})System.IO.File.Delete(f);}
        var bounds = new Rectangle(0, 0, 1920, 1080);
        var mouse = new Point(700, 400);
        foreach(int sign in new int[]{1,-1}) {
            var spin = new Motion(mouse,bounds);
            int initial = spin.Facing;
            spin.Wheel(sign*120);
            spin.Update(mouse,false,.05);
            Check(Math.Sign(Math.IEEERemainder(spin.Facing-initial,48))==sign,"wheel turn");
            for(int j=0;j<8;j++) spin.Update(mouse,false,.05);
            Check(spin.Facing==initial,"full rotation");
            for(int j=0;j<60;j++) {
                spin.Update(new Point(700+(j%2)*150,400),false,.016);
                Check(spin.Action!=Pose.Dizzy,"linear movement");
            }
            for(int j=0;j<69;j++) {
                double t=sign*j*Math.PI/16;
                spin.Update(new Point(700+(int)(110*Math.Cos(t)),400+(int)(110*Math.Sin(t))),false,.016);
                if (j<62) Check(spin.Action!=Pose.Dizzy,"partial circles");
            }
            Check(spin.Action==Pose.Dizzy,"two quick circles");
            int bearing=spin.Facing, early=0, late=0;
            Point stop=spin.Center; var seen=new System.Collections.Generic.HashSet<int>();
            for(int j=0;j<90;j++) {
                spin.Update(new Point(1650,400),false,.016);
                int delta=sign*(int)Math.IEEERemainder(spin.Facing-bearing,48);
                Check(delta>=0 && delta<=2,"coast with gesture");
                if(j<20) early+=delta;
                if(j>=20 && j<40) late+=delta;
                if(j>=54) Check(delta==0,"settled");
                bearing=spin.Facing; seen.Add(spin.Tile.Y); Check(spin.Center==stop && spin.Tile.X==1344 && spin.Tile.Y/112<116,"fall in place");
            }
            Check(early>late && late>0,"gradual braking"); Check(seen.Count>=85,"smooth fall"); for(int j=0;j<45;j++) {
                int prev=spin.Facing;
                spin.Update(new Point(1650,400),false,.016);
                Check(Math.Abs(Math.IEEERemainder(prev-spin.Facing,48))<=2,"continuous recovery");
            }
            Check(spin.Center!=stop && spin.Action!=Pose.Dizzy,"recover and chase");
        }
        var keys = new Motion(mouse,bounds);
        for(int j=0;j<120;j++) {
            if(j%15==0) keys.KeyboardActivity();
            keys.Update(mouse,false,.016);
            Check(keys.Action == Pose.Typing && keys.Tile.Y/112 >= 288 && keys.Tile.Y/112 < 290,"typing");
        }
        for(int j=0;j<50;j++) keys.Update(mouse,false,.016);
        Check(keys.Action == Pose.Idle,"typing timeout");
        keys.KeyboardActivity();
        keys.Update(new Point(1500,400),false,.016);
        Check(keys.Action == Pose.Jump,"jump priority");
        var inputs=new Motion(mouse,bounds);
        inputs.Update(mouse,2,.016);
        Check(inputs.Action==Pose.Right,"right step");
        var referenceJump=new Motion(mouse,bounds);
        var launch=inputs.Center;
        for(int frame=0;frame<23;frame++) {
            inputs.Update(mouse,frame==0?4:0,.016);
            referenceJump.Update(new Point(referenceJump.Center.X+650,400),0,.016);
            Check(inputs.Action==Pose.Tap && inputs.Center==launch && inputs.Lift==referenceJump.Lift && inputs.Tile.X==referenceJump.Tile.X,"elastic middle jump");
        }
        inputs.Update(mouse,0,.016);
        Check(inputs.Lift==0 && inputs.Action!=Pose.Tap,"land");
        foreach(int key in new[]{1,2}) {
            Point fixedAt=inputs.Center;
            var far=new Point(fixedAt.X-800,fixedAt.Y);
            for(int j=0;j<150;j++) inputs.Update(far,key,.016);
            Check(inputs.Center==fixedAt && inputs.Facing==12,"look left while planted");
            Check(inputs.Tile.X/112==(key==1?15:13) && inputs.Tile.Y/112==74,"correct raised foot");
            far=new Point(fixedAt.X,fixedAt.Y-800);
            for(int j=0;j<45;j++) inputs.Update(far,key,.016);
            Check(inputs.Center==fixedAt && inputs.Facing==24,"follow gaze");
            inputs.Update(far,0,.04);
            Check(inputs.Center==fixedAt && inputs.Tile.Y/112==145,"lower foot");
            inputs.Update(far,0,.07);
            Check(inputs.Action==Pose.Jump,"resume chase");
        }
        var chase = new Motion(mouse, bounds);
        chase.Update(new Point(chase.Center.X + 240,400), false,.016);
        Check(chase.Action == Pose.Run && !chase.Wailing, "cry run");
        Point plant = chase.Center;
        int peaks = 0;
        for (int j=0;j<60;j++) {
            chase.Update(new Point(chase.Center.X + 650,400), false,.016);
            Check(chase.Wailing && chase.Tile.Y / 112 == 240 + chase.Facing,"wail");
            if(j==23) Check(chase.Center.X-plant.X<=235,"short leap");             if (j < 3) Check(chase.Center == plant && chase.Lift == 0, "plant before launch");
            if (chase.Lift == 68) {
                peaks++;
                Check(chase.Tile.X == 6 * Motion.Size, "both feet tucked at apex");
            }
        }
        Check(peaks == 3,"repeat leap");
        for(int j=0;j<25;j++) {
            int h=chase.Lift;
            chase.Update(chase.Center,false,.016);
            Check(Math.Abs(h-chase.Lift)<15,"smooth landing");
        }
        Check(chase.Action==Pose.Idle && chase.Lift==0,"stop crying");
        var pet = new Motion(mouse, bounds);
        for (int i = 0; i < Motion.Directions; ++i)
        {
            var origin = pet.Center;
            double angle = i * 2 * Math.PI / Motion.Directions;
            mouse = new Point(origin.X - (int)(400*Math.Sin(angle)), origin.Y + (int)(400*Math.Cos(angle)));
            pet.Update(mouse, false, .016);
            Check(pet.Action == Pose.Run && pet.Tile.Y/112 == 96 + pet.Facing, "run");
            bool walked = false;
            for (int k = 0; k < 100; ++k)
            {
                pet.Update(mouse, false, .016);
                if (k == 25) Check(pet.Facing == i, "direction " + i);
                walked |= pet.Action == Pose.Walk;
            }
            Check(walked && pet.Action == Pose.Idle, "deceleration");
            double distance = Math.Sqrt(Math.Pow(mouse.X-pet.Center.X, 2) + Math.Pow(mouse.Y-pet.Center.Y, 2));
            Check(Math.Abs(distance-60) < 1, "stopping distance");
        }
        var stopped = pet.Center;
        pet.Update(new Point(mouse.X+1, mouse.Y), false, .016);
        Check(pet.Center == stopped, "jitter");
        pet.Update(mouse, true, .016);
        Check(pet.Action == Pose.Left, "left step");
        for (int i = 0; i < 40; ++i)
        {
            pet.Update(mouse, true, .01);
            Check(pet.Tile.Right <= 19 * Motion.Size, "frame index");
        }
        Check(pet.Action == Pose.Left, "hold left foot");
        pet.Update(mouse, false, 2.99);
        Check(pet.Action == Pose.Idle,"before three seconds");
        pet.Update(mouse, false, .01);
        Check(pet.Tile.Y == 116*112,"first bite at three seconds");
        Check(pet.Action == Pose.Snack, "snack");
        for(int j=0;j<360;j++) {
            pet.Update(mouse,false,1.0/60);
            Check(pet.Tile.X==1344 && pet.Tile.Y/112>=116 && pet.Tile.Y/112<284,"snack loop");
        }
        pet.KeyboardActivity(); pet.Update(mouse,false,.016);
        Check(pet.Action==Pose.Typing,"interrupt snack");
        pet.Update(mouse,false,8);
        pet.Update(new Point(-200, 30), false, .1);
        Check(pet.Action == Pose.Jump, "wake and chase across monitors");
        CheckTurning(bounds);
        for(int id=0;id<13;id++)for(int f=0;f<240;f++) {
            double lift;int n=ConsoleWindow.Frame(id,f/60.0,out lift);
            Check(n>=0 && n<496 && lift>=0 && lift<=1,"preview range");
        }
        var options=new Preferences();options.V[0]=175;options.V[1]=6;options.V[2]=180;options.V[3]=0;
        var config=System.IO.Path.GetTempFileName();
        try {
            Check(options.Save(config),"save preferences");var saved=new Preferences();saved.Read(config);
            Check(string.Join(",",saved.V)=="175,6,180,0","reload preferences");
            saved.Enabled=false;saved.Pointer=true;saved.Maximized=true;saved.Fullscreen=false;
            saved.Add("App.exe");saved.Add("app.exe");saved.Save(config);
            var rules=new Preferences();rules.Read(config);
            Check(!rules.Enabled&&rules.Pointer&&rules.Maximized&&!rules.Fullscreen&&rules.Excluded.Count==1&&rules.Contains("APP.EXE"),"visibility persistence");
            Check(Pet.ShouldHide(rules,IntPtr.Zero,IntPtr.Zero),"disabled");
            rules.Enabled=true;
            using(var win=new System.Windows.Forms.Form()){
                win.FormBorderStyle=System.Windows.Forms.FormBorderStyle.None;
                win.Bounds=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
                var hwnd=win.Handle;
                Check(!Pet.ShouldHide(rules,hwnd,IntPtr.Zero),"fullscreen rule off");
                rules.Fullscreen=true;Check(Pet.ShouldHide(rules,hwnd,IntPtr.Zero),"fullscreen");
                win.Width/=2;Check(!Pet.ShouldHide(rules,hwnd,IntPtr.Zero),"partial window");
                rules.Add(System.Diagnostics.Process.GetCurrentProcess().ProcessName+".exe");
                Check(Pet.ShouldHide(rules,hwnd,IntPtr.Zero)&&Pet.ShouldHide(rules,IntPtr.Zero,hwnd),"active and pointer exclusion");
                rules.Pointer=false;Check(!Pet.ShouldHide(rules,IntPtr.Zero,hwnd),"restore after switching");
            }
        } finally {System.IO.File.Delete(config);}
        var demo=new Motion(mouse,bounds,options);
        for(int j=0;j<420;j++) demo.Update(mouse,false,.016);
        Check(demo.Action==Pose.Snack && Math.Abs(demo.Center.X-mouse.X)==180,"custom gap and delay");
        foreach(int sensitivity in new int[]{0,1,2}) {
            options.V[3]=sensitivity;var circle=new Motion(mouse,bounds,options);
            int count=0;
            while(count<110 && circle.Action!=Pose.Dizzy){double a=count++*Math.PI/16;
                circle.Update(new Point(mouse.X+(int)(120*Math.Cos(a)),mouse.Y+(int)(120*Math.Sin(a))),false,.01);}
            Check(Math.Abs(count-32*options.Turns)<6,"custom sensitivity");
        }
        using (var window = new Pet())
        {
#if VERIFY
            foreach(int size in new int[]{50,125,200}) Check(window.CheckScale(size),"transparent scaled sprite");
#endif
            // The constructor submits a real layered frame without showing the window.
            int flags = GetWindowLong(window.Handle, -20);
            Check((flags & 0x08080020) == 0x08080020, "layered click-through window");
        }
        Console.WriteLine("OK: 48 directions, gradual reversal, wrap, return, pursuit, click, snack, wake, layered window");
    }

    static void CheckTurning(Rectangle bounds)
    {
        var m = new Motion(new Point(700, 400), bounds);
        Point start = m.Center;
        var opposite = new Point(start.X - 500, start.Y);
        int total = 0;
        for (int i = 0; i < 30; ++i)
        {
            int before = m.Facing;
            m.Update(opposite, false, 1.0/60);
            int change = Math.Abs((int)Math.IEEERemainder(m.Facing - before, Motion.Directions));
            Check(change <= 2, "abrupt U-turn");
            total += change;
            if (i == 0) Check(m.Center == start, "backward slide");
        }
        Check(total == Motion.Directions/2, "U-turn completion without oscillation");
        // Aim just to either side of the front seam, then wait for the resting turn.
        foreach (int sign in new int[] { 1, -1 })
        {
            var mouse = new Point(m.Center.X + sign*8, m.Center.Y + 60);
            for (int k = 0; k < 30; k++)
            {
                m.Update(mouse, false, 1.0/60);
                if (sign == -1) Check(m.Facing <= 1 || m.Facing == Motion.Directions-1, "wrap");
            }
            Check(m.Facing == (sign == 1 ? Motion.Directions-1 : 1), "seam");
        }
        var behind = new Point(m.Center.X, m.Center.Y - 60);
        for (int i = 0; i < 120; ++i)
        {
            int before = m.Facing;
            m.Update(behind, false, 1.0/60);
            if (i == 60) Check(m.Facing == Motion.Directions/2, "hold heading");
            if (i > 65) Check(Math.Abs(Math.IEEERemainder(m.Facing - before, Motion.Directions)) <= 1, "idle snap");
        }
        Check(m.Facing == 0, "return to front");
    }
}
