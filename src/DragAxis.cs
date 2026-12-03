using System;

namespace DeskMate
{
    internal enum DragPose { Rest, Left, Right, Hop }

    internal sealed class DragAxis
    {
        internal DragPose Pose { get; private set; }
        internal int WalkFrame { get; private set; }
        internal long LastMovement { get; private set; }
        int x,y;
        double distance;
        internal void Reset()
        {
            x=y=0;distance=0;WalkFrame=0;Pose=DragPose.Rest;LastMovement=0;
        }
        internal bool Update(int dx,int dy,long now,double pixelsPerStep)
        {
            long mx=(long)dx-x,my=(long)dy-y,ax=Math.Abs(mx),ay=Math.Abs(my);
            if(ax+ay<5)return false;
            x=dx;y=dy;
            DragPose before=Pose;
            double verticalRatio=before==DragPose.Hop?.82:1.24;
            if(ay>=4 && ay>=ax*verticalRatio)Pose=DragPose.Hop;
            else if(ax>=3)Pose=mx<0?DragPose.Left:DragPose.Right;
            if(Pose!=before)distance=0;
            if(Pose==DragPose.Left || Pose==DragPose.Right)
            {
                distance+=ax;
                double step=Math.Max(3,pixelsPerStep);
                WalkFrame=(int)(distance/step);
                if(WalkFrame>100000){distance%=step*840;WalkFrame=(int)(distance/step);}
            }
            LastMovement=now;
            return Pose!=before;
        }
    }
}
