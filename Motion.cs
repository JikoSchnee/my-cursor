using System;
using System.Drawing;

// Row groups match bake.py. Direction zero faces down, then clockwise.
enum Pose { Idle, Walk, Run, Tap, Nap, Jump, Typing, Dizzy, Snack, Left, Right, Drag }

sealed class Motion
{
    public const int Size = 112, Frames = 12, Directions = 48;
    public Pose Action { get; private set; }
    public int Facing { get; private set; }
    public Point Center { get { return new Point((int)Math.Round(x), (int)Math.Round(y)); } }
    public Rectangle Tile
    {
        get {
            if (Action >= Pose.Left) {
                int i=(int)(phase*Frames);
                return new Rectangle((13+2*(Action==Pose.Left?1:0)+i%2)*Size,(Facing*6+i/2)*Size,Size,Size);
            }
            if (Action == Pose.Snack)
                return new Rectangle(Frames*Size,(116+(int)(((quiet-SnackDelay)*60)%168))*Size,Size,Size);
            if (Action == Pose.Dizzy) {
                int frame = Math.Min(115, (int)(fall * 60));
                return new Rectangle(Frames*Size,frame*Size,Size,Size);
            }
            return new Rectangle((int)(phase * Frames) * Size, ((int)Action * Directions + (Action == Pose.Typing ? (Facing > 24 ? 1 : 0) : Facing)) * Size, Size, Size); }
    }

    public bool OutsideFollowDistance {
        get {
            double dx=last.X-x, dy=last.Y-y, limit=prefs.V[2]+.1;
            return dx*dx+dy*dy>limit*limit;
        }
    }
    public bool Wailing { get; private set; }
    public int Lift { get; private set; }
    readonly Preferences prefs;
    double SnackDelay {get{return prefs.V[1];}}
    double jump, typing;
    public void KeyboardActivity() { typing = .62; quiet = 0; }
    double x, y, phase, quiet, tapped;
    double heading, target, turnRate;
    const double Circle = 2 * Math.PI;
    bool moving, running;
    int pressed;
    double footHeight;
    Pose foot;
    Point last;

    public Motion(Point mouse, Rectangle bounds, Preferences options=null)
    {
        last = mouse;
        prefs=options ?? new Preferences();
        int offset=prefs.V[2]+10;
        x=mouse.X+(mouse.X-bounds.Left>offset+60?-offset:offset);
        y = Math.Max(bounds.Top + 52, Math.Min(bounds.Bottom - 52, mouse.Y));
        heading = target = Math.Atan2(x - mouse.X, mouse.Y - y);
        Facing = (Directions + (int)Math.Round(heading * Directions / Circle)) % Directions;
    }

    // Integrate in radians, quantizing only the final choice of rendered view.
    double Turn(double elapsed)
    {
        double dt = Math.Min(.035, elapsed);
        double error = Math.IEEERemainder(target - heading, Circle);
        double limit = quiet > 1.2 ? 2 * Math.PI : 5 * Math.PI;
        double desired = Math.Max(-limit, Math.Min(limit, error * 20));
        turnRate += (desired - turnRate) * (1 - Math.Exp(-dt * 45));
        double step = turnRate * dt;
        if (step * error <= 0 || Math.Abs(step) >= Math.Abs(error))
        {
            step = step * error <= 0 ? 0 : error;
            turnRate = 0;
        }
        heading = Math.IEEERemainder(heading + step, Circle);
        double view = heading * Directions / Circle;
        // A little hysteresis keeps a stationary pointer between two views from flickering.
        if (Math.Abs(Math.IEEERemainder(view - Facing, Directions)) > .6)
            Facing = (Directions + (int)Math.Round(view)) % Directions;
        return error - step;
    }

    const double CoastDuration = .86;
    double fallStart, fallSpeed;
    double fall, cooldown, spin, rotation;
    public void Wheel(int delta) {
        if (Action == Pose.Dizzy || delta == 0) return;
        if (spin * delta < 0) spin = 0;
        spin = Math.Max(-2, Math.Min(2, spin + delta / 120.0));
    }
    struct Segment { public double time, angle, length; }
    readonly System.Collections.Generic.Queue<Segment> path = new System.Collections.Generic.Queue<Segment>();
    double turns, time, totalAngle, length, direction;
    Point anchor;
    bool CircleGesture(Point mouse, double dt) {
        time += dt;
        while (path.Count > 0 && time-path.Peek().time > 1.15) {
            Segment old = path.Dequeue(); turns -= Math.Abs(old.angle); totalAngle -= old.angle; length -= old.length;
        }
        if (path.Count == 0) anchor = last;
        double dx = mouse.X-anchor.X, dy = mouse.Y-anchor.Y;
        double step = Math.Sqrt(dx*dx+dy*dy);
        if (step < 6) return false;
        double angle = Math.Atan2(dy,dx);
        double change = path.Count == 0 ? 0 : Math.IEEERemainder(angle-direction,Circle);
        anchor=mouse; direction=angle;
        if (Math.Abs(change)>1.65 || step>350) {
            path.Clear(); turns=totalAngle=length=0; return false;
        }
        turns+=Math.Abs(change); totalAngle+=change; length+=step;
        path.Enqueue(new Segment { time=time, angle=change, length=step });
        return Math.Abs(totalAngle)>=prefs.Turns*Circle-.12 && length>375*prefs.Turns && Math.Abs(totalAngle)>.82*turns;
    }

