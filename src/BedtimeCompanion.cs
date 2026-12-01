using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms=System.Windows.Forms;

namespace DeskMate
{
    public partial class SaveData
    {
        public bool KuronekoBedtimeEnabled=true;
        public string KuronekoBedtimeNight;
        public bool SteveBedtimeEnabled=true;
        public string SteveBedtimeNight;
        public bool MutsumiBedtimeEnabled=true;
        public string MutsumiBedtimeNight;
        public bool KurisuBedtimeEnabled=true, HitoriBedtimeEnabled=true, RemBedtimeEnabled=true;
        public string KurisuBedtimeNight, HitoriBedtimeNight, RemBedtimeNight;
    }

    public sealed partial class PetWindow
    {
        Forms.ToolStripMenuItem bedtimeItem, bedtimeAutoItem;
        Window bedsideWindow;
        Image bedsideImage;
        BedtimeTimeline bedsideTime;
        BitmapSource[] bedsideAtlas;
        string loadedBedsideAtlas;
        string[] bedsideSections;
        string[] bedsideWakeSections;
        string bedsideSleepAsset;
        bool bedsideSteve, bedsideMutsumi, bedsideLounge, bedsideUsePajamas, bedsideRedressing;
        long bedsideLoungeAt, bedsideRedressAt;
        int bedsideRedressFrame=-1;
        const long MutsumiSitAfterWakeMs=6500;
        const int MutsumiRedressFrameMs=145;
        string bedsidePrefetchName;
        Task<BitmapSource[]> bedsidePrefetch;
        int bedsidePreloadedHits;
        string bedsideMutsumiArt, bedsideNewRole;
        [StructLayout(LayoutKind.Sequential)]
        struct BedtimeLastInput { public uint Size, Tick; }
        [DllImport("user32.dll",EntryPoint="GetLastInputInfo")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool ReadBedtimeInput(ref BedtimeLastInput data);
        [DllImport("kernel32.dll",EntryPoint="GetTickCount")]
        static extern uint BedtimeTickCount();
        static long BedtimeIdleMilliseconds() {
            var input=new BedtimeLastInput{Size=(uint)Marshal.SizeOf(typeof(BedtimeLastInput))};
            return ReadBedtimeInput(ref input)?unchecked(BedtimeTickCount()-input.Tick):0L;
        }
        int[] bedsideEntryMap;
        int bedsideShownFrame=-1;
        BedtimeTimeline.Phase bedsideShownPhase;
        long bedsidePendingUntil, bedsideRetryAt;
        string bedsidePendingArt;
        bool bedsideSeenNight;
        const string BedsideEntryAsset="bedtime-kuroneko-entry.png";
        static readonly string[] GothicBedtimeSections={
            "bedtime-kuroneko-shoes.png","bedtime-kuroneko-dress.png","bedtime-kuroneko-socks.png",
            "bedtime-kuroneko-change.png",BedsideEntryAsset
        };
        static readonly int[][] GothicBedtimeTiming={
            new[]{160,120,120,145,0,120,150,170,170,120,150,0,130,150,165,200},
            new[]{170,130,130,155,125,160,140,165,130,135,125,130,150,155,180,210},
            new[]{150,110,110,125,135,130,145,170,125,120,140,145,160,125,170,190},
            new[]{155,140,145,170,135,145,145,155,155,155,145,160,145,150,170,220},
            new[]{160,130,145,145,150,150,155,175,155,160,175,155,150,155,165,185},
        };
        const string BedsideSleepAsset="bedtime-kuroneko-sleep.png";
        const string BedsideWakeAsset="bedtime-kuroneko-wake.png";

        static readonly string[] SteveBedtimeSections={
            "bedtime-steve-put-away.png","bedtime-steve-walk.png","bedtime-steve-lie.png"
        };
        static readonly string[] SteveBedtimeWake={"bedtime-steve-rise.png","bedtime-steve-retrieve.png"};
        const string SteveBedtimeSleep="bedtime-steve-sleep.png";
        bool IsBedtimeSteve { get { return currentArtId=="steve"; } }
        bool IsBedtimeKuroneko { get { return IsKuroneko || IsKuronekoHome; } }
        bool IsBedtimeMutsumi { get { return currentArtId=="mutsumi" || currentArtId=="mutsumi-stage"; } }
        static string[] MutsumiOpening(bool stage,bool pajamas) {
            return pajamas?new[]{"bedtime-mutsumi-settle.png"}:
                new[]{stage?"bedtime-mutsumi-stage.png":"bedtime-mutsumi-uniform.png","bedtime-mutsumi-settle.png"};
        }
        const string MutsumiBedtimeSleep="bedtime-mutsumi-sleep.png";
        const string MutsumiBedtimeWake="bedtime-mutsumi-wake.png";
        string MutsumiRedressAsset { get {return bedsideMutsumiArt=="mutsumi-stage"?"bedtime-mutsumi-redress-stage.png":"bedtime-mutsumi-redress-uniform.png";} }
        string NewBedtimeRole { get {
            return currentArtId=="kurisu" || currentArtId=="hitori" || currentArtId=="rem"?currentArtId:null;
        } }
        static string NewBedtimeAsset(string role,string part) {return "bedtime-"+role+"-"+part+".png";}
        bool IsBedtimeActor { get { return IsBedtimeSteve || IsBedtimeKuroneko || IsBedtimeMutsumi || NewBedtimeRole!=null; } }
        string BedtimeRoleKey { get {return IsBedtimeSteve?"steve":IsBedtimeMutsumi?"mutsumi":IsBedtimeKuroneko?"kuroneko":NewBedtimeRole;} }
        string BedtimeActorName { get {
            switch(BedtimeRoleKey) {
                case "steve":return "史蒂夫";
                case "mutsumi":return "睦";
                case "kurisu":return "红莉栖";
                case "hitori":return "后藤独";
                case "rem":return "蕾姆";
                default:return "黑猫";
            }
        } }
        bool ActorBedtimeAuto { get {
            switch(BedtimeRoleKey) {
                case "steve":return app.Data.SteveBedtimeEnabled;
                case "mutsumi":return app.Data.MutsumiBedtimeEnabled;
                case "kurisu":return app.Data.KurisuBedtimeEnabled;
                case "hitori":return app.Data.HitoriBedtimeEnabled;
                case "rem":return app.Data.RemBedtimeEnabled;
                default:return app.Data.KuronekoBedtimeEnabled;
            }
        } }
        string ActorBedtimeNight { get {
            switch(BedtimeRoleKey) {
                case "steve":return app.Data.SteveBedtimeNight;
                case "mutsumi":return app.Data.MutsumiBedtimeNight;
                case "kurisu":return app.Data.KurisuBedtimeNight;
                case "hitori":return app.Data.HitoriBedtimeNight;
                case "rem":return app.Data.RemBedtimeNight;
                default:return app.Data.KuronekoBedtimeNight;
            }
        } }
        void RememberBedtimeNight(string key) {
            switch(BedtimeRoleKey) {
                case "steve":app.Data.SteveBedtimeNight=key;break;
                case "mutsumi":app.Data.MutsumiBedtimeNight=key;break;
                case "kurisu":app.Data.KurisuBedtimeNight=key;break;
                case "hitori":app.Data.HitoriBedtimeNight=key;break;
                case "rem":app.Data.RemBedtimeNight=key;break;
                case "kuroneko":app.Data.KuronekoBedtimeNight=key;break;
            }
        }
        bool InBedtime { get { return bedsideWindow!=null; } }
        bool BedtimeHasMotion { get { return InBedtime && (!bedsideLounge || bedsideRedressing); } }
        bool HasBedtimeArt {
            get {
                string added=NewBedtimeRole;
                if(added!=null)return Array.TrueForAll(new[]{"entry1","entry2","sleep","wake"}, part=>File.Exists(app.Asset(NewBedtimeAsset(added,part))));
                if(IsBedtimeSteve)return File.Exists(app.Asset(SteveBedtimeSleep)) &&
                    Array.TrueForAll(SteveBedtimeSections, name=>File.Exists(app.Asset(name))) &&
                    Array.TrueForAll(SteveBedtimeWake, name=>File.Exists(app.Asset(name)));
                if(IsBedtimeMutsumi)return File.Exists(app.Asset(MutsumiBedtimeSleep)) &&
                    File.Exists(app.Asset(MutsumiBedtimeWake)) &&
                    File.Exists(app.Asset(currentArtId=="mutsumi-stage"?"bedtime-mutsumi-redress-stage.png":"bedtime-mutsumi-redress-uniform.png")) &&
                    Array.TrueForAll(MutsumiOpening(currentArtId=="mutsumi-stage",false), name=>File.Exists(app.Asset(name)));
                return IsBedtimeKuroneko && File.Exists(app.Asset(BedsideEntryAsset)) &&
                File.Exists(app.Asset(BedsideSleepAsset)) && File.Exists(app.Asset(BedsideWakeAsset)) &&
                (IsKuronekoHome || Array.TrueForAll(GothicBedtimeSections, name=>File.Exists(app.Asset(name)))); }
        }
        void AddBedtimeTray()
        {
            bedtimeItem=AddTray("黑猫：准备睡觉", ToggleBedtime);
            bedtimeAutoItem=AddTray("黑猫：晚上9点后自主休息",delegate { SetBedtimeAuto(bedtimeAutoItem.Checked); });
            bedtimeAutoItem.CheckOnClick=true;
        }
        void UpdateBedtimeTray()
        {
            if(bedtimeItem==null)return;
            bedtimeItem.Visible=InBedtime || HasBedtimeArt;
            bedtimeItem.Text=bedsideRedressing?"睦：正在换衣服":bedsideLounge?"睦：再睡一会":InBedtime ? "叫醒"+BedtimeActorName:bedsidePendingUntil>0?"取消睡觉安排":BedtimeActorName+"：准备睡觉";
            bedtimeAutoItem.Visible=HasBedtimeArt;
            bedtimeAutoItem.Text=BedtimeActorName+"：晚上9点后自主休息";
            bedtimeAutoItem.Checked=ActorBedtimeAuto;
        }
        void AddBedtimeMenu(ContextMenu popup)
        {
            if(!HasBedtimeArt || bedsideRedressing)return;
            AddOverlay(popup,bedsideLounge?"再睡一会":InBedtime?"叫醒"+BedtimeActorName:bedsidePendingUntil>0?"取消睡觉安排":"准备睡觉","\uE708",ToggleBedtime);
            if(bedsideLounge)AddOverlay(popup,"换回原服装","\uE72B",delegate{StopBedtime(true);});
            var item=AddOverlay(popup,BedtimeActorName+"晚上9点后自主休息","\uE916",null);
            item.IsCheckable=true;
            item.IsChecked=ActorBedtimeAuto;
            item.Click+=delegate{SetBedtimeAuto(item.IsChecked);};
        }
        void SetBedtimeAuto(bool value)
        {
            switch(BedtimeRoleKey) {
                case "steve":app.Data.SteveBedtimeEnabled=value;break;
                case "mutsumi":app.Data.MutsumiBedtimeEnabled=value;break;
                case "kurisu":app.Data.KurisuBedtimeEnabled=value;break;
                case "hitori":app.Data.HitoriBedtimeEnabled=value;break;
                case "rem":app.Data.RemBedtimeEnabled=value;break;
                case "kuroneko":app.Data.KuronekoBedtimeEnabled=value;break;
            }
            app.Save();
            UpdateBedtimeTray();
        }
        void ToggleBedtime()
        {
            if(bedsideRedressing)return;
            if(bedsideLounge) {
                StopBedtime(true);
                bedsideUsePajamas=true;
                try{StartBedtime(clock.ElapsedMilliseconds,BedtimeTimeline.IsNight(DateTime.Now));}
                finally{bedsideUsePajamas=false;}
                return;
            }
            if(InBedtime){bedsideTime.RequestWake(clock.ElapsedMilliseconds);return;}
            if(bedsidePendingUntil>0){bedsidePendingUntil=0;UpdateBedtimeTray();return;}
            if(!HasBedtimeArt || disposed)return;
            if(!IsVisible) Reveal();
            bedsidePendingArt=currentArtId;
            bedsidePendingUntil=clock.ElapsedMilliseconds+3*60*1000;
            UpdateBedtimeTray();
        }
        static BitmapSource[] ReadBedtimeAtlas(string file)
        {
            var bitmap=new BitmapImage();
            using(var input=File.OpenRead(file)) {
                bitmap.BeginInit();
                bitmap.CacheOption=BitmapCacheOption.OnLoad;
                bitmap.StreamSource=input;
                bitmap.EndInit();
                bitmap.Freeze();
            }
            if(bitmap.PixelWidth!=1536 || bitmap.PixelHeight!=1024)
                throw new InvalidDataException("睡眠素材画幅不正确。");
            var result=new BitmapSource[16];
            for(int frame=0;frame<result.Length;frame++) {
                var tile=new CroppedBitmap(bitmap,new Int32Rect((frame%4)*384,(frame/4)*256,384,256));
                tile.Freeze(); result[frame]=tile;
            }
            return result;
        }
        void PreloadBedtimeAtlas(string name)
        {
            if(String.IsNullOrEmpty(name) || name==loadedBedsideAtlas || name==bedsidePrefetchName)return;
            bedsidePrefetchName=name;
            string file=app.Asset(name);
            bedsidePrefetch=Task.Run<BitmapSource[]>(delegate {
                try { return ReadBedtimeAtlas(file); }
                catch(IOException){return null;}
                catch(UnauthorizedAccessException){return null;}
                catch(NotSupportedException){return null;}
                catch(FormatException){return null;}
                catch(InvalidOperationException){return null;}
                catch(COMException){return null;}
            });
        }
        void SelectBedtimeAtlas(string name)
        {
            if(name==loadedBedsideAtlas)return;
            if(name==bedsidePrefetchName && bedsidePrefetch!=null && bedsidePrefetch.Status==TaskStatus.RanToCompletion && bedsidePrefetch.Result!=null) {
                bedsideAtlas=bedsidePrefetch.Result;
                bedsidePreloadedHits++;
            } else bedsideAtlas=ReadBedtimeAtlas(app.Asset(name));
            loadedBedsideAtlas=name;
            bedsidePrefetch=null;bedsidePrefetchName=null;
        }
        bool AdvanceMutsumiRedress(long now)
        {
            if(!bedsideRedressing) {
                if(now-bedsideLoungeAt < MutsumiSitAfterWakeMs)return true;
                bedsideRedressing=true;
                bedsideRedressAt=now;
                bedsideRedressFrame=-1;
                bedsideImage.ToolTip=null;
                UpdateBedtimeTray();
            }
            int f=(int)((now-bedsideRedressAt)/MutsumiRedressFrameMs);
            if(f>=16) {StopBedtime(true);return false;}
            if(f!=bedsideRedressFrame) {
                try{SelectBedtimeAtlas(MutsumiRedressAsset);}
                catch(IOException){StopBedtime(true);return false;}
                catch(UnauthorizedAccessException){StopBedtime(true);return false;}
                catch(NotSupportedException){StopBedtime(true);return false;}
                catch(FormatException){StopBedtime(true);return false;}
                catch(COMException){StopBedtime(true);return false;}
                bedsideImage.Source=bedsideAtlas[f];bedsideRedressFrame=f;
            }
            return true;
        }
        bool TickBedtime(long now)
        {
            DateTime local=DateTime.Now;
            bool night=BedtimeTimeline.IsNight(local);
            string nightKey=BedtimeTimeline.NightOf(local).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
            if(InBedtime)
            {
                if(!IsVisible || !IsBedtimeActor || bedsideSteve!=IsBedtimeSteve || bedsideMutsumi!=IsBedtimeMutsumi || bedsideNewRole!=NewBedtimeRole ||
                    (bedsideMutsumi && bedsideMutsumiArt!=currentArtId) || manuallyHidden || fullscreenHidden || disposed) {
                    StopBedtime(false); return false;
                }
                if(bedsideLounge){
                    if(bedsideWindow.Topmost!=Topmost)bedsideWindow.Topmost=Topmost;
                    return AdvanceMutsumiRedress(now);
                }
                if(bedsideSeenNight && !night)bedsideTime.RequestWake(now);
                bedsideTime.Advance(now);
                if(bedsideTime.Current==BedtimeTimeline.Phase.Idle) {
                    if(bedsideMutsumi) {
                        // Keep the final seated pajama pose rather than changing her
                        // outfit behind the scenes as soon as the waking cels end.
                        if(loadedBedsideAtlas!=MutsumiBedtimeWake) {
                            try{bedsideAtlas=ReadBedtimeAtlas(app.Asset(MutsumiBedtimeWake));}
                            catch(IOException){StopBedtime(true);return false;}
                            catch(FormatException){StopBedtime(true);return false;}
                            catch(NotSupportedException){StopBedtime(true);return false;}
                            catch(UnauthorizedAccessException){StopBedtime(true);return false;}
                            catch(COMException){StopBedtime(true);return false;}
                            loadedBedsideAtlas=MutsumiBedtimeWake;
                        }
                        bedsideImage.Source=bedsideAtlas[15];
                        bedsideLounge=true;
                        bedsideLoungeAt=now;
                        PreloadBedtimeAtlas(MutsumiRedressAsset);
                        bedsideImage.ToolTip="稍后会自己换回原服装；也可以右键再睡一会";

                        UpdateBedtimeTray();
                        return true;
                    }
                    bool nowHome=!bedsideSteve && IsBedtimeKuroneko && !IsKuronekoHome;
                    StopBedtime(true);
                    if(nowHome && app.HasKuronekoHomeOutfit)app.WearOutfit("kuroneko","home");
                    return false;
                }
                try{DrawBedtime();}
                catch(InvalidDataException){StopBedtime(true);return false;}
                catch(IOException){StopBedtime(true);return false;}
                catch(UnauthorizedAccessException){StopBedtime(true);return false;}
                catch(NotSupportedException){StopBedtime(true);return false;}
                catch(FormatException){StopBedtime(true);return false;}
                catch(COMException){StopBedtime(true);return false;}
                if(bedsideWindow.Topmost!=Topmost)bedsideWindow.Topmost=Topmost;
                return true;
            }
            if(bedsidePendingUntil>0 && (now>=bedsidePendingUntil || bedsidePendingArt!=currentArtId)){bedsidePendingUntil=0;UpdateBedtimeTray();}
            bool requested=bedsidePendingUntil>0;
            if(!IsBedtimeActor || now<bedsideRetryAt || (!requested && (!ActorBedtimeAuto || !night || ActorBedtimeNight==nightKey)))return false;
            bool busy=CompanionOccupied() || typingShowing || perchTarget!=IntPtr.Zero || app.FocusActive || ShowingMovie || WalkingToMovie ||
                movieManual || PaperPlaneActive || ShowingCatCameo || ShowingDesktopScene ||
                hideScene!=null || kuronekoClip!=null || kuronekoClicks.HasPending || activePoses!=null ||
                now<effectUntil || bridgeKind!=null;
            if(busy || (!requested && !BedtimeTimeline.CanAutoSleep(local,BedtimeRoleKey,BedtimeIdleMilliseconds())))return false;
            if(!HasBedtimeArt)return false;
            if(!StartBedtime(now,night)){bedsidePendingUntil=0;bedsideRetryAt=now+120000;return false;}
            bedsidePendingUntil=0;
            if(night) { RememberBedtimeNight(nightKey);app.Save(); }
            UpdateBedtimeTray();
            return true;
        }

        // Separate transparent layer: existing pet position and save geometry
        // never change when a bedside scene appears or disappears.
        bool StartBedtime(long now, bool night)
        {
            NativeRect r;
            NativeMonitor monitor=new NativeMonitor { Size=Marshal.SizeOf(typeof(NativeMonitor)) };
            if(handle==IntPtr.Zero || !GetWindowRect(handle,out r) ||
                !GetMonitorInfo(MonitorFromWindow(handle,2),ref monitor))return false;
            var source=PresentationSource.FromVisual(this);
            if(source==null || source.CompositionTarget==null)return false;
            try {
                bedsideSteve=IsBedtimeSteve;
                bedsideMutsumi=IsBedtimeMutsumi;
                bedsideNewRole=NewBedtimeRole;
                bedsideMutsumiArt=bedsideMutsumi?currentArtId:null;
                bedsideSections=bedsideNewRole!=null?new[]{NewBedtimeAsset(bedsideNewRole,"entry1"),NewBedtimeAsset(bedsideNewRole,"entry2")}:
                    bedsideSteve?SteveBedtimeSections:
                    bedsideMutsumi?MutsumiOpening(currentArtId=="mutsumi-stage",bedsideUsePajamas):
                    !IsKuronekoHome?GothicBedtimeSections:new[]{BedsideEntryAsset};
                bedsideSleepAsset=bedsideNewRole!=null?NewBedtimeAsset(bedsideNewRole,"sleep"):bedsideSteve?SteveBedtimeSleep:bedsideMutsumi?MutsumiBedtimeSleep:BedsideSleepAsset;
                bedsideWakeSections=bedsideNewRole!=null?new[]{NewBedtimeAsset(bedsideNewRole,"wake")}:bedsideSteve?SteveBedtimeWake:bedsideMutsumi?new[]{MutsumiBedtimeWake}:new[]{BedsideWakeAsset};
                var holds=new System.Collections.Generic.List<int>();
                var entryMap=new System.Collections.Generic.List<int>();
                bedsidePreloadedHits=0;
                for (int part=0;part<bedsideSections.Length;part++) {
                    int[] times=bedsideSteve
                        ? (part==2 ? new[]{45,45,50,50,55,55,55,60,60,55,55,50,50,50,55,65}
                                   : new[]{115,95,100,100,115,115,110,100,100,110,100,110,110,105,110,120})
                        : bedsideMutsumi ? (bedsideUsePajamas||part>0 ?
                            new[]{125,125,145,135,140,130,130,140,160,165,125,130,140,155,180,290} :
                            new[]{140,125,125,125,125,125,130,135,120,125,140,140,135,125,145,190})
                        : bedsideNewRole!=null ? (part==0?
                             new[]{155,135,130,125,135,140,155,130,145,135,140,130,145,155,155,195}:
                             new[]{145,130,150,130,145,155,150,160,150,135,135,145,150,150,165,215})
                        : GothicBedtimeTiming[IsKuronekoHome ? GothicBedtimeTiming.Length-1 : part];
                    for(int cel=0;cel<times.Length;cel++) {
                        if(times[cel]<=0) continue;
                        if(bedsideMutsumi && bedsideUsePajamas && cel<9)continue;
                        holds.Add(!bedsideSteve&&!bedsideMutsumi && bedsideNewRole==null && cel!=15?Math.Min(145,times[cel]):times[cel]);entryMap.Add(part*16+cel);
                    }
                }
                bedsideEntryMap=entryMap.ToArray();
                bedsideTime=new BedtimeTimeline(night ? 0:8*60*1000);
                if(bedsideSteve) {
                    var wakeHolds=new int[32];
                    for(int i=0;i<wakeHolds.Length;i++)wakeHolds[i]=i<16?(i==0?115:55):(i==31?200:105);
                    bedsideTime.Begin(now,holds.ToArray(),8,185,wakeHolds);
                } else if(bedsideNewRole!=null) {
                    bedsideTime.Begin(now,holds.ToArray(),16,235,
                        new[]{185,145,135,135,135,130,130,145,135,140,140,145,135,155,165,205});
                } else if(bedsideMutsumi) {
                    bedsideTime.Begin(now,holds.ToArray(),16,250,
                        new[]{145,135,135,130,135,130,140,135,135,130,135,150,160,150,155,220});
                } else bedsideTime.Begin(now,holds.ToArray(),16,235,
                    new int[]{180,145,150,145,160,155,165,150,155,175,160,150,200,145,165,240});
                bedsideSeenNight=night;
                var inverse=source.CompositionTarget.TransformFromDevice;
                var work=inverse.Transform(new Point(monitor.Work.Left,monitor.Work.Top));
                var edge=inverse.Transform(new Point(monitor.Work.Right,monitor.Work.Bottom));
                var pet=inverse.Transform(new Point((r.Left+r.Right)*.5,r.Bottom));
                double w=Math.Max(1,Math.Min(edge.X-work.X,Math.Max(238,Math.Min(384,292*scale))));
                double h=w*2/3;
                if(h>edge.Y-work.Y){h=Math.Max(1,edge.Y-work.Y);w=h*1.5;}
                bedsideImage=new Image { Stretch=Stretch.Fill, Cursor=Cursors.Hand, ToolTip="轻点叫醒"+BedtimeActorName };
                RenderOptions.SetBitmapScalingMode(bedsideImage,BitmapScalingMode.HighQuality);
                bedsideWindow=new Window {
                    Title=BedtimeActorName+" · 床边", WindowStyle=WindowStyle.None, ResizeMode=ResizeMode.NoResize,
                    AllowsTransparency=true, Background=Brushes.Transparent, ShowInTaskbar=false, ShowActivated=false,
                    Focusable=false, Topmost=Topmost, WindowStartupLocation=WindowStartupLocation.Manual,
                    Width=w, Height=h,
                    Left=Math.Max(work.X,Math.Min(edge.X-w,pet.X-w/2)),
                    Top=Math.Max(work.Y,Math.Min(edge.Y-h,pet.Y-h)),
                    Content=bedsideImage
                };
                bedsideWindow.SourceInitialized+=delegate{
                    var hwnd=new WindowInteropHelper(bedsideWindow).Handle;
                    SetStyle(hwnd,-20,(GetStyle(hwnd,-20)|0x08000000L|0x80L)&~0x40000L);
                };
                bedsideImage.MouseLeftButtonDown+=delegate(object sender, MouseButtonEventArgs e) {
                    if(InBedtime&&!bedsideLounge){bedsideTime.RequestWake(clock.ElapsedMilliseconds);e.Handled=true;}
                };
                if(bedsideMutsumi)bedsideImage.MouseRightButtonUp+=delegate(object sender, MouseButtonEventArgs e){
                    if(!InBedtime || bedsideRedressing)return;
                    var cm=new ContextMenu();
                    var action=new MenuItem{Header=bedsideLounge?"再睡一会":"叫醒睦"};
                    action.Click+=delegate{ToggleBedtime();};
                    cm.Items.Add(action);
                    if(bedsideLounge){
                        var close=new MenuItem{Header="换回原服装"};
                        close.Click+=delegate{StopBedtime(true);};
                        cm.Items.Add(close);
                    }
                    cm.PlacementTarget=bedsideImage;
                    cm.Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint;
                    cm.IsOpen=true;
                    e.Handled=true;
                };
                bedsideShownFrame=-1;
                DrawBedtime();
                ClearTypingPose();
                bubble.Visibility=Visibility.Collapsed;
                sprite.Visibility=Visibility.Hidden;
                bedsideWindow.Show();
                return true;
            }
            catch(InvalidDataException){StopBedtime(false);return false;}
            catch(IOException){StopBedtime(false);return false;}
            catch(UnauthorizedAccessException){StopBedtime(false);return false;}
            catch(NotSupportedException){StopBedtime(false);return false;}
            catch(FormatException){StopBedtime(false);return false;}
            catch(InvalidOperationException){StopBedtime(false);return false;}
            catch(System.Runtime.InteropServices.COMException){StopBedtime(false);return false;}
        }
        void DrawBedtime()
        {
            var phase=bedsideTime.Current; int index=bedsideTime.Frame;
            if(phase==bedsideShownPhase && index==bedsideShownFrame)return;
            int art=phase==BedtimeTimeline.Phase.Entry?bedsideEntryMap[index]:index;
            string required=phase==BedtimeTimeline.Phase.Entry?bedsideSections[art/16]:
                phase==BedtimeTimeline.Phase.Sleep?bedsideSleepAsset:bedsideWakeSections[art/16];
            SelectBedtimeAtlas(required);
            bedsideImage.Source=bedsideAtlas[art%16];
            if(phase==BedtimeTimeline.Phase.Entry)
                PreloadBedtimeAtlas(art/16+1<bedsideSections.Length?bedsideSections[art/16+1]:bedsideSleepAsset);
            else if(phase==BedtimeTimeline.Phase.Sleep)PreloadBedtimeAtlas(bedsideWakeSections[0]);
            else if(phase==BedtimeTimeline.Phase.Wake)
                PreloadBedtimeAtlas(art/16+1<bedsideWakeSections.Length?bedsideWakeSections[art/16+1]:
                    bedsideMutsumi?MutsumiRedressAsset:null);
            bedsideShownPhase=phase; bedsideShownFrame=index;
        }
        void StopBedtime(bool resume)
        {
            if(bedsideWindow!=null){
                var w=bedsideWindow; bedsideWindow=null; bedsideImage.Source=null;w.Close();
                sprite.Visibility=Visibility.Visible;
                if(resume && frames!=null){currentRow=currentFrame=-1;DrawFrame(Idle,0);}
            }
            if(bedsideTime!=null)bedsideTime.Cancel();
            bedsideAtlas=null;loadedBedsideAtlas=null;bedsideSections=null;bedsideEntryMap=null;bedsideSleepAsset=null;bedsideWakeSections=null;
            bedsideLounge=false;bedsideRedressing=false;bedsideMutsumiArt=null;bedsideNewRole=null;
            bedsidePrefetch=null;bedsidePrefetchName=null;
            bedsideImage=null;bedsideTime=null;bedsidePendingUntil=0;bedsideShownFrame=-1;
            UpdateBedtimeTray();
        }
    }
}
