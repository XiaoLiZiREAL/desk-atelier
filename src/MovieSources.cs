using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Windows.Media;
using Windows.Media.Control;
namespace DeskMate {
 internal sealed class MovieSources {
  GlobalSystemMediaTransportControlsSessionManager manager;
  GlobalSystemMediaTransportControlsSession bound;
  readonly MovieBrowser browser=new MovieBrowser();
  int webBusy,sysBusy,system;
  sealed class WebReading {
   internal readonly long Stamp; internal readonly MovieSignal State; internal readonly MovieArea Area,Window;
   internal readonly string LiveKey,LiveBrowser; internal readonly bool LiveRoom;
   internal WebReading(long stamp,MovieSignal state,MovieArea area,MovieArea window,string key,string app,bool room){Stamp=stamp;State=state;Area=area;Window=window;LiveKey=key;LiveBrowser=app;LiveRoom=room;}
  }
  sealed class LiveReading {
   internal readonly string Key,Browser;
   internal readonly MovieSignal State;
   internal readonly long Time;
   internal LiveReading(string key,string browser,MovieSignal state,long time){Key=key;Browser=browser;State=state;Time=time;}
  }
  WebReading webReading=new WebReading(-10000,MovieSignal.Unknown,null,null,null,null,false);
  LiveReading liveReading=new LiveReading(null,null,MovieSignal.Unknown,-10000);
  internal MovieArea VideoArea {get;private set;}
  internal long VideoRevision {get;private set;}
  internal bool LiveRoomSeen {get;private set;}
  internal MovieSignal BrowserState {get;private set;}
  long next,nextSystem;
  internal MovieSignal Sample(long now,IntPtr petWindow){
   if(now>=next && Interlocked.CompareExchange(ref webBusy,1,0)==0){
    next=now+950;
    Task.Run(delegate{try{var state=browser.Sample(petWindow);Volatile.Write(ref webReading,new WebReading(now,state,browser.PlayerArea,browser.WindowArea,browser.LiveKey,browser.LiveBrowser,browser.LiveRoomSeen));}finally{Interlocked.Exchange(ref webBusy,0);}});
   }
   if(now>=nextSystem && Interlocked.CompareExchange(ref sysBusy,1,0)==0){
    nextSystem=now+900;
    Task.Run(async delegate {
     try{
      if(manager==null)manager=await WinMediaSource.Result(GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).ConfigureAwait(false);
      var all=manager.GetSessions();
      var web=Volatile.Read(ref webReading);
      var fallback=MovieSignal.Unknown;
      if(now-web.Stamp<2300 && web.State==MovieSignal.Unknown && web.LiveKey!=null){
       try{
        var current=manager.GetCurrentSession();
        if(current!=null){
         var stateAny=Read(current,false);
         if(stateAny==MovieSignal.Playing || stateAny==MovieSignal.Paused){
          var meta=await WinMediaSource.Result(current.TryGetMediaPropertiesAsync()).ConfigureAwait(false);
          if(meta!=null && MovieWebEvidence.MatchesLiveMedia(web.LiveBrowser,web.LiveKey,current.SourceAppUserModelId,meta.Title))
           fallback=stateAny;
         }
        }
       }catch(Exception){}
      }
      Volatile.Write(ref liveReading,new LiveReading(web.LiveKey,web.LiveBrowser,fallback,now));
      if(bound!=null && !all.Any(x=>x.SourceAppUserModelId==bound.SourceAppUserModelId))bound=null;
      var state=Read(bound);
      if(state==MovieSignal.Unknown || state==MovieSignal.Ended){
       var current=manager.GetCurrentSession();
       if(Read(current)==MovieSignal.Playing)bound=current;
       else bound=all.FirstOrDefault(x=>Read(x)==MovieSignal.Playing);
       if(bound!=null)state=Read(bound);
      }
      Volatile.Write(ref system,(int)state);
     }catch(Exception){Volatile.Write(ref system,(int)MovieSignal.Unknown);}
     finally{Interlocked.Exchange(ref sysBusy,0);}
    });
   }
   var reading=Volatile.Read(ref webReading);
   var uia=now-reading.Stamp<=2400?reading.State:MovieSignal.Unknown;
   LiveRoomSeen=now-reading.Stamp<=2400 && reading.LiveRoom;
   var matched=Volatile.Read(ref liveReading);
   if(uia==MovieSignal.Unknown&&LiveRoomSeen&&reading.LiveKey!=null&&reading.LiveKey==matched.Key &&
      reading.LiveBrowser==matched.Browser&&now-matched.Time<=2400)uia=matched.State;
   BrowserState=uia;
   // If the player doesn't expose its own bounds, stay OUTSIDE the verified
   // browser window; do not guess a video rectangle inside it.
   bool webPlayback=uia==MovieSignal.Playing||uia==MovieSignal.Paused||uia==MovieSignal.Seeking||uia==MovieSignal.Buffering;
   VideoArea=webPlayback?(reading.Area??reading.Window):null;
   VideoRevision=reading.Stamp;
   var native=(MovieSignal)Volatile.Read(ref system);
   if(webPlayback || uia==MovieSignal.Ended)return uia;
   return native;
  }
  static MovieSignal Read(GlobalSystemMediaTransportControlsSession s,bool videoOnly=true){
   try{
    if(s==null)return MovieSignal.Unknown;
    var i=s.GetPlaybackInfo();if(i==null || (videoOnly && i.PlaybackType!=MediaPlaybackType.Video))return MovieSignal.Unknown;
    switch(i.PlaybackStatus){
     case GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing:return MovieSignal.Playing;
     case GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused:return MovieSignal.Paused;
     case GlobalSystemMediaTransportControlsSessionPlaybackStatus.Changing:return MovieSignal.Buffering;
     case GlobalSystemMediaTransportControlsSessionPlaybackStatus.Stopped:
     case GlobalSystemMediaTransportControlsSessionPlaybackStatus.Closed:return MovieSignal.Ended;
     default:return MovieSignal.Unknown;
    }
   }catch(Exception){return MovieSignal.Unknown;}
  }
 }
}
