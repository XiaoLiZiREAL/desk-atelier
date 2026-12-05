// Production ControllerYield.cs is compiled unchanged. This partial provides
// the other PetWindow members and controlled substitutes for their Win32 calls.
using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
namespace System.Windows.Forms {
    public sealed class ToolStripMenuItem { public bool Checked; }
}
namespace DeskMate {
    public partial class SaveData { public bool Quiet,HideFullscreen=true; }
    public sealed partial class PetWindow {
        struct NativeRect { public int Left,Top,Right,Bottom; }
        struct NativeMonitor { public int Size; public NativeRect Bounds,Work; public int Flags; }
        static NativeRect R(int x,int y,int w,int h){return new NativeRect{Left=x,Top=y,Right=x+w,Bottom=y+h};}
        sealed class App { internal SaveData Data=new SaveData(); internal bool FocusActive; public void Save(){} }
        sealed class Menu { internal bool Visible,IsOpen; }
        sealed class Clock { internal long ElapsedMilliseconds; }
        readonly App app=new App();
        readonly Menu menu=new Menu();
        Menu quickMenu=null;
        readonly Clock clock=new Clock();
        IntPtr handle=(IntPtr)10,perchTarget=IntPtr.Zero;
        object visitor=null;
        bool disposed=false,pressing,dragging,manuallyHidden=false,InBedtime=false,PaperPlaneActive=false,
          ShowingDesktopScene=false,WalkingToMovie=false,ShowingMovie=false;
        long beachChangeAt=-1,shellCheckAt;
        bool fullscreenHidden;
        int fullscreenChecks;
        // Simulate PetWindow's existing same-display fullscreen rule. These
        // checks exercise when production ControllerYield asks it to reevaluate.
        void RefreshFullscreenVisibility(long now){
            if(dpiDepth!=0)throw new Exception("Reconcile visibility after the native move leaves its DPI scope");
            fullscreenChecks++;
            fullscreenHidden=app.Data.HideFullscreen && full &&
                MonitorFromWindow(GetForegroundWindow(),2)==MonitorFromWindow(handle,2);
        }
        bool ToolOpen(){return false;}
        void SyncControllerTimer(){}
        static bool alternate,failNextMove;
        static int alternateQueries,failAlternateQuery,moves,focus;
        static int failMoveNumber,resizePrimary,resizeSecondary,geometryReads;
        static int changeAlternateAt,alternateShift,primaryShift,alternateWidth;
        static uint flags;
        static NativeRect pet;
        static bool full,iconic,shell;
        static uint fgProcess,fgThread;
        static int restoredDpi,dpiDepth;
        static IntPtr GetForegroundWindow(){return (IntPtr)focus;}
        static uint GetWindowThreadProcessId(IntPtr w,out uint id){id=(w==(IntPtr)10)?1u:fgProcess;return fgThread;}
        static uint GetCurrentProcessId(){return 1;}
        static bool IsIconic(IntPtr w){return iconic;}
        static int GetClassName(IntPtr w,StringBuilder text,int capacity){text.Append(shell?"Shell_TrayWnd":"DemoWindow");return text.Length;}
        static IntPtr PerchPhysicalCoordinates(){dpiDepth++;return (IntPtr)99;}
        static void RestorePerchDpi(IntPtr ctx){if(ctx!=(IntPtr)99)throw new Exception("Bad DPI context");dpiDepth--;restoredDpi++;}
        static int DwmPerchBounds(IntPtr w,int which,out NativeRect r,int bytes){return GetWindowRect(w,out r)?0:1;}
        static bool GetWindowRect(IntPtr w,out NativeRect r){
            if(w!=(IntPtr)10)geometryReads++;
            int x=w==(IntPtr)12?1000:0;
            r=w==(IntPtr)10?pet:full?R(x,0,1000,800):R(x+20,60,680,510);
            return w!=(IntPtr)0;
        }
        static IntPtr MonitorFromWindow(IntPtr w,uint flags){
            return (IntPtr)(alternate && (w==(IntPtr)12 || w==(IntPtr)10 && pet.Left>=1000)?2:1);
        }
        static IntPtr MonitorFromRect(ref NativeRect r,uint flags){return (IntPtr)(alternate && r.Left>=1000?2:1);}
        static bool GetMonitorInfo(IntPtr monitor,ref NativeMonitor info){
            if(monitor==(IntPtr)2) {
                alternateQueries++;
                if(alternateQueries==failAlternateQuery || !alternate)return false;
                if(alternateQueries==changeAlternateAt)alternateShift=1100;
            }
            if(monitor!=(IntPtr)1 && monitor!=(IntPtr)2)return false;
            info.Bounds=R(monitor==(IntPtr)2?1000+alternateShift:primaryShift,0,1000,800);
            info.Work=R(info.Bounds.Left,0,monitor==(IntPtr)2?alternateWidth:1000,760);
            return true;
        }
        static bool SetWindowPos(IntPtr w,IntPtr a,int x,int y,int width,int height,uint options){
            if(w!=(IntPtr)10 || a!=IntPtr.Zero || width!=0 || height!=0)throw new Exception("Unexpected move");
            moves++;flags=options;
            if(failNextMove || moves==failMoveNumber){failNextMove=false;return false;}
            int resize=x<1000?resizePrimary:resizeSecondary;
            pet=R(x,y,resize>0?resize:pet.Right-pet.Left,pet.Bottom-pet.Top);
            return true;
        }
        static MovieArea MovieRect(NativeRect r){return new MovieArea(r.Left,r.Top,r.Right,r.Bottom);}
        [DllImport("boundary-shim",EntryPoint="SetPad")]
        static extern void Pad(int present,uint packet,int buttons,int lt,int lx);
        [DllImport("boundary-shim",EntryPoint="SetPadSlot")]
        static extern void PadSlot(int slot,int present,uint packet,int buttons,int lt,int lx);
        [DllImport("boundary-shim",EntryPoint="SetAlternate")]
        static extern void SetAlternate(int state);
        static IntPtr shim;
        static IntPtr Resolve(string name,Assembly asm,DllImportSearchPath? path){
            return name=="boundary-shim" || name=="xinput1_4.dll" || name=="xinput9_1_0.dll" || name=="user32.dll"?shim:IntPtr.Zero;
        }
        void Poll(long t){clock.ElapsedMilliseconds=t;ProbeControllerYield(t);}
        static int checks;
        static void Check(bool b,string why){checks++;if(!b)throw new Exception(why);}
        static void Alternate(bool enabled){alternate=enabled;SetAlternate(enabled?1:0);}
        static PetWindow Setup(bool dual=true,int x=120) {
            Alternate(dual); focus=11; moves=0; flags=0; pet=R(x,170,180,180);
            full=iconic=shell=failNextMove=false; fgProcess=2; fgThread=3; failAlternateQuery=alternateQueries=restoredDpi=dpiDepth=0;
            failMoveNumber=resizePrimary=resizeSecondary=geometryReads=0;
            changeAlternateAt=alternateShift=primaryShift=0; alternateWidth=1000;
            for(int i=1;i<4;i++)PadSlot(i,0,0,0,0,0);
            var w=new PetWindow();w.app.Data.Quiet=false;
            Pad(0,0,0,0,0);w.Poll(0);
            Check(moves==0 && !w.controllerParked,"No-device does not move");
            Pad(1,1,0,0,0);w.Poll(80);
            return w;
        }
        public static int Main(string[] a){
            shim=NativeLibrary.Load(a[0]);NativeLibrary.SetDllImportResolver(typeof(PetWindow).Assembly,Resolve);
            var w=Setup();
            failAlternateQuery=2;
            Pad(1,2,1,0,0);w.Poll(160);
            Check(moves==0 && !w.controllerParked,"Vanished target must not get stale move");
            failNextMove=true; w.Poll(240);
            Check(moves==1 && !w.controllerParked && pet.Left==120,"Native move failure must not commit");
            w.Poll(320);
            Check(moves==2 && w.controllerParked && pet.Left>=1000 && flags==0x15,"Park retry moves without activation or z-order changes");
            Check(dpiDepth==0 && restoredDpi>0,"DPI scope balanced");
            Pad(0,0,0,0,0); w.Poll(400);w.Poll(1880);
            Check(w.controllerParked,"Brief device disconnect should not unpark");
            failNextMove=true;w.Poll(1960);
            Check(w.controllerParked && pet.Left>=1000,"Restore native failure preserves home");
            w.Poll(2040);Check(!w.controllerParked && pet.Left==120 && flags==0x15,"Restore retries with no activation");

            w=Setup();
            failNextMove=true;Pad(1,2,1,0,0);w.Poll(160);
            Check(!w.controllerParked && moves==1,"First park temporarily fails during a short press");
            Pad(1,3,0,0,0);w.Poll(180);
            Check(w.controllerParked && moves==2 && pet.Left>=1000,
                "A released tap can retry a transient first move without extending idle");

            w=Setup();
            failNextMove=true;Pad(1,2,1,0,0);w.Poll(160);
            focus=12;Pad(1,3,0,0,0);w.Poll(180);
            Check(!w.controllerParked && moves==1,"Alt-Tab cancels an unplaced first tap");

            w=Setup();
            failNextMove=true;Pad(1,2,1,0,0);w.Poll(160);
            Pad(1,3,0,0,0);
            for(long t=180;t<460;t+=20){failNextMove=true;w.Poll(t);}
            w.Poll(460);
            Check(!w.controllerParked && moves==15,"Neutral input cannot keep first-move retries alive indefinitely");
            Pad(1,4,1,0,0);failNextMove=false;w.Poll(480);
            Check(w.controllerParked,"Fresh input can park after a failed short-tap retry window");

            w=Setup();full=true;w.fullscreenHidden=true;w.shellCheckAt=1450;
            failNextMove=true;Pad(1,2,1,0,0);w.Poll(160);
            Check(w.fullscreenChecks==0 && w.fullscreenHidden,"Failed placement must not reevaluate visibility");
            w.Poll(180);
            Check(w.controllerParked && !w.fullscreenHidden && w.fullscreenChecks==1 && flags==0x15,
                "The pet becomes eligible to show on its new display in the same controller tick");
            w.SetControllerYield(false);w.Poll(200);
            Check(!w.controllerParked && w.fullscreenHidden && w.fullscreenChecks==2 && flags==0x15,
                "Returning to a still-fullscreen display reapplies legacy hide in the same tick");

            w=Setup(false);full=true;w.fullscreenHidden=true;
            Pad(1,2,1,0,0);w.Poll(160);
            Check(w.controllerParked && w.fullscreenChecks==0 && w.fullscreenHidden,
                "Parking within the only fullscreen display does not override legacy hidden state");

            w=Setup();full=true;w.app.Data.HideFullscreen=false;
            Pad(1,2,1,0,0);w.Poll(160);
            Check(w.controllerParked && !w.fullscreenHidden && w.fullscreenChecks==0,
                "The disabled fullscreen-hide setting stays disabled on display changes");

            w=Setup();full=true;w.manuallyHidden=true;
            Pad(1,2,1,0,0);w.Poll(160);
            Check(!w.controllerParked && w.fullscreenChecks==0 && moves==0,
                "Manual hide prevents controller reposition and any visibility changes");

            w=Setup(true,1200);
            Pad(1,2,1,0,18000);w.Poll(160);
            // Already on the secondary monitor: the actual move is to its corner.
            Check(w.controllerParked && pet.Left>=1000,"Secondary park");
            Alternate(false); w.SetControllerYield(false); w.menu.Visible=true; w.Poll(240);
            Check(w.controllerParked && w.controllerReturn.Pending,"Open menu blocks return");
            w.SetControllerYield(true);w.Poll(320);
            Check(w.controllerParked && w.controllerReturn.Pending,"Rapid re-enable must preserve pending return");
            w.menu.Visible=false;w.Poll(400);
            Check(!w.controllerParked && pet.Right<=1000,"Gone home display restores to surviving one");

            w=Setup();full=true;
            Pad(1,2,1,0,18000);w.Poll(160);
            for(long t=240;t<=120160;t+=80)w.Poll(t);
            w.Poll(120161);
            Check(w.controllerParked,"Continuous hold in same window renews even after original deadline");
            focus=12;w.Poll(120241);w.Poll(120801);
            Pad(1,3,1,0,18800);w.Poll(120881);w.Poll(121441);
            Check(w.controllerParked && pet.Left>=1000 && moves==1,"Window switch and analog jitter must not retarget");
            w.Poll(240241);
            Check(!w.controllerParked && pet.Left==120,"Stale hold must not renew previous foreground session");

            w=Setup();Pad(1,2,1,0,18000);w.Poll(160);
            focus=12;Pad(1,3,1,70,18000);w.Poll(240);
            Pad(1,4,0,0,0);w.Poll(400);
            Pad(1,5,2,0,0);w.Poll(720);
            Check(w.controllerParked && pet.Left>=1000 && moves==1,"An input gap breaks retarget stability");
            for(long t=800;t<=1200;t+=80)w.Poll(t);
            Check(w.controllerParked && pet.Left<1000 && moves==2,"Fresh stable cross-window input retargets");
            Pad(1,6,0,0,0);w.Poll(1280);w.Poll(121280);
            Check(!w.controllerParked && pet.Left==120,"Retarget preserves original home");

            w=Setup();Pad(1,2,1,0,0);w.Poll(160);
            focus=12;Pad(1,3,2,0,0);w.Poll(240);
            w.menu.Visible=true;w.Poll(480);w.menu.Visible=false;w.Poll(720);
            Check(w.controllerParked && pet.Left>=1000 && moves==1,"Menu interruption clears a pending retarget");
            for(long t=800;t<=1200;t+=80)w.Poll(t);
            Check(w.controllerParked && pet.Left<1000 && moves==2,"Retarget is reconsidered only after the menu closes");

            w=Setup(true,1200);focus=12;
            Pad(1,2,1,0,0);w.Poll(160);
            Check(w.controllerParked && pet.Left<1000,"Park away from secondary foreground");
            w.SetControllerYield(false);failAlternateQuery=alternateQueries+1;w.Poll(240);
            Check(w.controllerParked && pet.Left<1000 && moves==1 && w.controllerReturn.Pending,
                "Unable to read restore work area: do not move or clear pending restore");
            w.Poll(320);
            Check(!w.controllerParked && pet.Left==1200 && moves==2,"Retry exact home once work area becomes readable");

            w=Setup(false);w.pressing=w.dragging=true;w.ClaimControllerPosition();
            Pad(1,2,1,0,0);w.clock.ElapsedMilliseconds=100;w.SampleControllerBeforeDrop();
            w.pressing=w.dragging=false;pet=R(300,200,180,180);w.Poll(180);
            Check(!w.controllerParked && pet.Left==300 && moves==0,"Manual drop wins even if first input lands between timer samples");
            Pad(1,3,0,0,0);w.Poll(260);w.Poll(120260);
            Pad(1,4,0,0,23000);w.Poll(120340);
            Check(w.controllerParked && moves==1,"Fresh stick session after drag suppression expires");

            w=Setup();
            // Between old 80 ms samples, the button is down only from 107 to 147.
            w.Poll(100);Pad(1,2,1,0,0);w.Poll(120);
            w.Poll(140);Pad(1,3,0,0,0);w.Poll(160);
            Check(w.controllerParked && moves==1,"20 ms connected polling sees a 40 ms tap between old samples");

            w=Setup();Pad(1,2,1,0,0);w.Poll(160);
            focus=12;Pad(1,3,2,0,0);w.Poll(200);
            Pad(1,4,0,0,0);w.Poll(240);
            for(long t=260;t<690;t+=20)w.Poll(t);
            Check(pet.Left>=1000,"Short tap does not skip geometry dwell");
            for(long t=700;t<=780;t+=20)w.Poll(t);
            Check(pet.Left<1000 && moves==2,"Short tap in stable new foreground still yields");
            w.Poll(120200);
            Check(!w.controllerParked && pet.Left==120,"Tap intent does not renew session activity");

            w=Setup();Pad(1,2,1,0,0);w.Poll(160);
            focus=12;Pad(1,3,2,0,0);w.Poll(200);
            Pad(1,4,0,0,0);w.Poll(240);
            focus=11;w.Poll(320);focus=12;w.Poll(400);w.Poll(700);
            Check(pet.Left>=1000 && moves==1,"Alt-tab round trip invalidates short-tap intent");

            w=Setup();
            PadSlot(1,1,2,1,0,0);w.Poll(160);
            Check(!w.controllerParked,"A held newly plugged slot cannot borrow another slot's neutral");
            PadSlot(1,1,3,0,0,0);w.Poll(180);
            PadSlot(1,1,4,0,70,0);w.Poll(200);
            Check(w.controllerParked && moves==1,"Armed second slot can activate with only its trigger");
            Pad(1,2,1,0,0);w.Poll(220);
            PadSlot(1,0,0,0,0,0);w.Poll(240);
            PadSlot(1,1,5,4,0,0);w.Poll(300);
            focus=12;w.Poll(360);w.Poll(920);
            Check(w.controllerParked && moves==1,"Second slot reconnect and first slot held don't qualify across focus");
            PadSlot(1,1,6,0,0,0);w.Poll(940);
            PadSlot(1,1,7,2,0,0);w.Poll(960);
            for(long t=980;t<=1440;t+=20)w.Poll(t);
            Check(w.controllerParked && moves==2 && pet.Left<1000,"Fresh second-slot press retargets after independent neutral");

            w=Setup(true,790);
            Pad(1,2,1,0,0);w.Poll(160);
            resizePrimary=320;failMoveNumber=moves+2;w.SetControllerYield(false);w.Poll(200);
            Check(w.controllerParked && w.controllerReturn.Pending && pet.Right>1000,
                "Restore cannot commit if destination DPI correction was rejected");
            w.Poll(220);
            Check(!w.controllerParked && !w.controllerReturn.Pending && pet.Right<=1000 && flags==0x15,
                "Restore retries correction using new footprint without stealing focus");

            w=Setup();
            resizeSecondary=320;failMoveNumber=2;Pad(1,2,1,0,0);w.Poll(160);
            Check(w.controllerParked && pet.Right>2000,"Partial park keeps ownership for correction");
            Pad(1,3,0,0,0);w.Poll(180);
            Check(w.controllerParked && pet.Right<=2000 && moves==3,"Park correction retries after the button is released");
            w.SetControllerYield(false);w.Poll(200);
            Check(!w.controllerParked && pet.Left==120,"Partial park still preserves the original home");

            w=Setup();
            Pad(1,2,1,0,0);w.Poll(160);
            // No polls while the workstation is asleep or its dispatcher stalls.
            w.Poll(120200);
            Check(!w.controllerParked && pet.Left==120,"A stale held packet after a long pause cannot keep a session alive");
            w.Poll(120280);
            Check(!w.controllerParked,"Held input immediately after resume should not reopen a session");
            Pad(1,3,0,0,0);w.Poll(120360);
            Pad(1,4,1,0,0);w.Poll(120440);
            Check(w.controllerParked,"A deliberate press after resume can start a new session");

            w=Setup();
            Pad(1,2,1,0,0);w.Poll(160);
            // Same numeric HWND, but its visible replacement has a different owner.
            fgProcess=4;fgThread=5;
            for(long t=240;t<=120160;t+=80)w.Poll(t);
            Check(!w.controllerParked && pet.Left==120,"A recycled HWND must not inherit old held input");
            Pad(1,3,0,0,0);w.Poll(120240);
            Pad(1,4,1,0,0);w.Poll(120320);
            Check(w.controllerParked,"Replacement window can yield after neutral and fresh input");

            w=Setup();Pad(1,2,1,0,0);w.Poll(160);
            geometryReads=0;
            for(long t=180;t<1180;t+=20)w.Poll(t);
            Check(w.controllerParked && moves==1 && geometryReads<=18,
                "A full second of held input must not scan foreground geometry on all 50 input samples");
            focus=12;Pad(1,3,2,0,0);w.Poll(1180);
            Pad(1,4,0,0,0);w.Poll(1200);
            for(long t=1220;t<=1740;t+=20)w.Poll(t);
            Check(w.controllerParked && moves==2 && pet.Left<1000,
                "Fast input immediately after a foreground change survives throttling");

            w=Setup(true,790);Pad(1,2,1,0,0);w.Poll(160);
            w.SetControllerYield(false);w.Poll(200);
            Check(!w.controllerParked && pet.Left==790 && w.controllerSettleMonitor==(IntPtr)1,
                "Controller timer remains eligible briefly after disable and restore");
            pet=R(790,170,320,180);w.Poll(280);
            Check(pet.Right<=1000 && flags==0x15,"Late WPF growth after restore is clamped without taking focus");
            w.Poll(540);
            Check(w.controllerSettleMonitor==IntPtr.Zero,"Delayed correction expires, letting disabled mode stop polling");

            w=Setup(true,790);Pad(1,2,1,0,0);w.Poll(160);
            w.SetControllerYield(false);w.Poll(200);
            w.pressing=w.dragging=true;w.ClaimControllerPosition();
            pet=R(820,170,320,180);w.Poll(280);
            Check(pet.Left==820 && w.controllerSettleMonitor==IntPtr.Zero,"A manual drag cancels delayed DPI repair");

            w=Setup(true,790);Pad(1,2,1,0,0);w.Poll(160);
            w.SetControllerYield(false);w.Poll(200);
            w.menu.Visible=true;pet=R(790,170,320,180);w.Poll(280);
            Check(pet.Left==790 && w.controllerSettleMonitor==IntPtr.Zero,"An open menu owns position ahead of delayed DPI repair");

            w=Setup();changeAlternateAt=2;
            Pad(1,2,1,0,0);w.Poll(160);
            Check(!w.controllerParked && moves==0,"A relocated monitor with the same handle must invalidate the old park corner");
            w.Poll(240);
            Check(w.controllerParked && moves==1 && pet.Right==3076,"Restart placement from the relocated work-area coordinates");

            w=Setup(true,790);Pad(1,2,1,0,0);w.Poll(160);
            w.SetControllerYield(false);w.Poll(200);
            Check(pet.Left==790,"Original restore completed before topology change");
            primaryShift=1100;pet=R(790,170,320,180);
            w.Poll(280);
            Check(pet.Left==790,"Delayed correction must not teleport onto a relocated monitor handle");

            w=Setup();shell=true;Pad(1,2,1,0,0);w.Poll(160);
            Check(!w.controllerParked && moves==0,"Shell is not a controller target");
            focus=10;shell=false;Pad(1,3,2,0,0);w.Poll(240);
            Check(!w.controllerParked && moves==0,"Own window is not a controller target");
            focus=11;iconic=true;Pad(1,4,4,0,0);w.Poll(320);
            Check(!w.controllerParked && moves==0,"Minimized window is not a controller target");
            Console.WriteLine("PASS "+checks+" production-controller checks (synthetic Win32/XInput boundary; not Windows or physical controller)");
            return 0;
        }
    }
}
