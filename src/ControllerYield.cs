using System;
using System.Runtime.InteropServices;

namespace DeskMate {
    public sealed partial class PetWindow {
        // Controller yielding is automatic and is not stored in the settings.
#if CONTROLLER_TEST
        bool controllerYieldEnabled=true;
#else
        const bool controllerYieldEnabled=true;
#endif
        readonly ControllerIdle controllerIdle=new ControllerIdle();
        readonly ControllerInputArm controllerArm=new ControllerInputArm();
        readonly ControllerOptionReturn controllerReturn=new ControllerOptionReturn();
        NativeRect controllerHome;
        IntPtr controllerForeground;
        uint controllerForegroundThread,controllerForegroundProcess;
        bool controllerParked,controllerDisplayChanged;
        long controllerProbeAt,controllerRetargetUntil,controllerLastPoll=-1;
        bool controllerRetargetAfterRelease;
        const int ControllerParkedGeometryMilliseconds=60, ControllerFirstMoveRetryMilliseconds=300;
        long controllerGeometryAt;
        IntPtr controllerGeometryGame;
        bool controllerGeometryChecked;
        IntPtr controllerSettleMonitor;
        MovieArea controllerSettleWork;
        long controllerSettleAt,controllerSettleUntil;
        int controllerSettleX,controllerSettleY;
        int controllerApi;

        [StructLayout(LayoutKind.Sequential)]
        struct ControllerState {
            public uint Packet;
            public ushort Buttons;
            public byte LeftTrigger,RightTrigger;
            public short LX,LY,RX,RY;
        }

        [DllImport("xinput1_4.dll",EntryPoint="XInputGetState")]
        static extern uint ControllerState14(uint index,out ControllerState state);
        [DllImport("xinput9_1_0.dll",EntryPoint="XInputGetState")]
        static extern uint ControllerState91(uint index,out ControllerState state);
        delegate bool ControllerMonitorCallback(IntPtr monitor,IntPtr dc,IntPtr bounds,IntPtr data);
        [DllImport("user32.dll")]
        static extern bool EnumDisplayMonitors(IntPtr dc,IntPtr clip,ControllerMonitorCallback callback,IntPtr data);

