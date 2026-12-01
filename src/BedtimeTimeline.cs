using System;

namespace DeskMate
{
    // Independent of WPF so that the timing can be verified without a desktop.
    internal sealed class BedtimeTimeline
    {
        public enum Phase { Idle, Entry, Sleep, Wake }
        public Phase Current { get; private set; }
        public int Frame { get; private set; }
        long origin, wakeAt;
        int[] entry, wake;
        int sleepSize, sleepTick;
        readonly long horizon;

        // Times are monotonic milliseconds. Frame holds can vary without duplicating frame data.
        public BedtimeTimeline(long napLimitMs) { horizon = Math.Max(0, napLimitMs); }
        public void Begin(long now, int[] entryMs, int sleepFrames, int sleepFrameMs, int[] wakeMs)
        {
            if (entryMs == null || entryMs.Length == 0 || wakeMs == null || wakeMs.Length == 0 ||
                Array.Exists(entryMs, ms => ms <= 0) || Array.Exists(wakeMs, ms => ms <= 0) ||
                sleepFrames <= 0 || sleepFrameMs <= 0) throw new ArgumentException("Invalid bedtime frame timing.");
            entry = (int[])entryMs.Clone(); wake = (int[])wakeMs.Clone();
            sleepSize=sleepFrames; sleepTick=sleepFrameMs; wakeAt=0;
            origin=now; Current=Phase.Entry; Frame=0;
        }
        public void RequestWake(long now)
        {
            if (Current==Phase.Entry) { if (wakeAt==0) wakeAt=1; return; }
            if (Current!=Phase.Sleep) return;
            origin=now; Current=Phase.Wake; Frame=0;
        }
        public void Cancel()
        {
            Current=Phase.Idle; Frame=0; entry=wake=null; wakeAt=0;
        }
        public void Advance(long now)
        {
            long t=Math.Max(0, now-origin);
            if(Current==Phase.Entry)
            {
                for(int i=0;i<entry.Length;i++) {
                    if(t<entry[i]){Frame=i;return;}
                    t-=entry[i];
                }
                Current=Phase.Sleep; Frame=0; origin=now;
                if(wakeAt!=0)RequestWake(now);
            }
            else if(Current==Phase.Sleep)
            {
                if(horizon>0 && t>=horizon){RequestWake(now); return;}
                Frame=(int)((t/sleepTick)%sleepSize);
            }
            else if(Current==Phase.Wake)
            {
                for(int i=0;i<wake.Length;i++) {
                    if(t<wake[i]){Frame=i;return;}
                    t-=wake[i];
                }
                Cancel();
            }
        }
        public static bool IsNight(DateTime local) {
            var clock=local.TimeOfDay; return clock>=new TimeSpan(21,0,0) || clock<new TimeSpan(7,30,0);
        }
        // Stable per-character choice for the night. No reroll at every UI tick
        // and no dependence on network, keyboard contents or chat.
        internal static int NightDelayMinutes(DateTime local,string role) {
            uint hash=2166136261u;
            string key=NightOf(local).ToString("yyyyMMdd",System.Globalization.CultureInfo.InvariantCulture)+":"+role;
            unchecked { foreach(char c in key) hash=(hash^c)*16777619u; }
            int baseDelay=role=="kurisu"?14:role=="hitori"?10:role=="rem"?3:role=="steve"?2:7;
            return baseDelay+(int)(hash%22u);
        }
        internal static bool CanAutoSleep(DateTime local,string role,long idleMilliseconds) {
            return !String.IsNullOrEmpty(role) && IsNight(local) && idleMilliseconds>=120000L &&
                local>=NightOf(local).AddHours(21).AddMinutes(NightDelayMinutes(local,role));
        }
        public static DateTime NightOf(DateTime local) {
            return local.Hour<12 ? local.Date.AddDays(-1):local.Date;
        }
    }
}
