namespace DeskMate
{
    // The tote is a short, repeatable idle offer. It never changes wardrobe
    // without a successful click while the tote is on screen.
    internal sealed class BeachBasketClock
    {
        internal const int FirstDelay=1700, Hold=9500, MinimumGap=28000, GapVariation=12001;
        long due,began=-1;
        internal bool Showing {get{return began>=0;}}
        internal void Reset(long now){began=-1;due=now+FirstDelay;}
        internal void Suspend(long now)
        {
            if(!Showing)return;
            began=-1;
            due=now+FirstDelay;
        }
        internal void Consumed(long now,int variation){began=-1;due=now+MinimumGap+variation;}
        internal int Pose(long now,bool ready,bool holdForPress,int variation)
        {
            if(!ready && !holdForPress){Suspend(now);return -1;}
            if(Showing)
            {
                long age=now-began;
                if(holdForPress || age<Hold)return age>=1850 && age<4400?1:0;
                Consumed(now,variation);return -1;
            }
            if(!ready || now<due)return -1;
            began=now;
            return 0;
        }
        internal static bool Hit(double x,double y,bool aligned)
        {
            // Extents in the original four-by-two art, or in the same
            // complete cel scaled and anchored to the desktop baseline.
            return aligned?x>=114 && x<=151 && y>=121 && y<=168 :
                x>=218 && x<=293 && y>=192 && y<=264;
        }
    }
}
