using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace DeskMate
{
    public sealed partial class PetWindow
    {
        Window planeLayer;
        Grid planeSurface;
        IntPtr planeHandle,planeMonitor;
        DispatcherTimer planeTick;
        PaperPlaneFlight planeFlight;
        BitmapSource[] planeAct;
        PaperPlaneAct planeActing;
        readonly List<Tuple<long,PlanePoint>> planeSamples=new List<Tuple<long,PlanePoint>>();
        PlanePoint planeAt,planeStart,planeHands,planeLaunch,planeFeet,planeOrigin,planeGrab;
        PlaneBounds planeBounds;
        double planeDpi,planeSpriteScale;
        long planeLookUntil;
        int planeFacing=1,planeDisplayed=-1;
        long planeLast,planeActAt=-1,planeRestAt,planeOpenedAt;
        bool planeDragging,planeReleasing,planeReturned,planeResting,planeReady;
        bool PaperPlaneActive {get{return planeLayer!=null;}}
        bool SupportsPaperPlane {get{return !StaticBeach && PaperPlaneAct.For(currentArtId)!=null &&
            (!ChitogeWardrobe.IsBeach(currentArtId) || Studio.HasBeachAsset(currentArtId+"-paper-plane.png"));}}
        bool MayPlayPlane {get{return SupportsPaperPlane && IsVisible && !manuallyHidden && !fullscreenHidden &&
            !app.Data.Quiet && !app.FocusActive && !MusicPlaying && perchTarget==IntPtr.Zero && visitor==null &&
            !PerformingPaper && !dragging && !KuronekoToolsOpen() && !disposed;}}

        void QueuePaperPlane()
        {
            Dispatcher.BeginInvoke((Action)StartPaperPlane,DispatcherPriority.Background);
        }
        void StartPaperPlane()
        {
            if(PaperPlaneActive){StopPaperPlane();return;}
            if(!MayPlayPlane){Say("回到桌面空闲时，再来玩纸飞机。");return;}
            var acting=PaperPlaneAct.For(currentArtId);
            var clip=ReadPlaneArt(acting);
            if(clip==null){Say("纸飞机动画还没装好。");return;}
            var ps=PresentationSource.FromVisual(sprite);
            if(ps==null||ps.CompositionTarget==null||sprite.ActualWidth<10)return;
            var p=sprite.PointToScreen(new Point(0,0));var extent=sprite.PointToScreen(new Point(sprite.ActualWidth,sprite.ActualHeight));
            planeMonitor=MonitorFromWindow(handle,2);
            var info=new NativeMonitor{Size=System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMonitor))};
            if(!GetMonitorInfo(planeMonitor,ref info))return;
            planeDpi=ps.CompositionTarget.TransformToDevice.M11;
            planeOrigin=new PlanePoint(p.X,p.Y);
            double w=(extent.X-p.X)/planeDpi,h=(extent.Y-p.Y)/planeDpi;
            planeSpriteScale=w/152;
            planeBounds=new PlaneBounds((info.Work.Left-p.X)/planeDpi+17,(info.Work.Top-p.Y)/planeDpi+17,
                (info.Work.Right-p.X)/planeDpi-17,(info.Work.Bottom-p.Y)/planeDpi-17);
            // Canonical artwork reaches left. Mirror the complete frame for the other side.
            planeFacing=w*.50-planeBounds.L>=120?1:-1;
            planeHands=acting.Hands.ForSprite(w,h,planeFacing<0);
            planeLaunch=acting.Launch.ForSprite(w,h,planeFacing<0);
            planeFeet=acting.Feet.ForSprite(w,h,planeFacing<0);
            planeAt=planeBounds.Clamp(planeHands+new PlanePoint(-planeFacing*Math.Min(145,Math.Max(90,w)),23));
            EndDesktopScene(true);ClearKuronekoMoment();ForgetPerformance();StopSongMovement();SetEffect(Idle,0);
            pendingClickAt=0;nearbySince=0;
            planeAct=clip;planeActing=acting;planeDisplayed=-1;planeLookUntil=0;planeReady=true;planeRestAt=0;planeActAt=-1;planeResting=false;planeReturned=false;
            planeOpenedAt=clock.ElapsedMilliseconds;
            planeSurface=new Grid{Background=Brushes.Transparent,Cursor=Cursors.Hand,RenderTransformOrigin=new Point(.5,.5)};
            var shape=new Polygon{Margin=new Thickness(2),Stroke=new SolidColorBrush(Color.FromRgb(86,69,122)),
                Fill=new SolidColorBrush(Color.FromRgb(251,247,255)),StrokeThickness=1.1,
                Points=new PointCollection{new Point(2,4),new Point(30,14),new Point(4,24),new Point(8,15)}};
            var fold=new Polyline{Margin=new Thickness(2),Stroke=new SolidColorBrush(Color.FromRgb(162,143,195)),StrokeThickness=1,
                Points=new PointCollection{new Point(7,15),new Point(30,14),new Point(13,18),new Point(4,24)},IsHitTestVisible=false};
            planeSurface.Children.Add(shape);planeSurface.Children.Add(fold);
            planeSurface.MouseLeftButtonDown+=GrabPlane;
            planeSurface.MouseLeftButtonUp+=ReleasePlane;
            planeSurface.MouseMove+=MovePlanePointer;
            planeSurface.MouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e){e.Handled=true;StopPaperPlane();};
            planeSurface.LostMouseCapture+=delegate {if(planeDragging&&!planeReleasing)StopPaperPlane();};
            planeSurface.ToolTip="拖住纸飞机，朝"+app.CharacterName+"一甩 · 右键纸飞机结束";
            planeLayer=new Window{Title="桌面纸飞机",Width=36,Height=32,ShowActivated=false,ShowInTaskbar=false,
                WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,
                Focusable=false,Topmost=Topmost,Owner=this,WindowStartupLocation=WindowStartupLocation.Manual,
                Left=Left,Top=Top,Content=planeSurface};
            planeLayer.SourceInitialized+=delegate {
                planeHandle=new WindowInteropHelper(planeLayer).Handle;
                SetStyle(planeHandle,-20,GetStyle(planeHandle,-20)|0x08000080L);
            };
            var owned=planeLayer;
            owned.Closed+=delegate {if(planeLayer==owned)StopPaperPlane(false);};
            try{owned.Show();}catch(InvalidOperationException){StopPaperPlane();return;}
            PaintPlane(planeAt,new PlanePoint(planeFacing,0));
            planeLast=clock.ElapsedMilliseconds;
            planeTick=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(16)};
            planeTick.Tick+=TickPaperPlane;planeTick.Start();
            Say("捏住纸飞机，朝这边一甩。");
        }
        BitmapSource[] ReadPlaneArt(PaperPlaneAct acting)
        {
            try{
                BitmapImage atlas;
                using(var file=File.OpenRead(app.Asset(acting.Asset)))
                {
                    atlas=new BitmapImage();atlas.BeginInit();atlas.CacheOption=BitmapCacheOption.OnLoad;
                    atlas.StreamSource=file;atlas.EndInit();atlas.Freeze();
                }
                if(atlas==null||atlas.PixelWidth!=960||atlas.PixelHeight!=624)return null;
                var cels=new BitmapSource[15];
                for(int i=0;i<cels.Length;i++)
                {
                    var crop=new CroppedBitmap(atlas,new Int32Rect(i%5*192,i/5*208,192,208));
                    crop.Freeze();cels[i]=crop;
                }
                return cels;
            }catch(IOException){return null;}catch(NotSupportedException){return null;}catch(FormatException){return null;}
        }
        bool PlaneCursor(out PlanePoint at)
        {
            NativePoint p;
            if(!GetCursorPos(out p)){at=new PlanePoint();return false;}
            at=new PlanePoint((p.X-planeOrigin.X)/planeDpi,(p.Y-planeOrigin.Y)/planeDpi);
            return true;
        }
        void GrabPlane(object sender,MouseButtonEventArgs e)
        {
            PlanePoint at;
            if(!planeReady||planeActAt>=0||!PlaneCursor(out at))return;
            if(!planeSurface.CaptureMouse())return;
            planeDragging=true;planeLookUntil=0;if(planeActAt<0)SetPlaneNeutral();e.Handled=true;
            planeGrab=planeAt-at;planeStart=planeAt;planeSamples.Clear();SamplePlane(at);
            planeResting=false;planeRestAt=0;
        }
        void SamplePlane(PlanePoint p)
        {
            long now=clock.ElapsedMilliseconds;
            planeSamples.Add(Tuple.Create(now,p));
            while(planeSamples.Count>1 && (now-planeSamples[0].Item1>110 ||planeSamples.Count>32))planeSamples.RemoveAt(0);
        }
        void MovePlanePointer(object sender,MouseEventArgs e)
        {
            PlanePoint at;
            if(!planeDragging||!PlaneCursor(out at))return;
            SamplePlane(at);
            var dest=planeBounds.Clamp(at+planeGrab);
            PaintPlane(dest,dest-planeAt);e.Handled=true;
        }
        void ReleasePlane(object sender,MouseButtonEventArgs e)
        {
            if(!planeDragging)return;
            e.Handled=true;PlanePoint at;
            if(!PlaneCursor(out at)){StopPaperPlane();return;}
            long now=clock.ElapsedMilliseconds;
            var v=new PlanePoint();
            var loc=planeBounds.Clamp(at+planeGrab);
            if(planeSamples.Count>0)
            {
                var recent=planeSamples[0];
                if(now-recent.Item1<=115)v=PaperPlaneFlight.Flick(at,recent.Item2,(now-recent.Item1)/1000.0);
            }
            planeReleasing=true;planeDragging=false;
            try{planeSurface.ReleaseMouseCapture();}finally{planeReleasing=false;}
            if((loc-planeStart).Length<5 && v.Length<70)return;
            planeReady=false;planeReturned=false;planeResting=false;
            planeOpenedAt=now;
            planeFlight=new PaperPlaneFlight(loc,v,planeBounds,planeHands,planeFeet,planeSpriteScale,true);
            PlaneStyle(false);
        }
        void PlaneStyle(bool interactive)
        {
            if(planeHandle==IntPtr.Zero)return;
            long flags=GetStyle(planeHandle,-20);
            SetStyle(planeHandle,-20,interactive?flags&~0x20L:flags|0x20L);
            planeSurface.IsHitTestVisible=interactive;
        }
        void PaintPlane(PlanePoint point,PlanePoint velocity)
        {
            planeAt=point;
            if(planeHandle==IntPtr.Zero)return;
            if(velocity.Length>12)planeSurface.RenderTransform=new RotateTransform(Math.Atan2(velocity.Y,velocity.X)*180/Math.PI);
            SetWindowPos(planeHandle,IntPtr.Zero,(int)Math.Round(planeOrigin.X+(point.X-18)*planeDpi),
                (int)Math.Round(planeOrigin.Y+(point.Y-16)*planeDpi),0,0,0x1|0x4|0x10);
        }
        void TickPaperPlane(object sender,EventArgs args)
        {
            long now=clock.ElapsedMilliseconds;double dt=(now-planeLast)/1000.0;planeLast=now;
            if(!MayPlayPlane||planeActing!=PaperPlaneAct.For(currentArtId)||MonitorFromWindow(handle,2)!=planeMonitor||dt>1.5||now-planeOpenedAt>45000 ||
                (sprite.PointToScreen(new Point(0,0))-new Point(planeOrigin.X,planeOrigin.Y)).Length>2)
            {StopPaperPlane();return;}
            if(planeActAt>=0)
            {
                int frame=planeActing.Cel(now-planeActAt);
                if(frame>=0)ShowPlaneCel(frame);
                if(!planeReturned&&(frame>=PaperPlaneFlight.ReleaseFrame||frame<0))
                {
                    planeReturned=true;planeLayer.Opacity=1;
                    planeFlight=new PaperPlaneFlight(planeLaunch,PaperPlaneFlight.ReturnVelocity(planeLaunch,planeStart),
                        planeBounds,planeHands,planeFeet,planeSpriteScale,false);
                    PaintPlane(planeLaunch,planeFlight.Velocity);
                }
                if(frame<0){planeActAt=-1;SetPlaneNeutral();}
            }
            if(planeFlight!=null)
            {
                planeFlight.Step(dt);PaintPlane(planeFlight.Position,planeFlight.Velocity);
                var result=planeFlight.Outcome;
                if(result==PlaneOutcome.Caught)
                {
                    planeFlight=null; planeActAt=now-planeActing.CatchOffset;planeReturned=false;planeLayer.Opacity=0;
                    ShowPlaneCel(3);SetPlaneBubbleDown();return;
                }
                if(result==PlaneOutcome.Flying)
                {
                    if(!planeReturned)
                    {
                        var d=planeHands-planeFlight.Position;
                        double approach=d.X*planeFlight.Velocity.X+d.Y*planeFlight.Velocity.Y;
                        ShowPlaneCel(d.Length<49 && approach>0?2:d.Length<102?1:0);
                    }
                    return;
                }
                planeFlight=null;planeResting=true;planeRestAt=now;planeReady=true;PlaneStyle(true);
                if(!planeReturned)
                {
                    ShowPlaneCel(result==PlaneOutcome.Feet?1:0);planeLookUntil=now+450;
                    if(result==PlaneOutcome.Feet)Say(planeActing.Near);
                    else Say(planeActing.Miss);
                }
            }
            if(planeLookUntil!=0&&now>=planeLookUntil){planeLookUntil=0;SetPlaneNeutral();}
            if(planeResting&&now-planeRestAt>8500&&!planeDragging)StopPaperPlane();
        }
        void SetPlaneNeutral(){planeDisplayed=-1;SetEffect(Idle,0);}
        void ShowPlaneCel(int frame)
        {
            if(frame==planeDisplayed)return;
            var pose=planeAct[frame];
            if(planeFacing<0)pose=FlipPlanePose(pose);
            ShowPose(pose);planeDisplayed=frame;
        }
        BitmapSource FlipPlanePose(BitmapSource pose)
        {
            if(planeMirror==null)planeMirror=new Dictionary<BitmapSource,BitmapSource>();
            BitmapSource existing;
            if(planeMirror.TryGetValue(pose,out existing))return existing;
            var m=new TransformedBitmap(pose,new ScaleTransform(-1,1));m.Freeze();planeMirror[pose]=m;return m;
        }
        Dictionary<BitmapSource,BitmapSource> planeMirror;
        void SetPlaneBubbleDown(){speechUntil=0;bubble.Visibility=Visibility.Collapsed;}
        void StopPaperPlane(bool close=true)
        {
            if(planeLayer==null)return;
            if(planeTick!=null){planeTick.Stop();planeTick.Tick-=TickPaperPlane;planeTick=null;}
            var old=planeLayer;planeLayer=null;
            planeDragging=false;planeReleasing=false;planeReady=false;planeFlight=null;planeAct=null;planeActing=null;planeMirror=null;planeActAt=-1;
            planeSamples.Clear();planeHandle=IntPtr.Zero;planeSurface.ReleaseMouseCapture();planeSurface=null;if(close)old.Close();
            SetPlaneBubbleDown();
            if(!disposed){SetEffect(Idle,0);ambientAt=NextAmbient();}
        }
    }
}
