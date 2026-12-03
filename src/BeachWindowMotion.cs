using System;

namespace DeskMate
{
    internal static class BeachWindowMotion
    {
        internal const int SideCount=10, LoungeCount=18;
        static readonly int[] Side={0,1,2,3,4,5,6,7,8,9};
        static readonly int[] SideMs={350,420,390,1400,2400,1500,520,460,430,300};
        static readonly int[] Stretch={10,11,12,13,14,15,16,17};
        static readonly int[] StretchMs={220,230,250,620,1750,560,340,270};

        internal static int RestAt(int kind,long elapsed)
        {
            if(elapsed<0 || (kind!=6 && kind!=8))return -1;
            var cels=kind==6?Side:Stretch;
            var ms=kind==6?SideMs:StretchMs;
            for(int i=0;i<cels.Length;i++)
            {
                if(elapsed<ms[i])return cels[i];
                elapsed-=ms[i];
            }
            return -1;
        }

        // Eye landmarks from the approved standing cels, in tile coordinates.
        // Keep this outfit-specific: their hair/face silhouettes have different offsets.
        internal static double EyeX(string art)
        {return (art==ChitogeWardrobe.CoveredArt?105.0:98.0)/192;}
        internal static double EyeY(string art)
        {return (art==ChitogeWardrobe.CoveredArt?59.0:62.0)/208;}

        // Hysteresis around each of the sixteen sector boundaries prevents eye
        // flicker when the cursor sits on a diagonal or the mouse jitters.
        internal static int GazeSector(double dx,double dy,int previous)
        {
            if(Double.IsNaN(dx) || Double.IsNaN(dy) || Double.IsInfinity(dx) || Double.IsInfinity(dy) ||
                dx*dx+dy*dy<1)return -1;
            double a=Math.Atan2(dx,-dy)*8/Math.PI;
            if(a<0)a+=16;
            if(previous>=0 && previous<16)
            {
                double distance=Math.Abs(a-previous);
                if(Math.Min(distance,16-distance)<.68)return previous;
            }
            return (int)Math.Floor(a+.5)%16;
        }
    }
}
