using System;

namespace DeskMate
{
    internal struct PlanePoint
    {
        public readonly double X,Y;
        public PlanePoint(double x,double y){X=x;Y=y;}
        public static PlanePoint operator +(PlanePoint a,PlanePoint b){return new PlanePoint(a.X+b.X,a.Y+b.Y);}
        public static PlanePoint operator -(PlanePoint a,PlanePoint b){return new PlanePoint(a.X-b.X,a.Y-b.Y);}
        public static PlanePoint operator *(PlanePoint a,double k){return new PlanePoint(a.X*k,a.Y*k);}
        internal PlanePoint ForSprite(double w,double h,bool mirror)
        {return new PlanePoint((mirror?1-X:X)*w,Y*h);}
        public double Length {get{return Math.Sqrt(X*X+Y*Y);}}
    }
    internal struct PlaneBounds
    {
        public readonly double L,T,R,B;
        public PlaneBounds(double l,double t,double r,double b){L=l;T=t;R=r;B=b;}
        public PlanePoint Clamp(PlanePoint p){return new PlanePoint(Math.Max(L,Math.Min(R,p.X)),Math.Max(T,Math.Min(B,p.Y)));}
        public bool Contains(PlanePoint p){return p.X>=L&&p.X<=R&&p.Y>=T&&p.Y<=B;}
    }
    // The physics is shared, but each outfit has its own painted frames, plane anchors and acting pace.
    internal sealed class PaperPlaneAct
    {
        internal readonly string Asset, Near, Miss;
        internal readonly PlanePoint Hands, Launch, Feet;
        readonly int[] ms;
        PaperPlaneAct(string id,double x,double y,double lx,double ly,double floor,int[] durations,string near,string miss)
        {Asset=id+"-paper-plane.png";Hands=new PlanePoint(x,y);Launch=new PlanePoint(lx,ly);Feet=new PlanePoint(.50,floor);ms=durations;Near=near;Miss=miss;}
        internal int CatchOffset {get{return FrameStart(3);}}
        internal int FrameStart(int frame){int elapsed=0;for(int i=0;i<frame;i++)elapsed+=ms[i];return elapsed;}
        internal int Cel(long elapsed)
        {
            if(elapsed<0)return -1;
            for(int i=0;i<ms.Length;i++){if(elapsed<ms[i])return i;elapsed-=ms[i];}
            return -1;
        }
        static readonly PaperPlaneAct kuro=new PaperPlaneAct("kuroneko",.24,.33,.16,.28,.92,PaperPlaneFlight.Acting,"……差一点。再试试？","飞得挺远嘛。");
        static readonly PaperPlaneAct home=new PaperPlaneAct("kuroneko-home",.27,.28,.14,.26,.94,PaperPlaneFlight.Acting,"差一点。再来一次？","这回飞得挺远。");
        static readonly PaperPlaneAct rem=new PaperPlaneAct("rem",0.3438,0.4856,0.2240,0.5433,0.9663,
            new[]{85,85,90,170,190,230,265,280,300,410,260,280,130,245,220},"差一点呢，再来一次吧。","没关系，我等你再飞一次。");
        static readonly PaperPlaneAct kurisu=new PaperPlaneAct("kurisu",0.3646,0.4519,0.2188,0.3510,0.9663,
            new[]{75,80,85,145,185,225,275,300,310,390,190,230,100,205,220},"角度再抬一点就行。","嗯……这个飞行轨迹，值得再试一次。");
        static readonly PaperPlaneAct hitori=new PaperPlaneAct("hitori",0.3802,0.4231,0.0990,0.3942,0.9423,
            new[]{85,100,90,185,205,270,290,300,270,470,260,280,110,245,250},"吓、吓我一跳……","飞走了……还可以再来吗？");
        static readonly PaperPlaneAct mutsumi=new PaperPlaneAct("mutsumi",0.3594,0.4471,0.3021,0.3269,0.9471,
            new[]{80,90,90,175,205,260,280,330,270,420,240,250,120,250,255},"掉在这里了。","飞过去了。");
        static readonly PaperPlaneAct stage=new PaperPlaneAct("mutsumi-stage",0.4323,0.3077,0.2500,0.3029,0.9471,
            new[]{90,90,90,170,205,260,280,350,290,440,250,300,130,255,260},"还能再飞一次。","……退场了。");
        static readonly PaperPlaneAct chitoge=new PaperPlaneAct("chitoge",.34,.45,.26,.47,.942,
            new[]{85,95,105,180,210,250,195,310,360,390,230,240,125,245,230},"差一点！这回可不会漏接了。","欸？你再飞一次，我肯定接得到。");
        // Each outfit has its own sheet. Keep stable profiles for active-flight identity checks.
        PaperPlaneAct WithArt(string artId)
        {
            return new PaperPlaneAct(artId,Hands.X,Hands.Y,Launch.X,Launch.Y,Feet.Y,ms,Near,Miss);
        }
        static readonly PaperPlaneAct chitogeCovered=chitoge.WithArt(ChitogeWardrobe.CoveredArt);
        static readonly PaperPlaneAct chitogeOpen=chitoge.WithArt(ChitogeWardrobe.OpenArt);

