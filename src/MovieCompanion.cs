using System;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Forms=System.Windows.Forms;
namespace DeskMate {
 public partial class SaveData {public bool WatchMoviesEnabled=true;}
 public sealed partial class PetWindow {
  Forms.ToolStripMenuItem movieItem,movieStatusItem;
  readonly MovieBeat movieBeat=new MovieBeat();
  MovieSources movieSources;
  BitmapSource[][] movieArt;
  long movieEvidence=-1,movieLastKnown=-1,movieNextProbe=0,movieCooldown=0;
  MovieSignal movieLastSignal;
  bool movieManual,movieManualPaused,movieFaceAfterDrag;
  long movieWalkAt,movieWalkDuration,movieNoWalkUntil;
  int movieWalkX,movieWalkY,movieFacing,movieRiseFacing;
  readonly MovieTravelGate movieTravel=new MovieTravelGate();
  MoviePlacement movieDestination;
  readonly MovieFollow movieFollow=new MovieFollow();
  long movieRiseAt=-1;
  readonly Dictionary<BitmapSource,BitmapSource> movieFlips=new Dictionary<BitmapSource,BitmapSource>();
  [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref NativeRect r,uint flags);
  bool WalkingToMovie {get{return movieDestination!=null;}}
  void InterruptMovieWalkForDrag(){
   if(!WalkingToMovie && !ShowingMovie)return;
   movieDestination=null;movieTravel.Reset();movieRiseAt=-1;movieFaceAfterDrag=true;
   movieFollow.Seed(movieSources==null?null:movieSources.VideoArea);
  }
  void FinishMovieDrag(long now){
   if(movieFaceAfterDrag)movieNoWalkUntil=now+1400;
  }
  void StageMovieWalk(long now,bool allowTravel=true,bool rising=false){
   var video=movieSources==null?null:movieSources.VideoArea;
   if(movieManual||video==null)return;
   var dpi=PerchPhysicalCoordinates();
   try{
    NativeRect own;
    var v=new NativeRect{Left=video.L,Top=video.T,Right=video.R,Bottom=video.B};
    var mine=new NativeMonitor{Size=Marshal.SizeOf(typeof(NativeMonitor))};
    var target=new NativeMonitor{Size=mine.Size};
    if(!GetWindowRect(handle,out own)||!GetMonitorInfo(MonitorFromWindow(handle,2),ref mine)||
      !GetMonitorInfo(MonitorFromRect(ref v,2),ref target))return;
    int priorFacing=movieFacing;
    int center=(own.Left+own.Right)/2,screenCenter=(video.L+video.R)/2;
    if(Math.Abs(center-screenCenter)>12)movieFacing=center<screenCenter?1:-1;
    if(!allowTravel || now<movieNoWalkUntil)return;
    var plan=MoviePlacement.Plan(video,MovieRect(own),MovieRect(target.Work),MovieRect(mine.Work),rising?priorFacing:0);
    if(plan==null)return;
    movieFacing=plan.Facing;movieWalkX=own.Left;movieWalkY=own.Top;
    double dx=plan.X-own.Left,dy=plan.Y-own.Top;
    double distance=Math.Sqrt(dx*dx+dy*dy);
    if(distance<18)return;
    movieTravel.Reset();
    movieRiseFacing=priorFacing;
    movieRiseAt=rising && movieArt!=null?now:-1;
    movieWalkAt=movieRiseAt>=0?now+410:now;movieWalkDuration=(long)Math.Max(280,Math.Min(4600,distance*1000/Math.Max(210,(own.Right-own.Left)*1.75)));
    movieDestination=plan;
   }finally{RestorePerchDpi(dpi);}
  }
  static MovieArea MovieRect(NativeRect r){return new MovieArea(r.Left,r.Top,r.Right,r.Bottom);}
  bool AdvanceMovieWalk(long now){
   if(!WalkingToMovie)return false;
   if(movieRiseAt>=0 && now<movieWalkAt && movieArt!=null){
    int frame=(int)Math.Min(3,(now-movieRiseAt)/105);
    ShowPose(MoviePose(18+frame,movieRiseFacing));
    return true;
   }
   movieRiseAt=-1;
   long elapsed=Math.Max(0,now-movieWalkAt);
   double f=Math.Min(1.0,(double)elapsed/movieWalkDuration);
   int x=(int)Math.Round(movieWalkX+(movieDestination.X-movieWalkX)*f);
   int y=(int)Math.Round(movieWalkY+(movieDestination.Y-movieWalkY)*f);
   var dpi=PerchPhysicalCoordinates();
   try{Position(x,y);}finally{RestorePerchDpi(dpi);}
   if(f>=1){
    var turn=StepFrames(movieFacing);
    if(turn!=null && turn.Length>=6 && elapsed<movieWalkDuration+215){
     ShowPose(turn[elapsed-movieWalkDuration<110?4:5]);return true;
    }
    movieDestination=null;return false;
   }
   int direction=movieDestination.X<movieWalkX?-1:1;
   if(Math.Abs(movieDestination.X-movieWalkX)<16)direction=movieFacing==0?1:movieFacing;
   var walk=frames[direction<0?Leftward:Right];
   int step=(int)(Math.Max(0,elapsed)/95)%walk.Length;
   ShowPose(walk[step]);return true;
  }
  BitmapSource MovieFacingFrame(BitmapSource f,int facing){
   if(facing==0 || (facing<0)==MoviePlacement.DefaultFacesLeft(currentArtId))return f;
   BitmapSource flip;
   if(!movieFlips.TryGetValue(f,out flip)){
    flip=new TransformedBitmap(f,new ScaleTransform(-1,1));flip.Freeze();movieFlips.Add(f,flip);
   }
   return flip;
  }
  BitmapSource MoviePose(int pose,int facing){
   int index=MovieBeat.ArtPose(currentArtId,pose);return MovieFacingFrame(movieArt[index/6][index%6],facing);
  }
  bool ShowingMovie {get{return movieBeat.Active;}}
  bool CanWatchMovie {get{return !StaticBeach && MovieBeat.Supports(currentArtId) &&
      (!ChitogeWardrobe.IsBeach(currentArtId) || Studio.HasBeachAsset("motion-"+currentArtId+"-movieentry.png"));}}
  void SetWatchMovies(bool enabled){
   if(app.Data.WatchMoviesEnabled==enabled)return;
   app.Data.WatchMoviesEnabled=enabled;app.Save();
   if(!enabled){CancelWatchMovie();movieSources=null;DrawFrame(Idle,0);}
  }
  string MovieWebStatus(){
   if(!app.Data.WatchMoviesEnabled)return "网页陪看：已关闭";
   if(movieSources!=null && movieSources.BrowserState==MovieSignal.Unknown && movieSources.LiveRoomSeen)return "网页陪看：已识别斗鱼直播间，未收到播放状态";
   switch(movieSources==null?MovieSignal.Unknown:movieSources.BrowserState){
    case MovieSignal.Playing:return "网页陪看：正在播放";
    case MovieSignal.Paused:return "网页陪看：已暂停";
    case MovieSignal.Seeking:
    case MovieSignal.Buffering:return "网页陪看：正在缓冲";
    case MovieSignal.Ended:return "网页陪看：已播完";
    case MovieSignal.Missing:return "网页陪看：未发现视频";
    default:return "网页陪看：未检测到前台视频";
   }
  }
  void ToggleManualMovie(){
   if(movieManual){movieManualPaused=!movieManualPaused;return;}
   CancelWatchMovie();movieManual=true;
  }
  void CancelWatchMovie(){
   bool showing=ShowingMovie;movieBeat.Cancel();movieArt=null;movieDestination=null;movieTravel.Reset();movieRiseAt=-1;movieFollow.Reset();movieFacing=0;movieFaceAfterDrag=false;movieFlips.Clear();
   movieManual=movieManualPaused=false;movieEvidence=movieLastKnown=-1;movieLastSignal=MovieSignal.Unknown;
   if(showing && !disposed)RefreshBagAttachment();
  }
  bool TickWatchMovie(long now){
   if(!CanWatchMovie || (!app.Data.WatchMoviesEnabled && !movieManual) || app.Data.Quiet || manuallyHidden ||
       perchAligned || PaperPlaneActive || (app.FocusActive && !app.FocusPaused)){
    if(ShowingMovie || WalkingToMovie || movieManual)CancelWatchMovie();
    movieEvidence=movieLastKnown=-1;return false;
   }
   MovieSignal signal=movieManual?(movieManualPaused?MovieSignal.Paused:MovieSignal.Playing):movieLastSignal;
   if(!movieManual && now>=movieNextProbe){
    movieNextProbe=now+320;
    if(movieSources==null)movieSources=new MovieSources();
    signal=movieLastSignal=movieSources.Sample(now,handle);
    if(signal==MovieSignal.Playing || signal==MovieSignal.Paused || signal==MovieSignal.Seeking || signal==MovieSignal.Buffering)movieLastKnown=now;
   }
   // The drag renderer and its landing bridge temporarily own the sprite.
   if(pressing || dragging)return false;
   if(IsVisible && movieFaceAfterDrag && (bridgeKind=="stopstep" || bridgeKind=="chitoge-land") && AdvanceBridge(now))return true;
   if(movieFaceAfterDrag){movieFaceAfterDrag=false;StageMovieWalk(now,false);}
   if((ShowingMovie||WalkingToMovie) && !movieManual && !movieFaceAfterDrag && !ToolOpen() &&
      signal==MovieSignal.Playing && now>=movieNoWalkUntil && movieSources!=null &&
      movieFollow.Moved(movieSources.VideoArea,now,movieSources.VideoRevision)){
    bool beenSeated=ShowingMovie;
    movieDestination=null;
    StageMovieWalk(now,true,beenSeated);
    if(WalkingToMovie){movieBeat.Cancel();movieEvidence=now-1700;}
   }
   if(WalkingToMovie){
    long shift;
    var travel=movieTravel.Update(signal,now,out shift);
    if(travel==MovieTravelGate.Decision.Stop || !IsVisible || ToolOpen()){
     movieDestination=null;movieTravel.Reset();movieRiseAt=-1;movieEvidence=-1;movieNoWalkUntil=now+2200;
     DrawFrame(Idle,0);return false;
    }
    if(travel==MovieTravelGate.Decision.Hold)return true;
    movieWalkAt+=shift;if(movieRiseAt>=0)movieRiseAt+=shift;
   }
   bool arrived=WalkingToMovie;
   if(arrived && AdvanceMovieWalk(now))return true;
   if(!ShowingMovie){
    if(signal!=MovieSignal.Playing){movieEvidence=-1;return false;}
    if(movieEvidence<0)movieEvidence=now;
    if(!IsVisible || pressing || dragging || ToolOpen() || now<effectUntil || visitor!=null ||
       (!movieManual && (now-movieEvidence<1700 || now<movieCooldown)))return false;
    if(!arrived){
     movieFacing=0;
     StopWindowHide(true);CancelCatCameo();ClearKuronekoMoment();EndDesktopScene(false);
     ForgetPerformance();StopSongMovement();bubble.Visibility=Visibility.Collapsed;
     movieFollow.Seed(movieSources==null?null:movieSources.VideoArea);
     StageMovieWalk(now);
     if(AdvanceMovieWalk(now))return true;
    }
    movieArt=new[]{ActionFrames(character,"movieentry"),ActionFrames(character,"moviewatch"),
      ActionFrames(character,"moviepause"),ActionFrames(character,"movieexit")};
    foreach(var sheet in movieArt)if(sheet==null || sheet.Length!=6){CancelWatchMovie();movieCooldown=now+10000;return false;}
    StopWindowHide(true);CancelCatCameo();ClearKuronekoMoment();EndDesktopScene(false);
    ForgetPerformance();StopSongMovement();bubble.Visibility=Visibility.Collapsed;
    movieBeat.Start(now,currentArtId);RefreshBagAttachment();
   }
   if(!IsVisible || pressing || dragging)return false;
   if(ToolOpen())return true;
   if(!movieManual && (signal==MovieSignal.Unknown || signal==MovieSignal.Missing) &&
      (movieLastKnown<0 || now-movieLastKnown>5200))signal=MovieSignal.Lost;
   int pose=movieBeat.Step(now,signal);
   if(pose<0){CancelWatchMovie();movieCooldown=now+3300;DrawFrame(Idle,0);ambientAt=NextAmbient();return false;}
   var frame=MoviePose(pose,movieFacing);
   if(MovieBeat.NeedsPose(sprite.Source,frame))ShowPose(frame);
   return true;
  }
 }
}
