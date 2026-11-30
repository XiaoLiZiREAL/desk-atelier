using System;
using DeskMate;
internal static class KuronekoHomeMotionChecks
{
    static int checks;
    static void Check(bool condition,string name){if(!condition)throw new InvalidOperationException(name);checks++;}
    static void Main()
    {
        for(int beat=0;beat<4;beat++){
            bool ended;
            int count=0;
            for(int ms=0;ms<15000;ms+=10){
                var p=HomeSeatMotion.At(beat,ms,out ended);
                if(ended){Check(!p.Lounge && !p.Swing && p.Frame==0,"terminal rest");break;}
                Check(beat==0?p.Swing && p.Frame>=0 && p.Frame<8:
                    p.Lounge && p.Frame>=(beat-1)*8 && p.Frame<beat*8,"bounded atlas");
                count++;
            }
            Check(count>310,"nontrivial timing");
        }
        var ready=new WindowSeatRoutine(KuronekoWardrobe.HomeArt,5,0,true,true);
        var blocked=new WindowSeatRoutine(KuronekoWardrobe.HomeArt,5,0,true,true);
        var noAssets=new WindowSeatRoutine(KuronekoWardrobe.HomeArt,4,0);
        int seen=0;
        for(int t=0;t<=190000;t+=110){
            var p=ready.At(t,false);
            if(p.Swing)seen|=1;
            if(p.Lounge)seen|=(1<<(1+p.Frame/8));
            var q=blocked.At(t,false,true);
            Check(!q.Swing&&!q.Lounge&&q.Frame==0,"blocked mode");
            var n=noAssets.At(t,false);
            Check(!n.Swing&&!n.Lounge&&n.Frame==0,"missing atlases");
        }
        Check(seen==15,"all four home routine beats reached");
        var quiet=ready.At(190100,true);
        Check(!quiet.Swing&&!quiet.Lounge&&quiet.Frame==0,"quiet cuts to rest");
        ready.InterruptForGesture(190150);
        Check(ready.At(190250,false).Frame==0,"gesture postpones");
        var focus=new FocusCompanionCue();
        focus.Start();
        Check(focus.Step("kuroneko",0,true,false,true)==FocusCompanionCue.BridgeFirst,"entry starts");
        int frame=0;
        for(int t=100;t<6000;t+=100)frame=focus.Step("kuroneko",t,true,false,true);
        Check(frame<FocusCompanionCue.BridgeFirst&&frame>=0,"writing reached");
        focus.Stop(true);
        int endSeen=0;
        for(int t=6000;t<7600;t+=100){
            frame=focus.Step("kuroneko",t,true,false,true,true);
            if(frame>=FocusCompanionCue.ExitFirst)endSeen|=1<<(frame-FocusCompanionCue.ExitFirst);
        }
        Check(endSeen==63,"all home closing cells");
        Check(!focus.Pending,"clean focus completion");
        Console.WriteLine(checks+" home motion checks passed");
    }
}
