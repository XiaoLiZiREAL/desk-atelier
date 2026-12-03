using System;
using DeskMate;
static class ChitogeBeachWindowChecks
{
    static int n;
    static void Check(bool yes,string label) { if(!yes)throw new Exception(label);n++; }
    static int Main()
    {
        const string role=ChitogeWardrobe.OpenArt;
        for(int dir=0;dir<16;dir++)
        {
            double at=dir*Math.PI/8;
            Check(BeachWindowMotion.GazeSector(Math.Sin(at)*80,-Math.Cos(at)*80,-1)==dir,"gaze sector center "+dir);
        }
        Check(Math.Abs(BeachWindowMotion.EyeX(role)*192-98)<.01 && Math.Abs(BeachWindowMotion.EyeY(role)*208-62)<.01,
            "open wardrobe looks from its own iris position");
        Check(Math.Abs(BeachWindowMotion.EyeX(ChitogeWardrobe.CoveredArt)*192-105)<.01 &&
            Math.Abs(BeachWindowMotion.EyeY(ChitogeWardrobe.CoveredArt)*208-59)<.01,"covered wardrobe has a separately calibrated eye");
        Check(BeachWindowMotion.GazeSector(0,0,2)==-1,"ignore dead center");
        double onEdge=.56*Math.PI/8;
        Check(BeachWindowMotion.GazeSector(Math.Sin(onEdge)*80,-Math.Cos(onEdge)*80,0)==0,"hysteresis on first boundary");
        Check(BeachWindowMotion.GazeSector(Math.Sin(onEdge)*-80,-Math.Cos(onEdge)*80,0)==0,"hysteresis wraps upward");
        var both=new bool[BeachWindowMotion.LoungeCount];int cycles=0;
        for(int seed=0;seed<13;seed++)
        {
            var routine=new WindowSeatRoutine(role,seed,0,true,true);
            for(int ms=0;ms<200000;ms+=55)
            {
                var frame=routine.At(ms,false,false);
                if(frame.Lounge)
                {
                    if(frame.Frame<0 || frame.Frame>=both.Length)throw new Exception("Rest out of bounds");
                    both[frame.Frame]=true;
                    cycles++;
                }
            }
            var post=routine.At(240000,true,true);
            Check(!post.Lounge,"quiet/desktop resume clears lingering lounge");
        }
        Check(cycles>0 && both[0] && both[9] && both[10] && both[17],"Side rest and old stretching remain reachable");
        Check(BeachWindowMotion.RestAt(7,0)<0,"unsupported prone is not substituted");
        foreach(int kind in new[]{6,8}){
            Check(BeachWindowMotion.RestAt(kind,-1)<0,"not started");
            Check(BeachWindowMotion.RestAt(kind,30000)<0,"rest ends");
        }
        Check(WindowHideMotion.Role(role) && WindowHideMotion.Roster(role),"open beach uses real host window");
        Check(WindowHideMotion.Role(ChitogeWardrobe.CoveredArt),"covered variant shares native window choreography");
        var ready=new bool[48];for(int page=0;page<3;page++)for(int cel=0;cel<12;cel++)ready[WindowHideMotion.RosterIndex(page,cel)]=true;
        int clicks=0;
        double before=0;
        for(int i=0;i<WindowHideMotion.SearchDuration;i+=10){
            var f=WindowHideMotion.Search(i,role);
            if(!ready[f.Frame] || f.Progress<0 || f.Progress>1)throw new Exception("peek frame or progress");
            if(f.Click)clicks++;
            if(f.Progress>before)before=f.Progress;
        }
        Check(clicks>0 && before>.9,"late peel is reachable and clickable");
        var travel=new HideTravel(170,150,role);
        for(int ms=0;ms<travel.Entry;ms+=10)if(!ready[WindowHideMotion.Approach(ms,travel).Frame])throw new Exception("missing approach cel");
        for(int ms=0;ms<WindowHideMotion.RevealHold(true,role);ms+=10)if(!ready[WindowHideMotion.Exit(ms,true,role).Frame])throw new Exception("missing reveal cel");
        Check(true,"native hide approaches, peeks and exits");
        Console.WriteLine(n+" window behavior checks passed");
        return 0;
    }
}
