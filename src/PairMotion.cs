using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;

namespace DeskMate
{
    internal sealed class PairMotionEntry
    {
        internal readonly string Key, Label, Group;
        internal readonly int CellWidth, CellHeight, Columns;
        internal readonly int[] Holds;
        internal readonly bool Scene;
        internal PairMotionEntry(string key, string label, string group, bool scene, int w, int h, int cols, int[] holds)
        { Key=key; Label=label; Group=group; Scene=scene; CellWidth=w; CellHeight=h; Columns=cols; Holds=holds; }
        internal int Duration { get { return Holds.Sum(); } }
        internal int At(long ms) {
            for(int i=0;i<Holds.Length;i++) { if(ms<Holds[i])return i; ms-=Holds[i]; }
            return Holds.Length-1;
        }
        internal string PathToArt { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PairMotion",Key+".png"); } }
        internal BitmapSource[] Decode()
        {
            if(!File.Exists(PathToArt))return null;
            try {
                BitmapSource page;
                using(var s=File.OpenRead(PathToArt))
                    page=new PngBitmapDecoder(s,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad).Frames[0];
                if(page.PixelWidth!=Columns*CellWidth || page.PixelHeight!=((Holds.Length+Columns-1)/Columns)*CellHeight)return null;
                if(page.CanFreeze)page.Freeze();
                var frames=new BitmapSource[Holds.Length];
                for(int i=0;i<frames.Length;i++){
                    var tile=new CroppedBitmap(page,new Int32Rect((i%Columns)*CellWidth,(i/Columns)*CellHeight,CellWidth,CellHeight));
                    tile.Freeze();frames[i]=tile;
                }
                return frames;
            } catch(IOException){return null;}
              catch(NotSupportedException){return null;}
              catch(FileFormatException){return null;}
              catch(UnauthorizedAccessException){return null;}
        }
    }
    internal static class PairMotion
    {
        internal static readonly PairMotionEntry[] Added={
          new PairMotionEntry("pairbalconylift","阳台抱起亲亲","场景",true,520,520,3,new[]{620,500,690,890,630,1080}),
          new PairMotionEntry("pairwalk","并肩走跳","日常",false,192,208,6,new[]{120,140,120,140,120,140,120,140,350,150,220,150,800}),
          new PairMotionEntry("pairtipkiss","踮脚亲嘴","亲密",false,192,208,4,new[]{700,420,960,690}),
          new PairMotionEntry("pairbathkiss","浴室亲嘴","浴室",true,465,620,4,new[]{700,420,960,690}),
          new PairMotionEntry("pairbathwash","泡泡浴洗头","浴室",true,486,486,6,new[]{610,300,320,270,350,1100}),
          new PairMotionEntry("pairtailprank","尾巴捣乱","日常",false,192,208,3,new[]{660,480,1050}),
          new PairMotionEntry("pairgroom","互相整理发饰","日常",false,192,208,3,new[]{660,480,1050}),
          new PairMotionEntry("pairdoze","打盹被接住","日常",false,192,208,3,new[]{660,480,1050}),
          new PairMotionEntry("pairbubbles","一起吹泡泡","日常",false,192,208,3,new[]{660,480,1050}),
          new PairMotionEntry("pairtwirl","转圈踩错拍","日常",false,192,208,3,new[]{660,480,1050}),
          new PairMotionEntry("pairpen","用尾巴递笔","日常",false,192,208,3,new[]{660,480,1050}),
          new PairMotionEntry("pairblanket","抢同一条毯子","日常",false,192,208,4,new[]{700,450,520,1050}),
          new PairMotionEntry("pairretrykiss","亲偏了再亲准","场景",true,486,486,6,new[]{580,250,650,340,870,740}),
          new PairMotionEntry("pairlap","侧坐膝上","场景",true,486,322,3,new[]{640,510,1140}),
          new PairMotionEntry("pairsofa","一起跌进沙发","场景",true,486,282,3,new[]{620,400,1050}),
          new PairMotionEntry("pairbackturn","拉起后转身贴背","场景",true,486,351,3,new[]{600,470,1180}),
        };
        internal static PairMotionEntry Find(string key){return Added.FirstOrDefault(x=>x.Key==key);}
        internal static string Label(string key) {
            var x=Find(key);
            return x!=null?x.Label:PairInteractions.Labels[Array.IndexOf(PairInteractions.Keys,key)];
        }
        internal static string Group(string key) {
            var x=Find(key);
            if(x!=null)return x.Group;
            return key=="pairhands"||key=="pairlean"||key=="pairkiss"?"亲密":"日常";
        }
        internal static string Initialize(string data)
        {
#if DESKATELIER_PAIR
            string pack=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PairMotion","base-pair.zip");
            if(!File.Exists(pack))return null;
            string marker=Path.Combine(data,"pair-motion-role.txt");
            string root=Path.Combine(data,"companions");
            if(File.Exists(marker)) {
                string old=File.ReadAllText(marker).Trim();
                if(old.Length==71 && old.StartsWith("custom-",StringComparison.Ordinal) &&
                   old.Substring(7).All(c=>c>='0'&&c<='9'||c>='a'&&c<='f') &&
                   CompanionArchive.InspectInstalled(Path.Combine(root,old))!=null)return old;
            }
            string id=CompanionArchive.Import(pack,root,h=>null,(b,c)=>false);
            File.WriteAllText(marker,id,new UTF8Encoding(false));
            return id;
#else
            return null;
#endif
        }

