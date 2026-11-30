using System;
using DeskMate;
internal static class WindowHideReleaseChecks
{
    static int checks;
    static void Need(bool value,string why){if(!value)throw new InvalidOperationException(why);checks++;}
    static void Main(){
        Need(!WindowHideMotion.Role("kuroneko-home") && !WindowHideMotion.Role("steve"),"no duplicate home hide, no Steve");
        string[] roles={"kuroneko","hitori","rem","kurisu","mutsumi","mutsumi-stage"};
        foreach(var role in roles) {
            Need(WindowHideMotion.Role(role),"role supported");
            bool[] ready=new bool[48];bool[] used=new bool[48];int clicks=0;
            int pages=WindowHideMotion.Roster(role)?3:4;
            for(int p=0;p<pages;p++)for(int t=0;t<12;t++){
                int j=pages==3?WindowHideMotion.RosterIndex(p,t):p*12+t;
                Need(j>=0&&j<48&&!ready[j],"unique asset index");ready[j]=true;
            }
            var travel=new HideTravel(195,152,role);
            for(int ms=0;ms<WindowHideMotion.SearchDuration;ms+=5){
                var f=WindowHideMotion.Search(ms,role);
                Need(f.Frame>=0 && f.Frame<48 && ready[f.Frame],"search points to a loaded cel");
                if(f.Click)clicks++;
            }
            Need(clicks>0,"late reveal can be clicked");
            for(int ms=0;ms<travel.Entry;ms+=11){
                var f=WindowHideMotion.Approach(ms,travel);Need(f.Frame>=0&&f.Frame<48&&ready[f.Frame],"entry frame");
            }
            foreach(bool found in new[]{false,true}){
                for(int ms=0;ms<WindowHideMotion.RevealHold(found,role);ms+=11){
                    var f=WindowHideMotion.Exit(ms,found,role);Need(f.Frame>=0&&f.Frame<48&&ready[f.Frame],"return posture");
                }
            }
        }
        Console.WriteLine(checks+" window hide release timeline checks passed");
    }
}
