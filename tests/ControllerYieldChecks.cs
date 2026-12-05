using System;
using DeskMate;
class ControllerYieldChecks {
    static int count;
    static void Check(bool value,string message) {
        if(!value)throw new Exception(message);
        count++;
    }
    static long Overlap(int x,int y,MovieArea pet,MovieArea avoid) {
        return (long)Math.Max(0,Math.Min(x+pet.Width,avoid.R)-Math.Max(x,avoid.L)) *
            Math.Max(0,Math.Min(y+pet.Height,avoid.B)-Math.Max(y,avoid.T));
    }
    static void Main() {
        var c=new ControllerIdle();
        Check(!c.Sample(0,false),"plugging in or idling must not activate");
        Check(!ControllerIdle.Input(0,9,20,3000,-2100,3100,90),"drift activates");
        Check(ControllerIdle.Input(8,0,0,0,0,0,0),"button ignored");
        Check(ControllerIdle.Input(0,0,220,0,0,0,0),"trigger ignored");
        Check(ControllerIdle.Input(0,0,0,0,0,-32768,0),"negative stick ignored");
        Check(c.Sample(123,true),"no activity");
        Check(c.Sample(119999,false),"returned early");
        Check(c.Sample(120122,true),"active play should extend the wait");
        Check(c.Sample(240121,false) && !c.Sample(240122,false),"bad inactivity boundary");
        Check(c.Sample(240300,true),"new session ignored");
        c.Suppress();Check(c.Sample(240400,true) && c.Suppressed,"new input undid a manual drag");
        Check(!c.Sample(360400,false) && !c.Suppressed,"drag override survived the whole session");
        Check(c.Sample(360401,true),"next session did not start");
        Check(!c.Sample(0,false),"clock reset retained stale state");
        var left=new MovieArea(-1920,0,0,1040);
        var top=new MovieArea(0,-1080,1920,0);
        var pet=new MovieArea(-400,300,-240,480);
        int x,y;
        Check(ControllerIdle.Distance(left,pet)<ControllerIdle.Distance(top,pet),"wrong secondary");
        Check(ControllerIdle.Corner(left,pet,out x,out y) && x==-184 && y==844,"left display negative coordinates");
        Check(ControllerIdle.Corner(top,pet,out x,out y) && x==1736 && y==-196,"upper display negative coordinates");
        Check(!ControllerIdle.Corner(null,pet,out x,out y),"missing screen accepted");
        Check(ControllerIdle.Corner(new MovieArea(10,20,20,30),pet,out x,out y) && x==10 && y==20,"oversize clamping");
        var primary=new MovieArea(0,0,1920,1040);
        Check(ControllerIdle.ParkCorner(primary,pet,new MovieArea(1220,610,1920,1040),out x,out y) && x==24 && y==844,"normal window avoidance");
        Check(ControllerIdle.ParkCorner(primary,pet,new MovieArea(0,700,1920,1040),out x,out y) && x==1736 && y==16,"wide window avoidance");
        Check(ControllerIdle.ParkCorner(primary,pet,new MovieArea(0,0,1920,1080),out x,out y) && x==1736 && y==844,"fullscreen fallback");
        Check(ControllerIdle.ParkCorner(left,pet,null,out x,out y) && x==-184 && y==844,"secondary display fallback");
        Check(!ControllerIdle.ParkCorner(null,pet,primary,out x,out y),"missing display");
        Check(ControllerIdle.ParkCorner(new MovieArea(10,20,20,30),pet,primary,out x,out y) && x==10 && y==20,"oversized pet clipping");
        c.Reset();
        Check(c.Sample(200,true,true),"live hardware input");
        Check(c.Sample(300,false,false),"transient disconnect returned too early");
        Check(c.Sample(1500,false,true),"brief drop should preserve placement");
        Check(c.Sample(1600,false,false) && c.Sample(3099,false,false),"disconnect grace boundary");
        Check(!c.Sample(3100,false,false),"continuous disconnect failed to return");
        Check(!c.Sample(3200,false,true),"reconnect alone activated");
        Check(!c.AcceptRetarget(1000,10,10),"one competing window moved pet");
        Check(!c.AcceptRetarget(1250,20,10),"new corner should reset pending delay");
        Check(!c.AcceptRetarget(1699,20,10) && c.AcceptRetarget(1700,20,10),"wrong stable retarget boundary");
        Check(!c.AcceptRetarget(2000,30,10) && !c.AcceptRetarget(3000,30,10),"stale retarget evidence persisted");
        c.Reset();
        Check(!c.AcceptRetarget(3500,30,10),"retarget survived session reset");
        var arm=new ControllerInputArm();
        var gameWindow=new IntPtr(64);
        var otherWindow=new IntPtr(65);
        var neutral=new ControllerControls{Packet=1};
        var held=new ControllerControls{Packet=2,Buttons=0x1000};
        Check(!arm.Sample(0,true,held,gameWindow),"enabled with an already held button");
        Check(!arm.Sample(0,true,neutral,gameWindow) && arm.Sample(0,true,held,gameWindow),"neutral-then-press not accepted");
        Check(!arm.Sample(1,true,held,gameWindow),"arming one controller armed another");
        Check(!arm.Sample(0,false,default(ControllerControls),gameWindow) && !arm.Sample(0,true,held,gameWindow),"held value on reconnect reactivated");
        Check(!arm.Sample(0,true,neutral,gameWindow) && arm.Sample(0,true,held,gameWindow),"controller did not re-arm after release");
        arm.Reset();
        Check(!arm.Sample(0,true,held,gameWindow),"off/on incorrectly carried input state");
        c.Reset();
        arm.Sample(0,true,neutral,gameWindow);
        Check(c.Sample(100,arm.Sample(0,true,held,gameWindow)),"deliberate play cannot start");
        Check(c.Sample(119900,arm.Sample(0,true,held,gameWindow)),"same-window hold wrongly expires");
        Check(!arm.Sample(0,true,held,otherWindow),"Alt-Tab carried an unchanged hold into a new window");
        Check(!arm.Sample(0,true,held,gameWindow),"Alt-Tab back revived an abandoned hold");
        Check(c.Sample(239899,arm.Sample(0,true,held,otherWindow)) &&
            !c.Sample(239900,arm.Sample(0,true,held,otherWindow)),"stale held control renewed the idle clock");
        var jitter=held;jitter.Packet=3;jitter.LX=300;
        Check(!arm.Sample(0,true,jitter,otherWindow),"changed packet with tiny analog jitter stole focus ownership");
        jitter.Packet=4;jitter.Buttons|=0x2000;
        Check(c.Sample(240001,arm.Sample(0,true,jitter,otherWindow)) && !c.Suppressed,"fresh second button not accepted after Alt-Tab");
        arm.Sample(0,true,neutral,gameWindow);
        var stick=new ControllerControls{Packet=5,LX=22000};
        Check(arm.Sample(0,true,stick,gameWindow),"deliberate stick deflection did not count");
        stick.Packet++;stick.LX=25950;
        Check(arm.Sample(0,true,stick,gameWindow),"analog hold stopped on tiny motion");
        stick.Packet++;stick.LX=26100;
        Check(!arm.Sample(0,true,stick,otherWindow),"inherited stick drift qualified at the focus boundary");
        stick.Packet++;stick.LX=-22000;
        Check(arm.Sample(0,true,stick,otherWindow),"fresh opposite deflection ignored");
        stick.Packet++;stick.RT=180;
        Check(arm.Sample(0,true,stick,gameWindow),"fresh trigger action ignored after window switch");
        Check(!arm.Sample(0,true,stick,IntPtr.Zero) && !arm.Sample(0,true,stick,gameWindow),"loss of all foreground revived held input");
        c.Reset();
        c.ClaimManualPosition();
        Check(!c.Suppressed,"drag with no session affected future input");
        Check(c.Sample(1000,true,true,true) && c.Suppressed,"first input during a drag did not reserve the manual drop");
        Check(c.Sample(1080,true,true,false) && c.Suppressed,"drop was immediately overridden by the same hold");
        Check(!c.Sample(121080,false) && !c.Suppressed && c.Sample(121081,true),"manual drop suppression survived fresh session");
        c.ClaimManualPosition();
        Check(c.Suppressed,"existing controller session ignored manual ownership before first park");
        var toggle=new ControllerOptionReturn();
        toggle.Changed(false,true);
        toggle.Changed(true,true);
        Check(toggle.Pending,"rapid off/on swallowed the scheduled return");
        toggle.Complete();
        Check(!toggle.Pending,"return was not cleared after application");
        toggle.Changed(false,false);
        Check(!toggle.Pending,"scheduled a return even though pet never moved");
        // Geometry is physical pixels; this harness does not execute Win32 calls.
        // 100%-scaled primary and a 150%-scaled monitor to the primary's left.
        var scaledLeft=new MovieArea(-2560,-120,0,1280);
        var smallPet=new MovieArea(1620,770,1780,950);
        var wideForeground=new MovieArea(-310,180,1370,930);
        var leftDisplay=new IntPtr(11);
        var primaryDisplay=new IntPtr(12);
        c.Reset();
        Check(ControllerIdle.ParkCorner(scaledLeft,smallPet,null,out x,out y) && x<0,"handoff must target negative coordinates");
        Check(!c.AcceptRetarget(0,x,y,leftDisplay),"handoff skipped debounce");
        // Remeasure a pet that crosses onto the scaled display.
        var grownPet=new MovieArea(x,y,x+240,y+270);
        int placedX,placedY;
        Check(ControllerIdle.Fit(scaledLeft,grownPet,x,y,out placedX,out placedY) &&
            placedX== -240 && placedY==1010,"150% destination clips the new footprint");
        Check(!ControllerIdle.Fit(null,smallPet,x,y,out placedX,out placedY),"accepts vanished work area");
        Check(!c.AcceptRetarget(450,x,y,primaryDisplay),"replaced display reused stale retarget decision");
        Check(ControllerIdle.ParkCorner(primary,smallPet,wideForeground,out x,out y),"no primary fallback after unplug");
        Check(!c.AcceptRetarget(500,x,y,primaryDisplay) &&
            !c.AcceptRetarget(949,x,y,primaryDisplay) && c.AcceptRetarget(950,x,y,primaryDisplay),
            "handoff reused a stale point instead of planning on the surviving display");
        Check(x>=primary.L && x+smallPet.Width<=primary.R && y>=primary.T && y+smallPet.Height<=primary.B,
            "fallback parking point is clipped");
        Check(ControllerIdle.Fit(primary,smallPet,-900,-60,out x,out y) && x==0 && y==0,
            "idle restore targets the unplugged original display");
        Check(ControllerIdle.Fit(scaledLeft,grownPet,-80,1200,out x,out y) && x== -240 && y==1010,
            "idle restore at negative seam clips the actual larger footprint");
        Check(ControllerIdle.Fit(primary,smallPet,220,310,out x,out y) && x==220 && y==310,
            "normal restore moved an already safe original point");
        var generator=new Random(1204);
        for(int t=0;t<2048;t++) {
            int a=generator.Next(-400,1700),b=generator.Next(-300,940);
            var avoid=new MovieArea(a,b,a+generator.Next(50,1900),b+generator.Next(60,960));
            Check(ControllerIdle.ParkCorner(primary,pet,avoid,out x,out y),"corner plan missing");
            long actual=Overlap(x,y,pet,avoid);
            long expected=Math.Min(Math.Min(Overlap(24,16,pet,avoid),Overlap(1736,16,pet,avoid)),
                Math.Min(Overlap(24,844,pet,avoid),Overlap(1736,844,pet,avoid)));
            Check(x>=0 && x+pet.Width<=1920 && y>=0 && y+pet.Height<=1040 && expected==actual,"random window placement overlap or bounds");
        }
        Console.WriteLine("PASS "+count+" controller dead-zone, idle, drag override and placement checks");
    }
}
