using System;
using DeskMate;
internal static class BedtimeTimelineChecks
{
    static int checks;
    static void Need(bool value,string description)
    {
        if(!value)throw new Exception(description);
        checks++;
    }
    static int Main()
    {
        var t=new BedtimeTimeline(500);
        var start=new[]{100,300,200}; var end=new[]{150,100};
        t.Begin(1000,start,4,90,end);
        start[0]=10000;end[0]=10000;
        Need(t.Current==BedtimeTimeline.Phase.Entry && t.Frame==0,"entry starts");
        t.Advance(1099);Need(t.Frame==0,"first hold");
        t.Advance(1100);Need(t.Frame==1,"natural frame advance");
        t.Advance(1400);Need(t.Frame==2,"variable frame hold");
        t.Advance(1599);Need(t.Current==BedtimeTimeline.Phase.Entry,"no early cut");
        t.Advance(1600);Need(t.Current==BedtimeTimeline.Phase.Sleep && t.Frame==0,"enter sleep");
        t.Advance(1781);Need(t.Frame==2,"breathing advances");
        t.Advance(1960);Need(t.Frame==0,"breathing loops");
        t.Advance(2100);Need(t.Current==BedtimeTimeline.Phase.Wake && t.Frame==0,"nap ends");
        t.Advance(2250);Need(t.Current==BedtimeTimeline.Phase.Wake && t.Frame==1,"wake separately plays");
        t.Advance(2350);Need(t.Current==BedtimeTimeline.Phase.Idle,"returns idle");
        t.Begin(2400,new[]{100},2,100,new[]{120});
        t.RequestWake(2401);Need(t.Current==BedtimeTimeline.Phase.Entry,"early click does not cut entry");
        t.Advance(2500);Need(t.Current==BedtimeTimeline.Phase.Wake,"early click queues wake");
        t.Cancel();Need(t.Current==BedtimeTimeline.Phase.Idle,"can tear scene down");
        t.Begin(2600,new[]{100},2,100,new[]{120});
        t.Advance(2700);t.RequestWake(2720);
        Need(t.Current==BedtimeTimeline.Phase.Wake,"sleep click wakes");
        var date=new DateTime(2026,12,1);
        Need(!BedtimeTimeline.IsNight(date.AddHours(20).AddMinutes(59)),"night not early");
        Need(BedtimeTimeline.IsNight(date.AddHours(21)),"night starts 21:00");
        Need(BedtimeTimeline.IsNight(date.AddHours(7).AddMinutes(29)),"before wake time");
        Need(!BedtimeTimeline.IsNight(date.AddHours(7).AddMinutes(30)),"night ends 07:30");
        Need(BedtimeTimeline.NightOf(date.AddHours(1))==date.AddDays(-1),"same night across midnight");
        foreach(string role in new[]{"kuroneko","steve","mutsumi","kurisu","hitori","rem"}) {
            var startNight=date.AddHours(21);
            var gate=startNight.AddMinutes(BedtimeTimeline.NightDelayMinutes(startNight,role));
            Need(gate>startNight,"not forced at 21:00");
            Need(!BedtimeTimeline.CanAutoSleep(startNight.AddSeconds(-1),role,9999999),"no bedtime before 21:00");
            Need(!BedtimeTimeline.CanAutoSleep(gate.AddMilliseconds(-1),role,120000),"independent delay respected");
            Need(!BedtimeTimeline.CanAutoSleep(gate,role,119999),"recent input prevents automatic event");
            Need(BedtimeTimeline.CanAutoSleep(gate,role,120000),"eligible after idle and night choice");
            Need(BedtimeTimeline.CanAutoSleep(date.AddDays(1).AddHours(1),role,120000),"delay remains satisfied after midnight");
            Need(!BedtimeTimeline.CanAutoSleep(date.AddDays(1).AddHours(7.5),role,120000),"no automatic sleep at morning boundary");
        }
        Need(!BedtimeTimeline.CanAutoSleep(date.AddHours(23),null,120000),"unsupported character does not auto start");
        try {t.Begin(0,new[]{0},1,50,new[]{200});throw new Exception("bad timing accepted");}
        catch(ArgumentException){checks++;}
        Console.WriteLine("PASS "+checks+" bedtime logic checks");
        return 0;
    }
}
