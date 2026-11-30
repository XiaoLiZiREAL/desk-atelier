using System;
using DeskMate;

static class KuronekoCatBeatChecks
{
    static int checks;
    static void Assert(bool ok){checks++;if(!ok)throw new Exception("check "+checks);}
    static void Play(KuronekoCatBeat b,long begin,int interval,bool lure)
    {
        b.Start(begin);
        bool end=false, branch=false;
        for(int t=0;t<=22500;t+=interval)
        {
            int zone=lure && t>=KuronekoCatBeat.PeekStart+440 && t<KuronekoCatBeat.PeekStart+1090?1:lure && t>=KuronekoCatBeat.PeekStart+1090 && t<KuronekoCatBeat.PeekStart+1350?2:0;
            int index=b.Step(begin+t,true,zone);
            if(index<0){end=true;break;}
            Assert(index<42);
            if(t<KuronekoCatBeat.PeekStart)Assert(b.Branch==CatBranch.Waiting);
            if(b.Branch!=CatBranch.Waiting)
            {
                branch=true;
                Assert(b.Branch==(lure?CatBranch.Lured:CatBranch.SpareSheet));
                Assert(lure?(index>=12 && index<18 || index>=30 && index<36):(index>=18 && index<24 || index>=33));
            }
        }
        Assert(branch && end && !b.Active);
    }
    static void Main(string[] args)
    {
        var b=new KuronekoCatBeat();
        if(args.Length>0)
        {
            bool lure=args[0]=="lure";
            b.Start(0);int last=-1,since=0;
            for(int t=0;t<=23000;t+=10)
            {
                int dt=t-KuronekoCatBeat.PeekStart;
                int zone=lure && dt>=450 && dt<1120?1:lure && dt>=1120 && dt<1300?2:0;
                int frame=b.Step(t,true,zone);
                if(frame!=last){if(last>=0)Console.WriteLine(last+","+since+","+(t-since));since=t;last=frame;}
                if(frame<0)break;
            }
            return;
        }
        for(int step=8;step<=90;step++){Play(b,10000,step,true);Play(b,10000,step,false);}
        for(int type=0;type<4;type++)
        {
            b.Start(0);
            for(int t=0;t<KuronekoCatBeat.DecisionEnd-100;t+=40)
            {
                int z=type==0?1:type==1?(t%480<60?1:2):type==2?2:(t%720<120?0:1);
                if(type==3 && t==4800)continue;
                Assert(b.Step(t,true,z)>=0 && b.Branch==CatBranch.Waiting);
            }
            Assert(b.Step(KuronekoCatBeat.DecisionEnd-1,true,2)>=0 && b.Branch==CatBranch.Waiting);
            Assert(b.Step(KuronekoCatBeat.DecisionEnd,true,2)==18 && b.Branch==CatBranch.SpareSheet);
        }
        foreach(int t in new[]{0,2200,4040,4780,7100,8300})
        {
            b.Start(0);b.Step(t,true,0);
            Assert(b.Step(t+1,false,1)==-1 && !b.Active);
            Assert(b.Step(t+40,true,2)==-1);
        }
        b.Start(50);Assert(b.Step(49,true,1)==-1 && !b.Active);
        Console.WriteLine("PASS cat cameo choreography: "+checks+" assertions.");
    }
}
