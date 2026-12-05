using System;

namespace DeskMate {
    internal sealed class ControllerIdle {
        internal const long IdleMilliseconds=120000;
        internal const int PollMilliseconds=20, NoDevicePollMilliseconds=80;
        long last=-1,missingSince=-1;
        int pendingX,pendingY;
        IntPtr pendingDisplay;
        long pendingSince=-1,pendingLast=-1;
        internal bool Suppressed {get;private set;}
        internal bool Sample(long now,bool input,bool connected=true,bool manuallyDragging=false) {
            if(connected)missingSince=-1;
            else if(missingSince<0 || now<missingSince)missingSince=now;
            else if(now-missingSince>=1500){Reset();missingSince=now;return false;}
            if(!connected)input=false;
            if(last>=0 && (now<last || now-last>=IdleMilliseconds))Reset();
            if(input)last=now;
            if(last>=0 && manuallyDragging)ClaimManualPosition();
            return last>=0;
        }
        internal void Reset(){last=missingSince=-1;Suppressed=false;ClearRetarget();}
        internal void Suppress(){Suppressed=true;}
        internal void ClaimManualPosition() {
            if(last>=0)Suppress();
            ClearRetarget();
        }
        internal void ClearRetarget(){pendingSince=pendingLast=-1;}
        internal bool AcceptRetarget(long now,int x,int y,IntPtr display=default(IntPtr)) {
            if(pendingSince<0 || now<pendingLast || now-pendingLast>900 || x!=pendingX || y!=pendingY || display!=pendingDisplay) {
                pendingX=x;pendingY=y;pendingDisplay=display;pendingSince=pendingLast=now;return false;
            }
            pendingLast=now;
            if(now-pendingSince<450)return false;
            ClearRetarget();return true;
        }
        internal static bool Input(ushort buttons,byte lt,byte rt,short lx,short ly,short rx,short ry){
            const int dead=12000;
            return buttons!=0 || lt>48 || rt>48 || Math.Abs((int)lx)>dead || Math.Abs((int)ly)>dead ||
                Math.Abs((int)rx)>dead || Math.Abs((int)ry)>dead;
        }
        internal static bool ParkCorner(MovieArea screen,MovieArea pet,MovieArea avoid,out int x,out int y) {
            if(!Corner(screen,pet,out x,out y))return false;
            if(avoid==null || !avoid.Good)return true;
            int left=Math.Min(x,screen.L+24),top=Math.Min(y,screen.T+16);
            int[] xs={x,left,x,left},ys={y,y,top,top};
            long best=long.MaxValue;
            for(int i=0;i<xs.Length;i++) {
                long width=Math.Max(0,Math.Min(xs[i]+pet.Width,avoid.R)-Math.Max(xs[i],avoid.L));
                long height=Math.Max(0,Math.Min(ys[i]+pet.Height,avoid.B)-Math.Max(ys[i],avoid.T));
                long overlap=width*height;
                if(overlap>=best)continue;
                best=overlap;x=xs[i];y=ys[i];
                if(best==0)break;
            }
            return true;
        }
        internal static long Distance(MovieArea screen,MovieArea pet) {
            long x=Math.Max(0,Math.Max(screen.L-pet.R,pet.L-screen.R));
            long y=Math.Max(0,Math.Max(screen.T-pet.B,pet.T-screen.B));
            return x*x+y*y;
        }
        internal static bool Fit(MovieArea work,MovieArea pet,int desiredX,int desiredY,out int x,out int y) {
            x=y=0;
            if(work==null || !work.Good || pet==null || !pet.Good)return false;
            x=Math.Max(work.L,Math.Min(desiredX,work.R-pet.Width));
            y=Math.Max(work.T,Math.Min(desiredY,work.B-pet.Height));
            return true;
        }
        internal static bool Corner(MovieArea screen,MovieArea pet,out int x,out int y) {
            x=y=0;
            if(screen==null || !screen.Good || pet==null || !pet.Good)return false;
            x=Math.Max(screen.L,screen.R-pet.Width-24);
            y=Math.Max(screen.T,screen.B-pet.Height-16);
            return true;
        }
    }
    internal struct ControllerControls {
        internal uint Packet;
        internal ushort Buttons;
        internal byte LT,RT;
        internal short LX,LY,RX,RY;
        internal bool Active {
            get {return ControllerIdle.Input(Buttons,LT,RT,LX,LY,RX,RY);}
        }
        static bool StickChanged(short value,short anchor) {
            return Math.Abs((int)value)>12000 && Math.Abs((int)value-anchor)>=4000;
        }
        static bool TriggerChanged(byte value,byte anchor) {
            return value>48 && Math.Abs((int)value-anchor)>=12;
        }
        internal bool MeaningfulSince(ControllerControls previous,ControllerControls anchor) {
            return (Buttons & ~previous.Buttons)!=0 ||
                StickChanged(LX,anchor.LX) || StickChanged(LY,anchor.LY) ||
                StickChanged(RX,anchor.RX) || StickChanged(RY,anchor.RY) ||
                TriggerChanged(LT,anchor.LT) || TriggerChanged(RT,anchor.RT);
        }
    }
    // Each physical slot owns its hold independently. A focus change invalidates
    // that ownership, even if the old window later comes back to the foreground.
    internal sealed class ControllerInputArm {
        struct Slot {
            internal bool Armed;
            internal IntPtr Window,ObservedWindow;
            internal ControllerControls Previous,Anchor;
        }
        readonly Slot[] slots=new Slot[4];
        internal bool Sample(int index,bool connected,ControllerControls current,IntPtr foreground) {
            if(index<0 || index>=slots.Length)return false;
            Slot state=slots[index];
            if(!connected){slots[index]=default(Slot);return false;}
            if(!current.Active){
                state.Armed=true;state.Window=IntPtr.Zero;state.ObservedWindow=foreground;
                state.Previous=state.Anchor=current;slots[index]=state;
                return false;
            }
            if(!state.Armed)return false;
            if(state.ObservedWindow!=foreground){
                state.ObservedWindow=foreground;
                state.Window=IntPtr.Zero;
                state.Anchor=state.Previous;
            }
            if(current.Packet!=state.Previous.Packet && current.MeaningfulSince(state.Previous,state.Anchor)){
                state.Anchor=current;
                state.Window=foreground;
            }
            state.Previous=current;slots[index]=state;
            return state.Window!=IntPtr.Zero;
        }
        internal void Reset(){Array.Clear(slots,0,slots.Length);}
    }
    // Closing a menu can delay movement. Turning the feature back on before then
    // must not cancel an already promised return to the old position.
    internal sealed class ControllerOptionReturn {
        internal bool Pending {get;private set;}
        internal void Changed(bool enabled,bool parked){if(!enabled)Pending=parked;}
        internal void Complete(){Pending=false;}
    }
}
