using System;
using DeskMate;

public static class TypingRhythmChecks
{
    static int count;
    static void Check(bool condition) { count++; if (!condition) throw new Exception("Failed check " + count); }
    public static int Main()
    {
        foreach(var role in new[]{"kuroneko","kuroneko-home","kurisu","rem","hitori","mutsumi","mutsumi-stage","steve"})
            Check(TypingRhythm.AssetFor(role)==role+"-typing.png");
        Check(TypingRhythm.AssetFor("external") == null && TypingRhythm.AssetFor(null) == null);
        var rhythm=new TypingRhythm();
        Check(rhythm.Frame(0)==-1);
        Check(rhythm.Pulse(1000) && rhythm.Frame(1000)==1);
        Check(rhythm.Frame(1079)==1 && rhythm.Frame(1080)==2);
        Check(rhythm.Frame(1150)==0 && rhythm.Frame(1370)==5);
        Check(rhythm.Frame(2299)==5 && rhythm.Frame(2300)==-1);
        Check(rhythm.Pulse(2400) && rhythm.Frame(2400)==1);
        Check(!rhythm.Pulse(2444) && rhythm.Frame(2444)==1);
        Check(rhythm.Pulse(2445) && rhythm.Frame(2445)==3);
        Check(rhythm.Pulse(2490) && rhythm.Frame(2490)==1);
        Check(rhythm.Frame(3790)==-1);
        rhythm.Reset();
        Check(rhythm.Frame(2491)==-1 && rhythm.Pulse(2492) && rhythm.Frame(2492)==1);
        Check(rhythm.Frame(5)==-1 && rhythm.Pulse(5) && rhythm.Frame(5)==1);
        Console.WriteLine("{0} typing rhythm checks passed",count);
        return 0;
    }
}