        bool ControllerInputPresent(IntPtr foreground,out bool connected) {
            connected=false;
            bool input=false;
            for(uint i=0;i<4;i++) {
                ControllerState state=default(ControllerState);
                uint result=1167;
                if(controllerApi==0)try{result=ControllerState14(i,out state);}
                catch(DllNotFoundException){controllerApi=1;}
                catch(EntryPointNotFoundException){controllerApi=1;}
                if(controllerApi==1)try{result=ControllerState91(i,out state);}
                catch(DllNotFoundException){controllerApi=2;}
                catch(EntryPointNotFoundException){controllerApi=2;}
                bool present=controllerApi<2 && result==0;
                connected|=present;
                input|=controllerArm.Sample((int)i,present,new ControllerControls{
                    Packet=state.Packet,Buttons=state.Buttons,LT=state.LeftTrigger,RT=state.RightTrigger,
                    LX=state.LX,LY=state.LY,RX=state.RX,RY=state.RY
                },foreground);
            }
            return input;
        }
#if CONTROLLER_TEST
        void SetControllerYield(bool enabled) {
            controllerYieldEnabled=enabled;
            controllerReturn.Changed(enabled,controllerParked);
            if(!enabled){controllerIdle.Reset();controllerArm.Reset();controllerForeground=IntPtr.Zero;controllerLastPoll=-1;ForgetControllerRetarget();InvalidateControllerGeometry();}
            controllerProbeAt=0;
            SyncControllerTimer();
        }
#endif
        void ClaimControllerPosition() {
            // A user drag takes ownership of placement for the rest of this session.
            controllerIdle.ClaimManualPosition();
            controllerSettleMonitor=IntPtr.Zero;
            ForgetControllerRetarget();
            if(controllerParked){controllerParked=false;controllerReturn.Complete();}
        }
        void SampleControllerBeforeDrop() {
            if(!dragging || !controllerYieldEnabled)return;
            controllerProbeAt=0;
            ProbeControllerYield(clock.ElapsedMilliseconds);
        }
        bool ControllerMayMove {
            get {
                return handle!=IntPtr.Zero && !disposed && !pressing && !dragging && !manuallyHidden &&
                    !InBedtime && perchTarget==IntPtr.Zero && !PaperPlaneActive && visitor==null &&
                    !ShowingDesktopScene && !WalkingToMovie && !ShowingMovie && !app.FocusActive &&
                    !ToolOpen() && (quickMenu==null || !quickMenu.IsOpen) && !menu.Visible && beachChangeAt<0;
            }
        }
        IntPtr ControllerForegroundDisplay(IntPtr foreground,uint pid,out NativeRect bounds) {
            bounds=new NativeRect();
            if(foreground==IntPtr.Zero || pid==GetCurrentProcessId() || IsIconic(foreground))return IntPtr.Zero;
            var name=new System.Text.StringBuilder(96);
            if(GetClassName(foreground,name,name.Capacity)==0)return IntPtr.Zero;
            string kind=name.ToString();
            if(kind=="Progman" || kind=="WorkerW" || kind=="Shell_TrayWnd" || kind=="Shell_SecondaryTrayWnd")return IntPtr.Zero;
            var context=PerchPhysicalCoordinates();
            try {
                var monitor=MonitorFromWindow(foreground,2);
                var info=new NativeMonitor{Size=Marshal.SizeOf(typeof(NativeMonitor))};
                if(monitor==IntPtr.Zero || !GetMonitorInfo(monitor,ref info))return IntPtr.Zero;
                // DWM bounds are physical; don't mix them with virtualized coordinates
                // if entering per-monitor DPI awareness did not succeed.
                if(!(context!=IntPtr.Zero && DwmPerchBounds(foreground,9,out bounds,16)==0 && MovieRect(bounds).Good)
                    && !GetWindowRect(foreground,out bounds))return IntPtr.Zero;
                return MovieRect(bounds).Good?monitor:IntPtr.Zero;
            } finally {RestorePerchDpi(context);}
        }
        void ProbeControllerYield(long now) {
            controllerDisplayChanged=false;
            UpdateControllerPosition(now);
            // Reconcile the independent fullscreen rule after the monitor
            // move and after restoring the WPF thread's native DPI context.
            if(controllerDisplayChanged)RefreshFullscreenVisibility(now);
        }
        void UpdateControllerPosition(long now) {
            if(controllerSettleMonitor!=IntPtr.Zero)FinishControllerDpi(now);
            if(!controllerYieldEnabled && !controllerParked)return;
            if(now<controllerProbeAt && now>=controllerLastPoll)return;
            if(controllerLastPoll>=0 && (now<controllerLastPoll || now-controllerLastPoll>=12000)){
                // A stalled dispatcher or resume gives us no evidence that the
                // window/controller remained continuous. Arm fresh input again.
                controllerArm.Reset();
                ForgetControllerRetarget();
                InvalidateControllerGeometry();
            }
            controllerLastPoll=now;
            controllerProbeAt=now+ControllerIdle.PollMilliseconds;
            if(controllerReturn.Pending) {
                if(!controllerParked)controllerReturn.Complete();
                else if(ControllerMayMove)RestoreControllerHome();
                return;
            }
            bool connected=false;
            NativeRect area=new NativeRect();
            IntPtr foreground=controllerYieldEnabled?GetForegroundWindow():IntPtr.Zero;
            uint pid=0;
            uint thread=foreground==IntPtr.Zero?0:GetWindowThreadProcessId(foreground,out pid);
            if(thread==0)foreground=IntPtr.Zero;
            bool ownerChanged=thread!=controllerForegroundThread || pid!=controllerForegroundProcess;
            if(foreground!=controllerForeground || ownerChanged){
                // Win32 can recycle an HWND. A distinct process/thread using the
                // same numeric value cannot inherit a previous button hold.
                if(foreground!=IntPtr.Zero && foreground==controllerForeground)controllerArm.Reset();
                controllerForeground=foreground;
                controllerForegroundThread=thread;
                controllerForegroundProcess=pid;
                ForgetControllerRetarget();
                InvalidateControllerGeometry();
            }
            bool input=controllerYieldEnabled && ControllerInputPresent(foreground,out connected);
            if(!connected){
                ForgetControllerRetarget();
                if(!controllerParked)controllerProbeAt=now+ControllerIdle.NoDevicePollMilliseconds;
            }
            bool followingTap=connected && now<controllerRetargetUntil;
            // Keep XInput and foreground identity on the fast clock. Only
            // geometry is sampled less often while already parked; a first
            // press or changed foreground forces a fresh sample immediately.
            bool refreshGeometry=!controllerParked || now>=controllerGeometryAt;
            if(refreshGeometry){
                controllerGeometryAt=now+ControllerParkedGeometryMilliseconds;
                controllerGeometryChecked=input || followingTap;
                controllerGeometryGame=controllerGeometryChecked?ControllerForegroundDisplay(foreground,pid,out area):IntPtr.Zero;
            }
            IntPtr game=input || followingTap?controllerGeometryGame:IntPtr.Zero;
            // A short press after a pad-neutral interval cannot be lost to an
            // older cached "no game" result.
            if(!refreshGeometry && !controllerGeometryChecked && input){
                refreshGeometry=true;
                controllerGeometryAt=now+ControllerParkedGeometryMilliseconds;
                controllerGeometryChecked=true;
                game=controllerGeometryGame=ControllerForegroundDisplay(foreground,pid,out area);
            }
            bool active=controllerYieldEnabled && controllerIdle.Sample(now,input && game!=IntPtr.Zero,connected,dragging);
            if(!active) {
                ForgetControllerRetarget();
                if(controllerParked && ControllerMayMove)RestoreControllerHome();
                return;
            }
            if(controllerIdle.Suppressed || !ControllerMayMove) {
                ForgetControllerRetarget();
                return;
            }
            if(game==IntPtr.Zero || app.Data.Quiet) {
                ForgetControllerRetarget();
                if(controllerParked && refreshGeometry)RecoverControllerBounds();
                return;
            }
            // A real press can end before the placement dwell. Keep its intent
            // briefly, but keep checking focus and geometry and don't renew idle.
            if(controllerParked && input){
                controllerRetargetUntil=now+900;
                controllerRetargetAfterRelease=false;
            } else if(followingTap && !controllerRetargetAfterRelease){
                controllerIdle.ClearRetarget();
                controllerRetargetAfterRelease=true;
            }
            if(!refreshGeometry)return;
            var dpi=PerchPhysicalCoordinates();
            try {
                NativeRect own;
                var gameInfo=new NativeMonitor{Size=Marshal.SizeOf(typeof(NativeMonitor))};
                if(!GetMonitorInfo(game,ref gameInfo) || !GetWindowRect(handle,out own)){
                    controllerIdle.ClearRetarget();
                    return;
                }
                MovieArea gameArea=MovieRect(gameInfo.Work);
                MovieArea best=null;
                IntPtr destination=game;
                long bestDistance=long.MaxValue;
                EnumDisplayMonitors(IntPtr.Zero,IntPtr.Zero,delegate(IntPtr monitor,IntPtr dc,IntPtr bounds,IntPtr data) {
                    if(monitor==game)return true;
                    var info=new NativeMonitor{Size=gameInfo.Size};
                    if(!GetMonitorInfo(monitor,ref info))return true;
                    var candidate=MovieRect(info.Work);
                    long distance=ControllerIdle.Distance(candidate,MovieRect(own));
                    if(candidate.Good && distance<bestDistance){bestDistance=distance;best=candidate;destination=monitor;}
                    return true;
                },IntPtr.Zero);
                var avoid=best==null?MovieRect(area):null;
                int x,y;
                var ownArea=MovieRect(own);
                if(!ControllerIdle.ParkCorner(best??gameArea,ownArea,avoid,out x,out y))return;
                if(controllerParked && Math.Abs(own.Left-x)<20 && Math.Abs(own.Top-y)<20 &&
                    ownArea.L>=(best??gameArea).L && ownArea.T>=(best??gameArea).T &&
                    ownArea.R<=(best??gameArea).R && ownArea.B<=(best??gameArea).B) {
                    ForgetControllerRetarget();
                    return;
                }
                if(controllerParked && !controllerIdle.AcceptRetarget(now,x,y,destination))return;
                if(!MoveControllerWithin(destination,ownArea,x,y,false,best??gameArea)) {
                    // A brief deliberate press should not be lost because the
                    // first native move failed during display/focus transitions.
                    // Only fresh input opens or extends this short retry window.
                    if(!controllerParked && input)controllerRetargetUntil=now+ControllerFirstMoveRetryMilliseconds;
                    controllerIdle.ClearRetarget();
                    return;
                }
                if(!controllerParked)controllerHome=own;
                controllerSettleMonitor=IntPtr.Zero;
                controllerParked=true;
                ForgetControllerRetarget();
                InvalidateControllerGeometry();
            } finally {RestorePerchDpi(dpi);}
        }
        void InvalidateControllerGeometry() {
            controllerGeometryAt=0;
            controllerGeometryGame=IntPtr.Zero;
            controllerGeometryChecked=false;
        }
        void ForgetControllerRetarget() {
            controllerIdle.ClearRetarget();
            controllerRetargetUntil=0;
            controllerRetargetAfterRelease=false;
        }
        // Read the work area again at the point of application. Do not replay
        // a position calculated for a display whose monitor handle is now gone.
        bool MoveControllerWithin(IntPtr monitor,MovieArea own,int desiredX,int desiredY,bool verifyCorrection=false,MovieArea expectedWork=null) {
            bool moved;
            IntPtr previousDisplay=app.Data.HideFullscreen?MonitorFromWindow(handle,2):IntPtr.Zero;
            if(!TryControllerPlacement(monitor,own,desiredX,desiredY,out moved,expectedWork))return false;
            if(!moved)return true;
            shellCheckAt=0;
            if(previousDisplay!=IntPtr.Zero && previousDisplay!=monitor &&
                MonitorFromWindow(handle,2)==monitor)controllerDisplayChanged=true;
            // Crossing monitors can grow the window footprint. Retain a pending
            // restore if the second measurement or its adjustment fails; the
            // next probe retries without losing the original home position.
            NativeRect current;
            bool adjusted;
            bool fitted=GetWindowRect(handle,out current) &&
                TryControllerPlacement(monitor,MovieRect(current),current.Left,current.Top,out adjusted,expectedWork);
            // A successful first park must still remember home even if a
            // correction cannot yet be applied. Parked probes can recover it.
            return fitted || !verifyCorrection;
        }
        bool TryControllerPlacement(IntPtr monitor,MovieArea own,int desiredX,int desiredY,out bool moved,MovieArea expectedWork=null) {
            moved=false;
            var info=new NativeMonitor{Size=Marshal.SizeOf(typeof(NativeMonitor))};
            int x,y;
            if(monitor==IntPtr.Zero || !GetMonitorInfo(monitor,ref info))return false;
            var currentWork=MovieRect(info.Work);
            // A monitor handle can survive a display re-layout while the
            // coordinates that justified an earlier move no longer do.
            if(expectedWork!=null && (currentWork.L!=expectedWork.L || currentWork.T!=expectedWork.T ||
                currentWork.R!=expectedWork.R || currentWork.B!=expectedWork.B))return false;
            if(!ControllerIdle.Fit(currentWork,own,desiredX,desiredY,out x,out y))return false;
            if(x==own.L && y==own.T)return true;
            // SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE
            moved=SetWindowPos(handle,IntPtr.Zero,x,y,0,0,0x1|0x4|0x10);
            return moved;
        }
        void RecoverControllerBounds() {
            var dpi=PerchPhysicalCoordinates();
            try {
                NativeRect own;
                if(!GetWindowRect(handle,out own))return;
                var monitor=MonitorFromWindow(handle,2);
                MoveControllerWithin(monitor,MovieRect(own),own.Left,own.Top);
            } finally {RestorePerchDpi(dpi);}
        }
        void FinishControllerDpi(long now) {
            if(now>controllerSettleUntil || !ControllerMayMove){
                controllerSettleMonitor=IntPtr.Zero;
                return;
            }
            if(now<controllerSettleAt)return;
            controllerSettleAt=now+80;
            var dpi=PerchPhysicalCoordinates();
            try {
                NativeRect own;
                if(!GetWindowRect(handle,out own))return;
                // A user, WPF or another feature moved the pet in the meantime.
                // This delayed repair owns only the position we just restored.
                if(own.Left!=controllerSettleX || own.Top!=controllerSettleY){
                    controllerSettleMonitor=IntPtr.Zero;
                    return;
                }
                bool moved;
                if(!TryControllerPlacement(controllerSettleMonitor,MovieRect(own),own.Left,own.Top,out moved,controllerSettleWork) || !moved)return;
                if(GetWindowRect(handle,out own)){
                    controllerSettleX=own.Left;
                    controllerSettleY=own.Top;
                } else controllerSettleMonitor=IntPtr.Zero;
            } finally {RestorePerchDpi(dpi);}
        }
        void RestoreControllerHome() {
            var dpi=PerchPhysicalCoordinates();
            try {
                NativeRect own;
                if(!GetWindowRect(handle,out own))return;
                var home=controllerHome;
                // MonitorFromRect defaults to the nearest surviving display when
                // the original display went away. Clamp before the first move.
                var monitor=MonitorFromRect(ref home,2);
                if(!MoveControllerWithin(monitor,MovieRect(own),home.Left,home.Top,true))return;
                // A WPF DPI layout can resize after the synchronous native move
                // has returned. Recheck briefly without locking the user out.
                var info=new NativeMonitor{Size=Marshal.SizeOf(typeof(NativeMonitor))};
                if(GetWindowRect(handle,out own) && GetMonitorInfo(monitor,ref info)){
                    controllerSettleWork=MovieRect(info.Work);
                    controllerSettleMonitor=monitor;
                    controllerSettleX=own.Left;
                    controllerSettleY=own.Top;
                    controllerSettleAt=controllerLastPoll+60;
                    controllerSettleUntil=controllerLastPoll+310;
                }
                controllerParked=false;
                controllerReturn.Complete();
                ForgetControllerRetarget();
                InvalidateControllerGeometry();
            } finally {RestorePerchDpi(dpi);}
        }
    }
}
