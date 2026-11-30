using System;

namespace DeskMate
{
    internal enum CatBranch { Waiting, Lured, SpareSheet }
    internal sealed class KuronekoCatBeat
    {
        internal const int DwellMs=460, DepartMs=480, MaxPollGapMs=225;
        internal const int EntryEnd=1620, ArrivalEnd=EntryEnd+2580, PeekStart=ArrivalEnd+1480, DecisionEnd=PeekStart+4120;
        static readonly int[] Entry={230,240,240,220,290,400};
        static readonly int[] AfterSleep={550,450,520,490,550,480};
        static readonly int[] Exit={205,260,290,280,280,430};
        static readonly int[] Arrival={480,310,530,320,490,450};
        static readonly int[] Settle={250,330,900};
        static readonly int[] Doze={910,490,1200,600,920};
        static readonly int[] Lure={195,420,410,470,690,1120};
        static readonly int[] Spare={270,620,470,600,630,2450};
        long since=-1, last=-1, dwell=-1, armed=-1, ending=-1;
        bool pointerOutside;
        internal bool Active { get { return since>=0; } }
        internal CatBranch Branch { get; private set; }
        internal void Start(long now)
        {
            since=last=now;dwell=armed=ending=-1;
            pointerOutside=false;Branch=CatBranch.Waiting;
        }
        internal void Cancel(){since=last=dwell=armed=ending=-1;pointerOutside=false;Branch=CatBranch.Waiting;}
        // Zones 0=outside, 1=beside kitten, 2=further right on the same line.
        // Nothing clicks or captures the pointer. Enter, pause, then lead it out.
        internal int Step(long now,bool available,int zone)
        {
            if(!Active || !available || now<last){Cancel();return -1;}
            if(now-last>MaxPollGapMs){dwell=armed=-1;pointerOutside=false;}
            last=now;
            long elapsed=now-since;
            if(elapsed<EntryEnd)return 24+At(elapsed,Entry);
            if(elapsed<ArrivalEnd)return At(elapsed-EntryEnd,Arrival);
            if(elapsed<PeekStart)return 6+At(elapsed-ArrivalEnd,Settle);
            if(Branch==CatBranch.Waiting)
            {
                if(elapsed>=DecisionEnd){Branch=CatBranch.SpareSheet;ending=now;}
                else
                {
                    if(armed>=0 && now-armed>DepartMs){armed=dwell=-1;pointerOutside=false;}
                    if(zone==0){pointerOutside=true;dwell=armed=-1;}
                    else if(zone==1 && pointerOutside)
                    {
                        if(dwell<0)dwell=now;
                        if(armed<0 && now-dwell>=DwellMs)armed=now;
                    }
                    else if(zone==2 && armed>=0){Branch=CatBranch.Lured;ending=now;}
                    else {dwell=armed=-1;}
                }
            }
            if(Branch==CatBranch.Waiting)
            {
                int pose=At(elapsed-PeekStart,Doze);
                return 9+(pose==3?1:pose==4?2:pose);
            }
            bool lure=Branch==CatBranch.Lured;
            long t=now-ending;
            int[] main=lure?Lure:Spare;
            int frame=At(t,main);
            if(frame>=0)return (lure?12:18)+frame;
            t-=Duration(main);
            if(!lure)
            {
                frame=At(t,AfterSleep);
                if(frame>=0)return 36+frame;
                t-=Duration(AfterSleep);
            }
            for(int i=0;i<2;i++)t+=Exit[i];
            if(!lure)t+=Exit[2];
            frame=At(t,Exit);
            if(frame>=0)return 30+frame;
            Cancel();return -1;
        }
        static int Duration(int[] holds){int sum=0;foreach(int h in holds)sum+=h;return sum;}
        static int At(long t,int[] hold)
        {
            for(int i=0;i<hold.Length;i++){if(t<hold[i])return i;t-=hold[i];}
            return -1;
        }
    }
}
