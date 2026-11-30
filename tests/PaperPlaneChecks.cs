using System;
using DeskMate;

internal static class PaperPlaneChecks
{
    static int checkedCount;
    static void Check(bool yes,string scenario){checkedCount++;if(!yes)throw new Exception(scenario);}
    static readonly PlanePoint Hands=new PlanePoint(40,65), Feet=new PlanePoint(72,145);
    static readonly PlaneBounds Bounds=new PlaneBounds(-500,-200,500,280);
    static PaperPlaneFlight Play(PlanePoint start,PlanePoint speed,bool catchable=true,double tick=.016)
    {
        var f=new PaperPlaneFlight(start,speed,Bounds,Hands,Feet,1,catchable);
        for(int i=0;i<1000 && f.Outcome==PlaneOutcome.Flying;i++)f.Step(tick);
        return f;
    }
    public static int Main()
    {
        var weak=Play(new PlanePoint(66,108),new PlanePoint(18,0));
        Check(weak.Outcome==PlaneOutcome.Feet,"A short and low throw lands near the feet.");
        var exact=Play(new PlanePoint(-85,65),new PlanePoint(650,-27));
        Check(exact.Outcome==PlaneOutcome.Caught,"A well-aimed throw is caught.");
        Check((exact.Position-Hands).Length==0,"A caught prop transfers to the hand anchor.");
        var miss=Play(new PlanePoint(-85,-108),new PlanePoint(890,-80));
        Check(miss.Outcome==PlaneOutcome.Miss,"An overshoot does not get magnetized to the hand.");
        var opposite=Play(new PlanePoint(162,65),new PlanePoint(-650,-27));
        Check(opposite.Outcome==PlaneOutcome.Caught,"Intersection also works from the opposite side.");
        var denser=Play(new PlanePoint(-85,65),new PlanePoint(650,-27),true,.008);
        var thin=Play(new PlanePoint(-85,65),new PlanePoint(900,-24),true,.115);
        Check(denser.Outcome==exact.Outcome&&thin.Outcome==exact.Outcome,"Substeps prevent passing through hands under uneven timer cadence.");
        Check(Play(Hands,new PlanePoint(-210,-65),false).Outcome!=PlaneOutcome.Caught,"The return is never self-caught.");
        var back=Play(Hands,PaperPlaneFlight.ReturnVelocity(Hands,new PlanePoint(-91,87)),false);
        Check(back.Position.X<10 && Bounds.Contains(back.Position),"Return travels to the thrower's side and remains recoverable.");
        Check(PaperPlaneFlight.Cel(PaperPlaneFlight.CatchOffset)==3,"Hand-off begins on the first painted cel holding a plane.");
        Check(PaperPlaneFlight.Cel(2889)==PaperPlaneFlight.ReleaseFrame-1,"Prop stays attached through the wind-up.");
        Check(PaperPlaneFlight.Cel(2890)==PaperPlaneFlight.ReleaseFrame,"Free-flight starts on the first empty-hand follow-through.");
        Check(PaperPlaneFlight.Cel(3490)==-1,"Acting returns to idle.");
        Check(PaperPlaneFlight.FrameStart(4)-PaperPlaneFlight.FrameStart(3)>=150,"Catch recoil reads at desktop size.");
        Check(PaperPlaneFlight.FrameStart(9)-PaperPlaneFlight.FrameStart(6)>=850,"Three distinct repair cels have a readable beat.");
        Check(PaperPlaneFlight.FrameStart(10)-PaperPlaneFlight.FrameStart(9)>=450,"The sideways peek is visible.");
        Check(PaperPlaneFlight.FrameStart(13)-PaperPlaneFlight.FrameStart(12)<=150,"The actual throw stays quick.");
        Check(PaperPlaneFlight.Flick(new PlanePoint(200,0),new PlanePoint(0,0),.001).Length<=1050,"Hitch does not create unlimited launch speed.");
        var stop=Play(new PlanePoint(-150,100),new PlanePoint(0,0));var p=stop.Position;stop.Step(.11);
        Check((p-stop.Position).Length==0,"A landed plane stays put for a replay.");
        var safe=Play(new PlanePoint(-499,-199),new PlanePoint(-400,-320));
        Check(safe.Outcome==PlaneOutcome.Miss&&Bounds.Contains(safe.Position),"Screen-edge miss remains inside the playable area.");
        Check(PaperPlaneAct.For("steve")==null&&PaperPlaneAct.For("custom-unrelated")==null&&PaperPlaneAct.For(null)==null,"Excluded, custom and unloaded characters get no paper plane.");
        foreach(var id in new[]{"kuroneko","rem","kurisu","hitori","mutsumi","mutsumi-stage"})
        {
            var act=PaperPlaneAct.For(id);
            Check(act!=null&&act.Asset==id+"-paper-plane.png","The outfit selects its own asset.");
            Check(act.Cel(act.CatchOffset)==3,"Catch starts on first held-plane cel.");
            int release=act.FrameStart(PaperPlaneFlight.ReleaseFrame);
            Check(act.Cel(release-1)==11&&act.Cel(release)==12,"Plane leaves exactly on the release cel.");
            Check(release-act.CatchOffset>=2250&&release-act.CatchOffset<=3100,"The post-catch action is readable, not just a flash.");
            Check(act.Cel(act.FrameStart(15)-1)==14&&act.Cel(act.FrameStart(15))==-1,"Recovery completes before returning to idle.");
            Check(act.FrameStart(13)-release<=150,"Hold anticipation, not the throw.");
            Check(act.Cel(-1)==-1,"A negative time does not advance acting.");
            foreach(bool mirror in new[]{false,true})
            foreach(double width in new[]{91.2,152,304})
            {
                double height=width*208/192;
                var hand=act.Hands.ForSprite(width,height,mirror);var foot=act.Feet.ForSprite(width,height,mirror);var launch=act.Launch.ForSprite(width,height,mirror);
                Check(hand.X>0&&hand.X<width&&hand.Y>0&&hand.Y<foot.Y&&launch.X>0&&launch.X<width&&launch.Y>0&&launch.Y<foot.Y,"Anchors stay inside the sprite on both sides and all scales.");
                int direction=mirror?-1:1;
                var bounds=new PlaneBounds(-640,-300,width+640,height+380);
                var incoming=new PaperPlaneFlight(hand+new PlanePoint(-100*direction,2),new PlanePoint(650*direction,-18),bounds,hand,foot,width/152,true);
                for(int i=0;i<500&&incoming.Outcome==PlaneOutcome.Flying;i++)incoming.Step(.023);
                Check(incoming.Outcome==PlaneOutcome.Caught,"Each role catches from both directions at every scale.");
                var outgoing=new PaperPlaneFlight(launch,PaperPlaneFlight.ReturnVelocity(launch,hand+new PlanePoint(-125*direction,20)),bounds,hand,foot,width/152,false);
                for(int i=0;i<500&&outgoing.Outcome==PlaneOutcome.Flying;i++)outgoing.Step(.029);
                Check(outgoing.Outcome!=PlaneOutcome.Flying&&outgoing.Outcome!=PlaneOutcome.Caught&&bounds.Contains(outgoing.Position),"Returned plane lands within screen without self-catching.");
            }
        }
        var random=new Random(20261130);
        int catches=0,misses=0,feet=0;
        for(int i=0;i<1600;i++)
        {
            var start=new PlanePoint(-150+random.NextDouble()*280,12+random.NextDouble()*115);
            var speed=new PlanePoint(-800+random.NextDouble()*1600,-250+random.NextDouble()*450);
            var f=Play(start,speed,true,.006+random.NextDouble()*.1);
            Check(f.Outcome!=PlaneOutcome.Flying && Bounds.Contains(f.Position),"Every randomized release terminates in bounds.");
            if(f.Outcome==PlaneOutcome.Caught)catches++;
            if(f.Outcome==PlaneOutcome.Miss)misses++;
            if(f.Outcome==PlaneOutcome.Feet)feet++;
        }
        Check(catches>0&&misses>0&&feet>0,"All three outcomes are reachable.");
        Console.WriteLine("{0} plane checks passed ({1} catches, {2} near lands, {3} misses in random coverage)",checkedCount,catches,feet,misses);
        return 0;
    }
}
