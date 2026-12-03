using System;
using DeskMate;
static class BeachBasketChecks
{
    static int count;
    static void Need(bool yes,string label){if(!yes)throw new Exception(label);count++;}
    static int Main()
    {
        var m=new BeachBasketClock();
        m.Reset(0);
        Need(m.Pose(0,true,false,3000)==-1 && m.Pose(1699,true,false,3000)==-1,"no instant animation");
        Need(m.Pose(1700,true,false,3000)==0 && m.Showing,"first offer after short rest");
        Need(m.Pose(3800,true,false,3000)==1,"small pose settles beside basket");
        Need(m.Pose(8500,true,false,3000)==0 && m.Showing,"initial pose returns");
        Need(m.Pose(12000,false,true,3000)==0 && m.Showing,"hold during a captured click");
        m.Consumed(12000,3000);
        Need(!m.Showing && m.Pose(42999,true,false,3000)==-1,"never repeat right away");
        Need(m.Pose(43000,false,false,3000)==-1,"busy state doesn't offer");
        Need(m.Pose(53000,true,false,3000)==0,"overdue offer waits for idle");
        Need(m.Pose(53100,false,false,3000)==-1 && !m.Showing,"cancel immediately for an active mode");
        Need(m.Pose(54800,true,false,3000)==0,"offered again after active mode");
        Need(m.Pose(64300,true,false,3000)==-1 && !m.Showing,"offer expires without involuntary switching");
        Need(BeachBasketClock.Hit(132,147,true) && !BeachBasketClock.Hit(95,144,true) &&
            !BeachBasketClock.Hit(133,116,true) && BeachBasketClock.Hit(256,222,false),"basket hit only, in both layouts");
        Console.WriteLine(count+" basket timing and hotspot checks passed");return 0;
    }
}
