using System;
namespace DeskMate {
 internal sealed class MovieArea {
  internal readonly int L,T,R,B;
  internal MovieArea(int left,int top,int right,int bottom){L=left;T=top;R=right;B=bottom;}
  internal int Width {get{return R-L;}}
  internal int Height {get{return B-T;}}
  internal bool Good {get{return Width>0&&Height>0;}}
 }
 // This is deliberately independent of movie animation timing. A moving browser
 // must settle before the character follows it; small layout shifts are ignored.
 internal sealed class MovieFollow {
  MovieArea baseline,pending;
  long since,revision=long.MinValue;
  static bool Close(MovieArea a,MovieArea b,int d){
   return a!=null && b!=null && Math.Abs(a.L-b.L)<=d && Math.Abs(a.T-b.T)<=d
     && Math.Abs(a.R-b.R)<=d && Math.Abs(a.B-b.B)<=d;
  }
  internal void Reset(){baseline=pending=null;since=0;revision=long.MinValue;}
  internal void Seed(MovieArea actual){baseline=actual;pending=null;since=0;}
  internal bool Moved(MovieArea actual,long now,long newRevision){
   if(revision==newRevision)return false;
   revision=newRevision;
   if(actual==null){pending=null;return false;}
   if(baseline==null){Seed(actual);return true;}
   if(Close(actual,baseline,44)){pending=null;return false;}
   if(!Close(actual,pending,16)){pending=actual;since=now;return false;}
   if(now-since<680)return false;
   Seed(actual);return true;
  }
 }
 // Distinguish a brief signal gap from a real stop. Pausing the travel clock
 // keeps the pet at the last rendered pixel instead of jumping when playback recovers.
 internal sealed class MovieTravelGate {
  const long Grace=2300;
  long gap=-1;
  internal enum Decision { Walk, Hold, Stop }
  internal Decision Update(MovieSignal signal,long now,out long clockShift){
   clockShift=0;
   if(signal==MovieSignal.Playing){
    if(gap>=0){clockShift=Math.Max(0,now-gap);Reset();}
    return Decision.Walk;
   }
   if(signal==MovieSignal.Buffering||signal==MovieSignal.Seeking||signal==MovieSignal.Unknown||signal==MovieSignal.Missing){
    if(gap<0)gap=now;
    if(now-gap<Grace)return Decision.Hold;
   }
   Reset();
   return Decision.Stop;
  }
  internal void Reset(){gap=-1;}
 }
 internal sealed class MoviePlacement {
  internal readonly int X,Y,Facing;
  MoviePlacement(int x,int y,int facing){X=x;Y=y;Facing=facing;}
  static int Clamp(int v,int lo,int hi){return Math.Max(lo,Math.Min(v,hi));}
  internal static bool DefaultFacesLeft(string art){return art=="mutsumi"||art=="mutsumi-stage";}
  internal static MoviePlacement Plan(MovieArea video,MovieArea pet,MovieArea work,MovieArea petWork,int preferredFacing=0){
   if(video==null||!video.Good||!pet.Good||work.Width<pet.Width||work.Height<pet.Height)return null;
   int w=pet.Width,h=pet.Height,gap=Math.Max(7,w/14);
   if(video.R<=work.L||video.L>=work.R||video.B<=work.T||video.T>=work.B)return null;
   bool same=work.L==petWork.L&&work.R==petWork.R&&work.T==petWork.T&&work.B==petWork.B;
   int top=work.T,bottom=work.B;
   if(!same){
    if(work.L!=petWork.R && work.R!=petWork.L)return null;
    top=Math.Max(top,petWork.T);bottom=Math.Min(bottom,petWork.B);
    if(bottom-top<h||pet.T<top||pet.B>bottom)return null;
   }
   int y=Clamp(pet.T,Math.Max(top,Math.Min(video.T,bottom-h)),Math.Min(bottom-h,Math.Max(top,video.B-h)));
   int left=video.L-gap-w,right=video.R+gap;
   bool fitsLeft=left>=work.L&&left+w<=work.R, fitsRight=right>=work.L&&right+w<=work.R;
   if(fitsLeft||fitsRight){
    int leftDistance=Math.Abs(pet.L-left),rightDistance=Math.Abs(pet.L-right);
    // Prefer the existing side near a tie, but never keep it if it has lost safe clearance.
    int slack=Math.Max(28,w/2);
    if(fitsLeft&&(!fitsRight||leftDistance-rightDistance<=(same&&preferredFacing==1?slack:same&&preferredFacing==-1?-slack:0)))return new MoviePlacement(left,y,1);
    return new MoviePlacement(right,y,-1);
   }
   // Maximized/full-width player: stay where placed instead of walking in front of it.
   return null;
  }
 }
}