    public void Update(Point mouse, bool down, double elapsed) { Update(mouse,down?1:0,elapsed); }
    public void Update(Point mouse, int buttons, double elapsed)
    {
        int edge=buttons & ~pressed;
        pressed=buttons;
        int held=buttons&3;
        if (Action!=Pose.Dizzy && (buttons&4)==0 && (held!=0 || footHeight>0)) {
            if (held!=0) {
                if (held!=3 || (edge&3)!=0) foot=(held==1 || (edge&1)!=0) ? Pose.Left : Pose.Right;
                footHeight=Math.Min(1,footHeight+elapsed/.075);
            } else footHeight=Math.Max(0,footHeight-elapsed/.10);
            last=mouse; path.Clear(); turns=length=totalAngle=0;
            spin=rotation=typing=tapped=jump=quiet=0; Wailing=false; Lift=0;
            moving=running=false;
            if (mouse!=Center) target=Math.Atan2(x-mouse.X,mouse.Y-y);
            Turn(elapsed);
            if (footHeight>0) {
                Action=foot;
                phase=Math.Max(1,Math.Round(4*footHeight))/Frames;
                return;
            }
            Action=Pose.Idle; phase=0;
        }
        footHeight=0;
        cooldown = Math.Max(0, cooldown-elapsed);
        if (Action != Pose.Dizzy && cooldown==0 && CircleGesture(mouse,elapsed)) {
            fallStart=Facing*Circle/Directions;
            double gestureSpeed=Math.Abs(totalAngle)/Math.Max(.01,time-path.Peek().time);
            fallSpeed=Math.Sign(totalAngle)*Math.Min(5*Math.PI,gestureSpeed);
            Action=Pose.Dizzy; fall=jump=spin=rotation=typing=tapped=turnRate=0;
            Lift=0; Wailing=false; path.Clear(); turns=length=totalAngle=0;
        }
        if (Action == Pose.Dizzy) {
            fall+=elapsed; last=mouse; quiet=typing=0;
            // Integrate angular velocity with constant braking until the body settles.
            double t=Math.Min(fall,CoastDuration);
            heading=Math.IEEERemainder(fallStart+fallSpeed*t*(1-.5*t/CoastDuration),Circle);
            Facing=(Directions+(int)Math.Round(heading*Directions/Circle))%Directions;
            if (fall<116.0/60) return;
            target=heading; cooldown=2.5;
        }
        if (spin!=0) {
            double step=Math.Sign(spin)*Math.Min(Math.Abs(spin),elapsed*2.25);
            rotation+=step; spin-=step;
            Facing=(Directions+(int)Math.Round((heading/Circle+rotation)*Directions)%Directions)%Directions;
            if (spin==0) { heading=Math.IEEERemainder(heading+rotation*Circle,Circle); rotation=0; }
            last=mouse; Action=Pose.Idle; phase=jump=quiet=tapped=0; Wailing=false; Lift=0;
            return;
        }
        double dx = (double)mouse.X - x, dy = (double)mouse.Y - y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        bool click=(edge&4)!=0, down=buttons!=0;
        quiet = mouse == last && !down ? quiet + elapsed : 0;
        last = mouse;
        // Separate start and stop distances prevent the feet shuffling at rest.
        double gap=prefs.V[2];
        moving = distance > gap+(moving ? .1 : 9);
        running = distance > gap+(running ? 68 : 124);
        if (click && !Wailing && tapped==0) tapped=.384;
        bool stationary=tapped>0;
        bool far = !stationary && distance > gap+(Wailing ? 305 : 450);
        if (Wailing || far || stationary) {
            jump += Math.Min(.05, elapsed) / .384;
            if (jump >= 1 - 1e-9) jump = far ? Math.Max(0, jump - 1) : 0;
            Wailing = !stationary && (far || jump > 0);
            if (stationary) tapped=jump>0 ? .384*(1-jump) : 0;
            double air = Math.Max(0, Math.Min(1, (jump - .125) / .75));
            Lift = (int)Math.Round(272 * air * (1 - air));
        }
        if (moving) quiet = 0;
        if (distance > 18 && quiet == 0) target = Math.Atan2(-dx, dy);
        if (quiet > 1.2) target = 0;
        double remaining = Turn(elapsed);
        double speed = Math.Min(1900, 100 + 3.4 * (distance - gap));
        if (moving && !stationary)
        {
            // Plant the feet through a U-turn instead of sliding backwards.
            speed *= Math.Max(0, Math.Cos(remaining));
            if (Wailing) speed = Lift == 0 ? 0 : Math.Min(speed,780);
            double fraction = Math.Min(distance - gap, speed * Math.Min(.05, elapsed)) / distance;
            x += dx * fraction;
            y += dy * fraction;
        }

        typing = click ? 0 : Math.Max(0, typing - elapsed);
        Pose next = tapped > 0 ? Pose.Tap : Wailing ? Pose.Jump : running ? Pose.Run : typing > 0 ? Pose.Typing : moving ? Pose.Walk :
                    quiet >= SnackDelay ? Pose.Snack : Pose.Idle;
        // Preserve the stride when accelerating or slowing down.
        if (next != Action && !(IsStride(Action) && IsStride(next))) phase = 0;
        Action = next;
        double cycles = Action == Pose.Typing ? 2.5 : IsStride(Action) ? Math.Min(3.2, speed / 115) : Action == Pose.Nap ? .4 : .55;
        phase = (Wailing || tapped>0) ? (Math.Round(jump, 10) + .5 / Frames) % 1 : (phase + elapsed * cycles) % 1;
        if (!Wailing && tapped==0) Lift=0;
    }

    static bool IsStride(Pose pose) { return pose == Pose.Run || pose == Pose.Walk; }
}


