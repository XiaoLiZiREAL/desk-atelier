using System;
namespace DeskMate {
 internal enum MovieSignal {Unknown,Missing,Playing,Paused,Buffering,Seeking,Ended,Lost}
 internal sealed class MovieBeat {
  static readonly int[] StartFrames={220,225,240,240,285,430},EndFrames={260,280,270,240,270,440},Snack={270,315,280,360};
  static readonly string[] Cast={"kuroneko-home","kuroneko","rem","kurisu","hitori","mutsumi","mutsumi-stage","steve","chitoge",UmaruPack.OutsideArt,UmaruPack.HomeArt};
  static readonly int[] Dwell={850,1110,720,760,1240,980,900,605,770,940,540},Idle={5800,8500,7700,6400,9000,9800,8100,6500,7100,9200,5700};
  long began,previous,look,resume,exit,nextIdle,small;
  int n,dwell,idle;bool settled,paused;
  internal bool Active{get;private set;}
  internal static bool Supports(string art){return Array.IndexOf(Cast,ChitogeWardrobe.RoleOf(art))>=0;}
  internal void Start(long time,string art) {
   int i=Math.Max(0,Array.IndexOf(Cast,ChitogeWardrobe.RoleOf(art)));dwell=Dwell[i];idle=Idle[i];
   began=previous=time;look=resume=exit=small=-1;nextIdle=0;n=0;settled=paused=false;Active=true;
  }
  internal void Cancel(){Active=false;}
  // Kurisu's original entrance and exit are one lateral notebook sequence;
  // her independently drawn watch/pause cels have a different body and prop.
  // Use two full original seated cels as anchors, never splice their limbs.
  internal static int ArtPose(string art,int pose){
   if(art!="kurisu")return pose;
   switch(pose){
    case 6: case 12: case 15: case 17: case 18:return 5;
    case 7: case 8: case 11:return 4;
    case 9: case 10: case 14:return 19;
    case 13: case 16:return 20;
    default:return pose;
   }
  }
  internal static bool NeedsPose(object displayed,object desired){return !Object.ReferenceEquals(displayed,desired);}
  internal int Step(long t,MovieSignal state){
   if(!Active || t<previous){Cancel();return -1;}previous=t;
   if(state==MovieSignal.Ended || state==MovieSignal.Lost){if(!settled){Cancel();return -1;}if(exit<0)exit=t;}
   if(exit>=0){int outPose=At(t-exit,EndFrames);if(outPose<0){Cancel();return -1;}return 18+outPose;}
   if(!settled){int pose=At(t-began,StartFrames);if(pose>=0)return pose;settled=true;nextIdle=t+idle;}
   if(state==MovieSignal.Paused){
    if(!paused){paused=true;look=t;resume=small=-1;}
    var d=t-look;return d<dwell?6:d<dwell+230?13:d<dwell+490?14:15;
   }
   if(state!=MovieSignal.Playing){small=-1;return paused && t-look>=dwell+490?15:6;}
   if(paused){if(t-look>=dwell+230)resume=t;paused=false;nextIdle=t+6400+idle-5800;}
   if(resume>=0){long d=t-resume;if(d<190)return 16;if(d<450)return 17;resume=-1;}
   if(small<0 && t>=nextIdle){small=t;n++;nextIdle=t+(n%3==0?24500:11700)+idle-5800;}
   if(small>=0){
     if(n%3==0){int pose=At(t-small,Snack);if(pose>=0)return 8+pose;}
     else if(t-small<150)return 7;
     small=-1;
   }
   return 6;
  }
  static int At(long t,int[] times){for(int i=0;i<times.Length;i++){if(t<times[i])return i;t-=times[i];}return -1;}
 }
}