        // Coordinates are monitor-local physical pixels, including negative screen positions.
        internal static int Pin(int near,int size,int min,int max) {
            return Math.Max(min,Math.Min(near,Math.Max(min,max-size)));
        }
    }

    public sealed partial class PetWindow
    {
        Window pairScene;
        Image pairSceneImage;
        PairMotionEntry pairSceneEntry;
        BitmapSource[] pairSceneFrames;
        long pairSceneStart;
        Visibility pairBagBefore,pairPropBefore,pairMusicBefore;
        bool IsBundledPair { get { return app.PairRole!=null && character==app.PairRole; } }
        bool StartPairScene(PairMotionEntry entry)
        {
            if(!IsBundledPair || entry==null || !entry.Scene)return false;
            var poses=entry.Decode();if(poses==null){Say("找不到这段场景的素材。");return false;}
            NativeRect host;
            NativeMonitor mon=new NativeMonitor{Size=Marshal.SizeOf(typeof(NativeMonitor))};
            if(!GetWindowRect(handle,out host) || !GetMonitorInfo(MonitorFromWindow(handle,2),ref mon))return false;
            double ratio = Math.Max(.5,(host.Right-host.Left)/Width);
            double preferred = Math.Max(220,Math.Min(400,Math.Sqrt(entry.CellWidth*(double)entry.CellHeight)*.82));
            double scale=Math.Min(preferred/Math.Max(entry.CellWidth,entry.CellHeight),
                Math.Min((mon.Work.Right-mon.Work.Left-20)/ratio/entry.CellWidth,(mon.Work.Bottom-mon.Work.Top-20)/ratio/entry.CellHeight));
            if(scale<=0)return false;
            StopPairScene();
            InterruptPerformance();DrawFrame(Idle,0);
            var image=new Image{Source=poses[0],Stretch=Stretch.Uniform,Cursor=Cursors.Hand};
            RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
            image.ToolTip="点一下收起 · "+entry.Label;
            var layer=new Window {
                Width=entry.CellWidth*scale,Height=entry.CellHeight*scale,Content=image,
                WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
                Background=Brushes.Transparent,ShowInTaskbar=false,ShowActivated=false,
                WindowStartupLocation=WindowStartupLocation.Manual,Topmost=Topmost,Owner=this,Title=entry.Label
            };
            image.MouseLeftButtonUp+=delegate{StopPairScene();};
            layer.PreviewKeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
                if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;StopPairScene();}
            };
            layer.Closed+=delegate{if(pairScene==layer)ResetPairScene();};
            // Place on the host monitor before Show, then clamp again to its real pixel dimensions.
            layer.Left=Left;layer.Top=Top;
            pairScene=layer;pairSceneImage=image;pairSceneEntry=entry;pairSceneFrames=poses;
            layer.Show();
            IntPtr layerHandle=new WindowInteropHelper(layer).Handle;
            SetStyle(layerHandle,-20,(GetStyle(layerHandle,-20)|0x80L)&~0x40000L);
            NativeRect bounds;
            if(GetWindowRect(layerHandle,out bounds)){
                int w=bounds.Right-bounds.Left,h=bounds.Bottom-bounds.Top;
                int x=PairMotion.Pin((host.Right+host.Left-w)/2,w,mon.Work.Left,mon.Work.Right);
                int y=PairMotion.Pin(host.Bottom-h,h,mon.Work.Top,mon.Work.Bottom);
                SetWindowPos(layerHandle,IntPtr.Zero,x,y,0,0,0x1|0x4|0x10);
            }
            pairSceneStart=clock.ElapsedMilliseconds;
            sprite.Visibility=Visibility.Hidden;
            if(backpackButton!=null){pairBagBefore=backpackButton.Visibility;backpackButton.Visibility=Visibility.Collapsed;}
            if(parkedProp!=null){pairPropBefore=parkedProp.Visibility;parkedProp.Visibility=Visibility.Collapsed;}
            if(parkedMusicGuitar!=null){pairMusicBefore=parkedMusicGuitar.Visibility;parkedMusicGuitar.Visibility=Visibility.Collapsed;}
            timer.Interval=TimeSpan.FromMilliseconds(34);
            return true;
        }
        bool TickPairScene(long now)
        {
            if(pairScene==null)return false;
            long elapsed=now-pairSceneStart;
            if(elapsed>=pairSceneEntry.Duration || !IsBundledPair || !IsVisible || app.Data.Quiet || controllerParked ||
               dragging || pressing || ShowingMovie || WalkingToMovie || (app.FocusActive && !app.FocusPaused)){
                StopPairScene();return false;
            }
            var pose=pairSceneFrames[pairSceneEntry.At(Math.Max(0,elapsed))];
            if(!Object.ReferenceEquals(pairSceneImage.Source,pose))pairSceneImage.Source=pose;
            return true;
        }
        void StopPairScene()
        {
            if(pairScene==null)return;
            var layer=pairScene;ResetPairScene();layer.Close();
        }
        void ResetPairScene()
        {
            pairScene=null;pairSceneImage=null;pairSceneEntry=null;pairSceneFrames=null;
            sprite.Visibility=Visibility.Visible;
            if(backpackButton!=null)backpackButton.Visibility=pairBagBefore;
            if(parkedProp!=null)parkedProp.Visibility=pairPropBefore;
            if(parkedMusicGuitar!=null)parkedMusicGuitar.Visibility=pairMusicBefore;
            RefreshBagAttachment();ambientAt=NextAmbient();
        }
    }
}
