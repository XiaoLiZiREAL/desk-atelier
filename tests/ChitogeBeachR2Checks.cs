using System;
using DeskMate;
static class ChitogeBeachR2Checks
{
    static int n;
    static void Check(bool value,string name) { if(!value)throw new Exception(name);n++; }
    static int Main()
    {
        const string open=ChitogeWardrobe.OpenArt,covered=ChitogeWardrobe.CoveredArt;
        Check(ChitogeWardrobe.ArtId("chitoge","beach",false,true)==open,"Open wardrobe");
        Check(ChitogeWardrobe.ArtId("chitoge","beach",true,true)==covered,"Covered wardrobe");
        Check(ChitogeWardrobe.ArtId("chitoge","uniform",false,true)=="chitoge","Registry uniform");
        Check(!ChitogeWardrobe.Complete(new[]{"art.chitoge.png","art."+open+".png"}),"Partial art not full outfit");
        var movie=new MovieBeat();
        Check(MovieBeat.Supports(open),"Beach movie");
        movie.Start(100,open);
        Check(movie.Step(100,MovieSignal.Playing)==0,"Movie starts standing");
        Check(movie.Step(1770,MovieSignal.Playing)==6,"Movie enters sitting");
        Check(movie.Step(1900,MovieSignal.Paused)==6,"Short pause stays seated");
        Check(movie.Step(3700,MovieSignal.Buffering)==15,"Buffering holds seated");
        Check(movie.Step(4100,MovieSignal.Playing)==16,"Movie resumes with bridge");
        Check(movie.Step(5000,MovieSignal.Ended)==18,"Movie exit starts from sitting");
        Check(movie.Step(6900,MovieSignal.Ended)==-1,"Movie exit completes");
        Check(!MoviePlacement.DefaultFacesLeft(open),"Right-acting originals");
        Check(TypingRhythm.AssetFor(open)==open+"-typing.png","Typing sheet is same costume");
        var typing=new TypingRhythm();
        Check(typing.Pulse(0) && typing.Frame(0)==1 && typing.Frame(80)==2,"Key press, left contact");
        Check(typing.Pulse(180) && typing.Frame(180)==3 && typing.Frame(260)==4,"Key press, right contact");
        Check(typing.Frame(1479)==5 && typing.Frame(1480)==-1,"Typing quiet fade");
        var focus=new FocusCompanionCue();
        Check(FocusCompanionCue.Supports(open),"Focus supported");
        focus.Start(11);Check(focus.Step(open,10,true,false,true,true)>=FocusCompanionCue.BridgeFirst,"Focus begins with entry");
        Check(!BedtimeTimeline.IsNight(new DateTime(2026,12,3,20,59,59)) && BedtimeTimeline.IsNight(new DateTime(2026,12,3,21,0,0)),"Unchanged 21:00");
        var bed=new BedtimeTimeline(500);
        bed.Begin(10,new[]{100,100},16,235,new[]{100,100});
        bed.Advance(210);Check(bed.Current==BedtimeTimeline.Phase.Sleep,"Rest reaches sleep loop");
        bed.RequestWake(311);bed.Advance(311);Check(bed.Current==BedtimeTimeline.Phase.Wake,"Wake exits sleep on request");
        var timeline=WindowPerchMotion.SceneDuration(open);
        Check(WindowPerchMotion.PoseCount(open,PerchMode.Scene)==8 && timeline>2600,"Peek sequence uses eight authored frames");
        Check(WindowPerchMotion.DesktopFrameAt(timeline-1,open)==7 && WindowPerchMotion.DesktopFrameAt(timeline,open)==-1,"Peek clears cleanly");
        var seat=new WindowSeatRoutine(open,51,0,false,true,false);
        for(var now=0;now<90000;now+=51) {
            var p=seat.At(now,false,false);
            if(p.Frame<0 || p.Frame>=(p.Swing?4:6))throw new Exception("Seat frame outside its actual sheet");
        }
        Check(true,"Seat and swing remain in bounds");
        var launch=PaperPlaneAct.For(open);
        Check(launch.Asset==open+"-paper-plane.png","Paper airplane outfit sheet");
        Console.WriteLine(n+" Chitoge beach sequence checks passed");
        return 0;
    }
}
