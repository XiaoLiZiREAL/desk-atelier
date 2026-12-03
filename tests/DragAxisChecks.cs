using System;
using DeskMate;
class DragAxisChecks {
    static int n;
    static void Need(bool ok,string why){if(!ok)throw new Exception(why);n++;}
    static void Main(){
        var a=new DragAxis();a.Reset();
        Need(!a.Update(2,1,0,7) && a.Pose==DragPose.Rest,"ignore tiny movement");
        Need(a.Update(28,2,10,7) && a.Pose==DragPose.Right && a.WalkFrame==4,"right drag walks by distance");
        Need(a.Update(7,3,20,7) && a.Pose==DragPose.Left,"left drag reverses");
        Need(!a.Update(7,3,100,7) && a.LastMovement==20,"motionless hold does not add steps");
        Need(a.Update(8,-20,105,7) && a.Pose==DragPose.Hop,"upward drag hops");
        Need(!a.Update(17,-12,110,7) && a.Pose==DragPose.Hop,"diagonal noise does not reset hop");
        Need(!a.Update(19,18,140,7) && a.Pose==DragPose.Hop,"downward drag hops");
        Need(a.Update(-8,20,180,7) && a.Pose==DragPose.Left,"strong horizontal resumes walking");
        a.Reset();
        Need(a.Update(16,17,500,7) && a.Pose==DragPose.Right,"shallow diagonal defaults to walking");
        Console.WriteLine(n+" drag-axis checks passed");
    }
}