        internal static PaperPlaneAct For(string artId)
        {
            if(artId==ChitogeWardrobe.CoveredArt)return chitogeCovered;
            if(artId==ChitogeWardrobe.OpenArt)return chitogeOpen;
            switch(ChitogeWardrobe.RoleOf(artId)){case "kuroneko":return kuro;case "kuroneko-home":return home;case "rem":return rem;case "kurisu":return kurisu;
                case "hitori":return hitori;case "mutsumi":return mutsumi;case "mutsumi-stage":return stage;case "chitoge":return chitoge;default:return null;}
        }
    }
    internal enum PlaneOutcome { Flying,Caught,Feet,Miss }
    internal sealed class PaperPlaneFlight
    {
        const double Gravity=255, Resistance=.31, MaxSpeed=1050;
        internal PlanePoint Position,Velocity;
        internal PlaneOutcome Outcome;
        internal double Elapsed;
        readonly PlaneBounds bounds;
        readonly PlanePoint hands,feet;
        readonly bool allowCatch;
        readonly double handRadius;
        readonly double floor;
        // Let the recoil, visible two-hand repair, and glance read independently.
        // The launch is still sharp; only the anticipation and recovery breathe.
        internal static readonly int[] Acting={80,85,75,160,210,260,270,340,330,480,240,360,120,270,210};
        internal const int ReleaseFrame=12, CatchOffset=240;
        internal static int FrameStart(int frame){int elapsed=0;for(int i=0;i<frame;i++)elapsed+=Acting[i];return elapsed;}
        public PaperPlaneFlight(PlanePoint p,PlanePoint v,PlaneBounds b,PlanePoint hands,PlanePoint feet,double size,bool catchable)
        {
            Position=b.Clamp(p); Velocity=Limit(v,MaxSpeed); bounds=b;this.hands=hands;this.feet=feet;
            handRadius=Math.Max(15,24*size);allowCatch=catchable;
            floor=Math.Max(Position.Y+1,Math.Min(bounds.B,feet.Y-3));
        }
        internal static PlanePoint Limit(PlanePoint p,double max){double length=p.Length;return length>max?p*(max/length):p;}
        internal static PlanePoint Flick(PlanePoint current,PlanePoint start,double seconds)
        {return Limit((current-start)*(1/Math.Max(.045,seconds)),MaxSpeed);}
        internal static PlanePoint ReturnVelocity(PlanePoint p,PlanePoint destination)
        {
            const double duration=.64;
            var d=destination-p;
            return Limit(new PlanePoint(d.X/duration, d.Y/duration-Gravity*duration*.5),650);
        }
        internal static int Cel(long elapsed)
        {
            for(int i=0;i<Acting.Length;i++){ if(elapsed<Acting[i])return i; elapsed-=Acting[i]; }
            return -1;
        }
        internal void Step(double elapsed)
        {
            if(Outcome!=PlaneOutcome.Flying||elapsed<=0||double.IsNaN(elapsed))return;
            for(double remaining=Math.Min(.12,elapsed); remaining>0.000001 && Outcome==PlaneOutcome.Flying;)
            {
                double t=Math.Min(1.0/120,remaining);remaining-=t;Elapsed+=t;
                var a=Position;
                Velocity=new PlanePoint(Velocity.X*Math.Exp(-Resistance*t),Velocity.Y+Gravity*t);
                var b=a+Velocity*t; Position=b;
                if(allowCatch && Elapsed>=.018 && DiskDistance(a,b,hands)<=handRadius)
                {Position=hands;Outcome=PlaneOutcome.Caught;return;}
                if(b.Y>=floor && Velocity.Y>=0)
                {
                    Position=bounds.Clamp(new PlanePoint(b.X,Math.Min(floor,bounds.B)));
                    Outcome=Math.Abs(Position.X-feet.X)<=50 ? PlaneOutcome.Feet:PlaneOutcome.Miss;
                }
                else if(!bounds.Contains(b)||Elapsed>=3.0){Position=bounds.Clamp(b);Outcome=PlaneOutcome.Miss;}
            }
        }
        static double DiskDistance(PlanePoint a,PlanePoint b,PlanePoint q)
        {
            var d=b-a; double rr=d.X*d.X+d.Y*d.Y;
            double u=rr<=.00001?0:Math.Max(0,Math.Min(1,((q.X-a.X)*d.X+(q.Y-a.Y)*d.Y)/rr));
            return (a+d*u-q).Length;
        }
    }
}
