using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace DeskMate
{
    public sealed partial class PetWindow : Window
    {
        private readonly Studio app;
        private readonly PetSprite sprite = new PetSprite();
        public Image LiveSprite { get { return sprite; } }
        private readonly TextBlock words = new TextBlock();
        private readonly Border bubble = new Border();
        private readonly Forms.NotifyIcon tray = new Forms.NotifyIcon();
        private readonly Forms.ContextMenuStrip menu = new Forms.ContextMenuStrip();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly Random random = new Random();
        private readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        private readonly DispatcherTimer controllerTimer = new DispatcherTimer(DispatcherPriority.Background);
        private readonly Dictionary<string, BitmapSource[][]> art = new Dictionary<string, BitmapSource[][]>();
        private BitmapSource[][] frames;
        private Drawing.Icon trayIcon;
        private IntPtr handle;
        private Forms.ToolStripMenuItem visibilityItem, quietItem, topItem, musicItem;
        private Forms.ToolStripMenuItem outfitItem, uniformItem, stageItem, gothicItem, homeItem, chitogeUniformItem, chitogeBeachItem, paperPlaneItem;
        const string UniformLabel="月之森制服", StageLabel="红贝雷帽演出服", GothicLabel="哥特服", HomeLabel="居家运动服";
        private bool manuallyHidden, fullscreenHidden, pressing, dragging, disposed;
        private NativePoint pressPoint, pressWindow;
        private long effectUntil, speechUntil, ambientAt, shellCheckAt, pendingClickAt, nearbySince;
        private long shownSince;
        int beachGazeDirection=-1;
        private int row, currentRow = -1, currentFrame = -1;
        private string character, currentArtId;
        private double scale;
        private VisitScene visitor;
        private string noticePage = "notes";
        private const int Idle = 0, Right = 1, Leftward = 2, Wave = 3, Jump = 4, Miss = 5, Wait = 6, Work = 7, Review = 8;
        private static readonly int[] Counts = { 6, 8, 8, 4, 5, 8, 6, 6, 6, 8, 8 };
        private static readonly int[] FrameMs = { 360, 100, 100, 205, 142, 170, 265, 240, 250 };

        public PetWindow(Studio app)
        {
            this.app = app;
            Title = "桌面伙伴";
            AllowsTransparency = true;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            UseLayoutRounding = true;
            var panel = new Grid();
            Content = panel;
            sprite.Stretch = Stretch.Uniform;
            sprite.HorizontalAlignment = HorizontalAlignment.Center;
            sprite.VerticalAlignment = VerticalAlignment.Bottom;
            sprite.Cursor = Cursors.Hand;
            RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.HighQuality);
            sprite.ToolTip = "轻点打招呼 · 拖动换位置 · 右键或双击选工具";
            ToolTipService.SetInitialShowDelay(sprite, 1000);
            InstallAttachments(panel);
            panel.Children.Add(parkedProp);
            panel.Children.Add(parkedMusicGuitar);
            panel.Children.Add(sprite);
            InstallPerch(panel);

            bubble.Background = Ui.Color("#FCFFFFFF");
            bubble.BorderBrush = Ui.Color("#D8DFE7");
            bubble.BorderThickness = new Thickness(1);
            bubble.Padding = new Thickness(12, 8, 12, 8);
            bubble.CornerRadius = new CornerRadius(11, 11, 11, 4);
            bubble.VerticalAlignment = VerticalAlignment.Bottom;
            bubble.HorizontalAlignment = HorizontalAlignment.Center;
            bubble.IsHitTestVisible = false;
            bubble.Visibility = Visibility.Collapsed;
            words.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI");
            words.FontSize = 12.5;
            words.Foreground = Ui.Color(Ui.Ink);
            words.TextWrapping = TextWrapping.Wrap;
            words.TextTrimming = TextTrimming.CharacterEllipsis;
            words.MaxHeight = 60;
            bubble.Child = words;
            panel.Children.Add(bubble);

            BuildMenu();
            sprite.MouseLeftButtonDown += OnPress;
            sprite.MouseMove += OnMove;
            sprite.MouseLeftButtonUp += OnRelease;
            sprite.LostMouseCapture += delegate {
                if(IsKuroneko && !kuronekoOwnRelease)kuronekoClicks.Cancel();
                SampleControllerBeforeDrop();
                bool moved=dragging;pressing=dragging=false;
                PerchBadge(false);
                if(moved){FinishMovieDrag(clock.ElapsedMilliseconds);FinishDragMotion();}
            };
            sprite.MouseRightButtonUp += delegate(object sender, MouseButtonEventArgs args) {
                pendingClickAt = 0;
                ClearKuronekoMoment();
                OpenQuickMenu(true);
                args.Handled = true;
            };
            SourceInitialized += delegate {
                handle = new WindowInteropHelper(this).Handle;
                HwndSource.FromHwnd(handle).AddHook(HandleFlyoutInput);
                HwndSource.FromHwnd(handle).AddHook(HandleTypingInput);
                IsVisibleChanged+=delegate{ if(!IsVisible)ClearTypingPose(); SyncTypingInput(clock.ElapsedMilliseconds); };
                long style = GetStyle(handle, -20);
                SetStyle(handle, -20, (style | 0x08000000L | 0x80L) & ~0x40000L);
            };
            controllerTimer.Interval=TimeSpan.FromMilliseconds(ControllerIdle.PollMilliseconds);
            controllerTimer.Tick+=delegate {
                ProbeControllerYield(clock.ElapsedMilliseconds);
                SyncControllerTimer();
            };
            Loaded += delegate { PlaceSaved(); SyncControllerTimer(); };
            InstallKaraokeTracking();
            Closed += delegate { DisposeTray(); };
            timer.Interval = TimeSpan.FromMilliseconds(80);
            timer.Tick += Tick;
            RefreshRoutinePace();
            Sync();
            tray.Visible = true;
            timer.Start();
        }

        ContextMenu quickMenu;
        static readonly Lazy<ResourceDictionary> quickMenuTheme=new Lazy<ResourceDictionary>(delegate {
            using(var stream=typeof(PetWindow).Assembly.GetManifestResourceStream("DeskMate.QuickMenu.xaml"))
                return (ResourceDictionary)System.Windows.Markup.XamlReader.Load(stream);
        });
        void BuildMenu()
        {
            menu.ShowImageMargin=false;menu.ShowCheckMargin=true;menu.Font=new Drawing.Font("Microsoft YaHei UI",9);
            AddTray("番茄钟",delegate{app.Open("focus");});
            musicItem=AddTray("听音乐",delegate{app.Music.SetEnabled(musicItem.Checked);});
            musicItem.CheckOnClick=true;
            movieItem=AddTray("一起看电影",delegate{SetWatchMovies(movieItem.Checked);});
            movieItem.CheckOnClick=true;
            typingItem=AddTray("陪你打字",delegate{SetTypingCompanion(typingItem.Checked);});
            typingItem.CheckOnClick=true;
            movieStatusItem=AddTray(MovieWebStatus(),delegate{});movieStatusItem.Enabled=false;
            AddBedtimeTray();
            AddTray("便签",delegate{app.Open("notes");});
            AddTray("礼物",delegate{app.Open("gift");});
            paperPlaneItem=AddTray("纸飞机",QueuePaperPlane);
            outfitItem=new Forms.ToolStripMenuItem("换衣服");menu.Items.Add(outfitItem);
            uniformItem=new Forms.ToolStripMenuItem(UniformLabel,null,delegate{app.WearMutsumiOutfit("uniform");});
            stageItem=new Forms.ToolStripMenuItem(StageLabel,null,delegate{app.WearMutsumiOutfit("stage");});
            outfitItem.DropDownItems.Add(uniformItem);outfitItem.DropDownItems.Add(stageItem);
            gothicItem=new Forms.ToolStripMenuItem(GothicLabel,null,delegate{app.WearOutfit("kuroneko","gothic");});
            homeItem=new Forms.ToolStripMenuItem(HomeLabel,null,delegate{app.WearOutfit("kuroneko","home");});
            outfitItem.DropDownItems.Add(gothicItem);outfitItem.DropDownItems.Add(homeItem);
            chitogeUniformItem=new Forms.ToolStripMenuItem(ChitogeWardrobe.UniformLabel,null,delegate{app.WearOutfit(ChitogeWardrobe.Role,ChitogeWardrobe.Uniform);});
            chitogeBeachItem=new Forms.ToolStripMenuItem(ChitogeWardrobe.BeachLabel,null,delegate{app.WearOutfit(ChitogeWardrobe.Role,ChitogeWardrobe.Beach);});
            outfitItem.DropDownItems.Add(chitogeUniformItem);outfitItem.DropDownItems.Add(chitogeBeachItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            AddTray("伙伴设置",delegate{app.Open("settings");});
            var display=new Forms.ToolStripMenuItem("桌面");menu.Items.Add(display);
            quietItem=new Forms.ToolStripMenuItem("安静模式",null,delegate{ToggleQuiet();});
            topItem=new Forms.ToolStripMenuItem("保持置顶",null,delegate{ToggleTopmost();});
            display.DropDownItems.Add(quietItem);display.DropDownItems.Add(topItem);
            display.DropDownItems.Add("回到屏幕右下角",null,delegate{ClearWindowPerch(false);Reveal();PlaceDefault();RememberPosition();});
            leavePerchItem=new Forms.ToolStripMenuItem(LeavePerchText,null,delegate{RequestPerchExit();});
            display.DropDownItems.Add(leavePerchItem);
            visibilityItem=AddTray("收起桌宠",ToggleVisibility);
            AddTray("退出",delegate{app.Quit();});
            menu.Opening+=delegate{OpeningTool();UpdateMenu();};tray.ContextMenuStrip=menu;
            tray.MouseDoubleClick+=delegate(object sender,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Left)ShowQuickMenu();};
            tray.BalloonTipClicked+=delegate{
                if(noticePage!="notes" || !app.TakeReturnedPaper())app.Open(noticePage);
            };
        }
        Forms.ToolStripMenuItem AddTray(string label,Action click)
        {
            var item=new Forms.ToolStripMenuItem(label);item.Click+=delegate{click();};menu.Items.Add(item);return item;
        }
        public void ShowQuickMenu()
        {
            if(disposed || app.Exiting)return;
            Reveal();
            if(!IsLoaded){Dispatcher.BeginInvoke((Action)delegate{if(!disposed)OpenQuickMenu(false);},DispatcherPriority.Loaded);return;}
            OpenQuickMenu(false);
        }
        void OpenQuickMenu(bool atPointer,bool wardrobe=false,bool pairMenu=false,string pairGroup=null)
        {
            OpeningTool();
            if(quickMenu!=null)quickMenu.IsOpen=false;
            quickMenu=CreateOverlayMenu(wardrobe,pairMenu,pairGroup);quickMenu.PlacementTarget=sprite;
            quickMenu.Placement=atPointer?System.Windows.Controls.Primitives.PlacementMode.MousePoint:System.Windows.Controls.Primitives.PlacementMode.Left;
            quickMenu.IsOpen=true;
            quickMenu.Closed+=delegate { UpdateFlyoutDismissal(); };
            UpdateFlyoutDismissal();
        }
        ContextMenu CreateOverlayMenu(bool wardrobe=false,bool pairMenu=false,string pairGroup=null)
        {
            var popup=new ContextMenu{FontFamily=words.FontFamily,FontSize=13};
            var divider=new Separator();
            if(!SystemParameters.HighContrast)
            {
                var theme=quickMenuTheme.Value;
                popup.Style=(Style)theme[typeof(ContextMenu)];
                divider.Style=(Style)theme["MenuDivider"];
            }
            if(pairMenu)
            {
                AddOverlay(popup,pairGroup==null?"返回菜单":"返回双人互动","\uE72B",delegate{
                    if(pairGroup==null)QueueMenu(false);else QueuePairGroup(null);
                });
                popup.Items.Add(divider);
                var actions=PairMenuActions();
                if(IsBundledPair && pairGroup==null){
                    foreach(string g in new[]{"日常","亲密","场景","浴室"}){
                        string group=g;
                        int count=System.Linq.Enumerable.Count(actions,k=>PairMotion.Group(k)==group);
                        if(count>0)AddOverlay(popup,group+"动作（"+count+"）","\uE76C",delegate{QueuePairGroup(group);});
                    }
                }else foreach(string itemKey in actions){
                    string key=itemKey;
                    if(pairGroup!=null && PairMotion.Group(key)!=pairGroup)continue;
                    AddOverlay(popup,PairMotion.Label(key),"",delegate{QueuePairInteraction(key);});
                }
                return popup;
            }
            if(wardrobe && app.CanWearOutfits(character)){
                AddOverlay(popup,"换衣服","\uE72B",delegate{QueueMenu(false);});
                popup.Items.Add(divider);
                if(character=="kuroneko"){
                    AddOutfitChoice(popup,"gothic",GothicLabel);
                    AddOutfitChoice(popup,"home",HomeLabel);
                }else if(character==ChitogeWardrobe.Role){
                    AddOutfitChoice(popup,ChitogeWardrobe.Uniform,ChitogeWardrobe.UniformLabel);
                    AddOutfitChoice(popup,ChitogeWardrobe.Beach,ChitogeWardrobe.BeachLabel);
                }else{
                    AddOutfitChoice(popup,"uniform",UniformLabel);
                    AddOutfitChoice(popup,"stage",StageLabel);
                }
                return popup;
            }
            AddOverlay(popup,"番茄钟","\uE916",delegate{app.Open("focus");});
            var music=AddOverlay(popup,"听音乐","\uE8D6",null);
            music.IsCheckable=true;
            music.IsChecked=app.Data.SingAlongEnabled;
            RoutedEventHandler changeMusic=delegate {
                app.Music.SetEnabled(music.IsChecked);
                musicItem.Checked=music.IsChecked;
            };
            music.Checked+=changeMusic;
            music.Unchecked+=changeMusic;
            if(SupportsTyping){
                var typing=AddOverlay(popup,"陪你打字","\uE765",null);
                typing.IsCheckable=true;typing.IsChecked=app.Data.TypingCompanionEnabled;
                typing.Click+=delegate{SetTypingCompanion(typing.IsChecked);};
            }
            if(CanWatchMovie){
                var movies=AddOverlay(popup,"一起看电影","\uE714",null);
                movies.IsCheckable=true;movies.IsChecked=app.Data.WatchMoviesEnabled;
                RoutedEventHandler changed=delegate{SetWatchMovies(movies.IsChecked);movieItem.Checked=movies.IsChecked;};
                movies.Checked+=changed;movies.Unchecked+=changed;
                var movieStatus=AddOverlay(popup,MovieWebStatus(),"\uE946",null);movieStatus.IsEnabled=false;
                if(ShowingMovie)AddOverlay(popup,"结束本次陪看","\uE711",delegate{
                    CancelWatchMovie();movieCooldown=clock.ElapsedMilliseconds+10000;DrawFrame(Idle,0);});
            }
            AddBedtimeMenu(popup);
            if(PairMenuActions().Length>0)
                AddOverlay(popup,"双人互动","\uE8F2",delegate{
                    Dispatcher.BeginInvoke((Action)delegate{
                        if(!disposed && !app.Exiting)OpenQuickMenu(false,false,true);
                    },DispatcherPriority.Input);
                });
            AddOverlay(popup,"便签","\uE70B",delegate{app.Open("notes");});
            AddOverlay(popup,"礼物","\uE7B8",delegate{app.Open("gift");});
            if(SupportsPaperPlane && perchTarget==IntPtr.Zero)AddOverlay(popup,"纸飞机","\uE709",QueuePaperPlane);
            if(perchTarget!=IntPtr.Zero)AddOverlay(popup,LeavePerchText,"\uE72B",RequestPerchExit);
            if(app.CanWearOutfits(character))AddOverlay(popup,"换衣服","\uE790",delegate{QueueMenu(true);});
            popup.Items.Add(divider);
            AddOverlay(popup,"伙伴设置","\uE713",delegate{app.Open("settings");});
            AddOverlay(popup,"收起桌宠","\uE921",ToggleVisibility);
            AddOverlay(popup,"退出","\uE8BB",delegate{app.Quit();});
            return popup;
        }
        string[] PairMenuActions()
        {
            if(CompanionArchive.IsBuiltin(character))return new string[0];
            var result=new System.Collections.Generic.List<string>();
            foreach(string key in PairInteractions.Keys)
                if(ActionFrames(character,key)!=null)result.Add(key);
            if(IsBundledPair)foreach(var extra in PairMotion.Added)
                if(File.Exists(extra.PathToArt))result.Add(extra.Key);
            return result.ToArray();
        }
        void QueuePairGroup(string group)
        {
            Dispatcher.BeginInvoke((Action)delegate{
                if(!disposed && !app.Exiting && IsBundledPair)OpenQuickMenu(false,false,true,group);
            },DispatcherPriority.Input);
        }
        void QueuePairInteraction(string key)
        {
            string role=character;
            Dispatcher.BeginInvoke((Action)delegate{
                if(disposed || app.Exiting || role!=character || !IsVisible || dragging || pressing ||
                    visitor!=null || ShowingMovie || WalkingToMovie || app.Data.Quiet || perchAligned || controllerParked ||
                    (app.FocusActive && !app.FocusPaused))
                {
                    if(!disposed && IsVisible)Say("空闲时再一起玩吧。");
                    return;
                }
                if(System.Array.IndexOf(PairMenuActions(),key)<0)return;
                var extra=PairMotion.Find(key);
                if(extra!=null && extra.Scene){StartPairScene(extra);return;}
                if(BeginPerformance(key,false))ambientAt=NextAmbient();
            },DispatcherPriority.Input);
        }
        void QueueMenu(bool wardrobe)
        {
            // WPF dismisses the clicked menu after its Click handler. Replace it afterwards.
            Dispatcher.BeginInvoke((Action)delegate{if(!disposed && !app.Exiting)OpenQuickMenu(false,wardrobe);},DispatcherPriority.Input);
        }
        void AddOutfitChoice(ContextMenu popup,string outfit,string label)
        {
            string role=character;
            bool active=app.WornOutfit(role)==outfit;
            var choice=AddOverlay(popup,label,active?"\uE73E":"",delegate{app.WearOutfit(role,outfit);});
            System.Windows.Automation.AutomationProperties.SetHelpText(choice,active?"当前穿着":"换上"+label);
        }
        static MenuItem AddOverlay(ContextMenu owner,string label,string glyph,Action action)
        {
            var icon=Ui.Icon(glyph,14,"#455465");
            var item=new MenuItem{Header=label,Icon=icon};
            if(SystemParameters.HighContrast)icon.SetResourceReference(TextBlock.ForegroundProperty,SystemColors.MenuTextBrushKey);
            else item.Style=(Style)quickMenuTheme.Value[typeof(MenuItem)];
            if(action!=null)item.Click+=delegate{action();};
            owner.Items.Add(item);
            return item;
        }
        private void UpdateMenu()
        {
            UpdateBedtimeTray();
            visibilityItem.Text = manuallyHidden || fullscreenHidden ? "显示桌宠" : "收起桌宠";
            quietItem.Checked = app.Data.Quiet;
            topItem.Checked = app.Data.AlwaysOnTop;
            musicItem.Checked = app.Data.SingAlongEnabled;
            typingItem.Checked=app.Data.TypingCompanionEnabled;typingItem.Visible=SupportsTyping;
            movieItem.Checked=app.Data.WatchMoviesEnabled;movieItem.Visible=CanWatchMovie;movieStatusItem.Visible=CanWatchMovie;movieStatusItem.Text=MovieWebStatus();
            outfitItem.Visible=app.CanWearOutfits(character);
            uniformItem.Visible=stageItem.Visible=character=="mutsumi";
            chitogeUniformItem.Visible=chitogeBeachItem.Visible=character==ChitogeWardrobe.Role && app.CanWearOutfits(character);
            chitogeBeachItem.Checked=app.WornOutfit(character)==ChitogeWardrobe.Beach;
            chitogeUniformItem.Checked=!chitogeBeachItem.Checked;
            gothicItem.Visible=homeItem.Visible=character=="kuroneko" && app.HasKuronekoHomeOutfit;
            gothicItem.Checked=app.Data.KuronekoOutfit!="home";homeItem.Checked=!gothicItem.Checked;
            paperPlaneItem.Visible=SupportsPaperPlane && perchTarget==IntPtr.Zero;
            leavePerchItem.Visible=perchTarget!=IntPtr.Zero;
            uniformItem.Checked=app.Data.MutsumiOutfit!="stage";stageItem.Checked=!uniformItem.Checked;
        }

        private void ToggleQuiet() { app.Data.Quiet = !app.Data.Quiet; app.Save(); Sync(); }
        private void ToggleTopmost() { app.Data.AlwaysOnTop = !app.Data.AlwaysOnTop; app.Save(); Sync(); }

        private void ToggleVisibility()
        {
            if (manuallyHidden || fullscreenHidden) { Reveal(); return; }
            StopWindowHide(true);
            manuallyHidden = true;
            StopBedtime(false);
            EndDesktopScene(true);
            pendingClickAt = 0;
            EndVisit();
            ForgetPerformance();
            Hide();
        }

        public void Reveal()
        {
            StopWindowHide(true);
            manuallyHidden = fullscreenHidden = false;
            if(perchTarget!=IntPtr.Zero)UpdatePerch();
            if (!IsVisible && !perchCovered) Show();
            if (handle != IntPtr.Zero) ClampCurrent();
        }

        public void Sync()
        {
            Topmost = perchAligned || app.Data.AlwaysOnTop;
            var newScale = app.CompanionScaleFor(app.Data.Character);
            if (scale != newScale)
            {
                StopBedtime(false);
                StopWindowHide(true);
                StopPaperPlane();
                EndVisit();
                scale = newScale;
                sprite.Width = 152 * scale;
                sprite.Height = sprite.Width * 208 / 192;
                parkedProp.Width=sprite.Width;parkedProp.Height=sprite.Height;
                parkedMusicGuitar.Width=sprite.Width;parkedMusicGuitar.Height=sprite.Height;
                Width = Math.Max(sprite.Width + 2 * AttachmentGutter(), 222);
                Height = sprite.Height + 84;
                bubble.MaxWidth = Width - 14;
                bubble.Margin = new Thickness(0, 0, 0, sprite.Height - 3);
                if (handle != IntPtr.Zero) Dispatcher.BeginInvoke((Action)ClampCurrent, DispatcherPriority.Loaded);
            }
            string wanted = app.Data.Character;
            string wantedArt=app.CharacterArtId(wanted);
            if(visitor!=null && visitor.GuestArtId!=app.CharacterArtId(visitor.Guest))EndVisit();
            if (character != wanted || currentArtId != wantedArt)
            {
                StopBedtime(false);
                CancelWatchMovie();
                StopWindowHide(true);
                PlanHide(clock.ElapsedMilliseconds,true);
                StopPaperPlane();
                EndDesktopScene(false);
                ScheduleDesktopScene(true);
                ClearWindowPerch(true);
                EndVisit();
                StopSongMovement();
                if(pressing || dragging){pressing=dragging=false;sprite.ReleaseMouseCapture();}
                pendingClickAt=nearbySince=0;beachGazeDirection=-1;
                ForgetPerformance();
                ReleaseCharacterActions(currentArtId);
                ResetKuroneko();
                if (currentArtId != null && currentArtId != "rem" && currentArtId != "kurisu") art.Remove(currentArtId);
                ClearTypingPose();
                beachChangeAt=-1;beachPressed=false;ResetBeachBasket(clock.ElapsedMilliseconds);
                character = wanted;
                currentArtId=wantedArt;
                ResetUmaru(clock.ElapsedMilliseconds);
                sprite.SetCharacterAlphaHit(character=="kuroneko" || character==UmaruPack.Role || BeachMotionReady(currentArtId));
                sprite.ToolTip=IsKuroneko?"单击黑猫的发饰、领口、袖口或手 · 坐在窗沿时可以点击鞋尖":"轻点打招呼 · 拖动换位置 · 右键或双击选工具";
                frames = LoadArt(wanted);
                currentFrame = currentRow = -1;
                row = Idle;
                effectUntil = 0;
                bubble.Visibility = Visibility.Collapsed;
                DrawFrame(Idle, 0);
                SetTrayIcon();
                if(IsKuronekoHome)ambientAt=clock.ElapsedMilliseconds+17500;
            }
#if DESKATELIER_PREVIEW
            tray.Text = app.CharacterName + " · 窗边手记试用版";
#else
            tray.Text = app.CharacterName + " · 桌面伙伴";
#endif
            if (visitor != null) visitor.Layer.Topmost = Topmost;
            if (app.Data.Quiet) bubble.Visibility = Visibility.Collapsed;
            if(app.Data.Quiet){EndIndependentVisit();ForgetPerformance();}
            if(schedulePace!=app.Data.ActivityPace)RefreshRoutinePace();
            if (!app.Data.HideFullscreen && fullscreenHidden)
            {
                fullscreenHidden = false;
                if (!manuallyHidden) Show();
            }
            SyncTypingInput(clock.ElapsedMilliseconds);
            UpdateMenu();
            PositionAttachments();
            RefreshKaraokeOverlay();
        }

        internal BitmapSource[][] AnimationFrames(string key) { return LoadArt(key); }

        private BitmapSource[][] LoadArt(string key, bool exactArt=false)
        {
            if(!exactArt)key=app.CharacterArtId(key);
            BitmapSource[][] result;
            if (art.TryGetValue(key, out result)) return result;
            if(Studio.HasChitogeBeachPreview && ChitogeWardrobe.IsBeach(key) && !BeachMotionReady(key))
                return art[key]=BeachStill(key);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(app.Asset(key + ".png"), UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            int rows = bitmap.PixelHeight * 192 / (bitmap.PixelWidth / 8 * 208);
            if ((rows != 9 && rows != 11) || bitmap.PixelWidth % 8 != 0 || bitmap.PixelHeight % rows != 0)
                throw new InvalidDataException("桌宠图集尺寸不正确：" + key);
            int w = bitmap.PixelWidth / 8, h = bitmap.PixelHeight / rows;
            result = new BitmapSource[rows][];
            for (int y = 0; y < rows; y++)
            {
                result[y] = new BitmapSource[Counts[y]];
                for (int x = 0; x < result[y].Length; x++)
                {
                    var frame = new CroppedBitmap(bitmap, new Int32Rect(x * w, y * h, w, h));
                    frame.Freeze();
                    result[y][x] = frame;
                }
            }
            art[key] = result;
            return result;
        }

        private void DrawFrame(int state, int index)
        {
            if (frames == null || (currentRow == state && currentFrame == index)) return;
            currentRow = state;
            currentFrame = index;
            PresentFrame(frames[state][index]);
        }

        private void SetTrayIcon()
        {
            var encode = new PngBitmapEncoder();
            encode.Frames.Add(BitmapFrame.Create(frames[Idle][0]));
            using (var stream = new MemoryStream())
            {
                encode.Save(stream);
                stream.Position = 0;
                using (var original = new Drawing.Bitmap(stream))
                using (var miniature = new Drawing.Bitmap(original, 32, 32))
                {
                    IntPtr icon = miniature.GetHicon();
                    try
                    {
                        var previous = trayIcon;
                        using (Drawing.Icon borrowed = Drawing.Icon.FromHandle(icon))
                            trayIcon = (Drawing.Icon)borrowed.Clone();
                        tray.Icon = trayIcon;
                        if (previous != null) previous.Dispose();
                    }
                    finally { DestroyIcon(icon); }
                }
            }
        }

        bool kuronekoDeskPressInScene;
        private void OnPress(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            if(FoundHidingPet())return;
            StopPaperPlane();
            var part=FindKuronekoHit(e.GetPosition(sprite));
            kuronekoDeskPressInScene=IsKuroneko && ShowingDesktopScene;
            if(part.Target==KuronekoTarget.None && !kuronekoDeskPressInScene) EndDesktopScene(true);
            if (e.ClickCount >= 2)
            {
                pendingClickAt = 0;
                EndDesktopScene(true);
                kuronekoDeskPressInScene=false;
                ClearKuronekoMoment();
                app.Open("home");
                return;
            }
            NativeRect r;
            if (!GetCursorPos(out pressPoint) || !GetWindowRect(handle, out r)) return;
            pressWindow.X = r.Left;
            pressWindow.Y = r.Top;
            dragging = false;
            pressing = sprite.CaptureMouse();
            beachPressed=pressing && BeachPreviewHit(e);
            if(IsKuroneko){if(pressing)kuronekoClicks.Begin(part);else kuronekoClicks.Cancel();}
        }

        private void OnMove(object sender, MouseEventArgs e)
        {
            if (!pressing || beachChangeAt>=0) return;
            NativePoint p;
            if (!GetCursorPos(out p)) return;
            UpdateDrag(p.X-pressPoint.X,p.Y-pressPoint.Y);
        }
        private void UpdateDrag(int dx,int dy)
        {
            if (!dragging && Math.Abs(dx) + Math.Abs(dy) < 6) return;
            if (!dragging)
            {
                if(IsKuroneko)EndDesktopScene(false);
                ClearKuronekoMoment();
                ClearWindowPerch(false);
                lastDropProbe=-1000;
                lastDropAvailable=false;
                EndVisit();
                dragging=true;
                ClaimControllerPosition();
                SuspendBeachBasket(clock.ElapsedMilliseconds);
                InterruptMovieWalkForDrag();
                BeginDragMotion();
                MeasurePerchDragContact();
                InterruptPerformance();
                pendingClickAt=0;bubble.Visibility=Visibility.Collapsed;
            }
            UpdateDragMotion(dx,dy);
            Position(pressWindow.X + dx, pressWindow.Y + dy);
            PerchBadge(TryPerchDrop(false));
        }

        private void OnRelease(object sender, MouseButtonEventArgs e)
        {
            if (!pressing) return;
            bool deskScenePress=kuronekoDeskPressInScene;
            kuronekoDeskPressInScene=false;
            bool moved = dragging;
            SampleControllerBeforeDrop();
            pressing = dragging = false;
            kuronekoOwnRelease=true;
            try{sprite.ReleaseMouseCapture();}finally{kuronekoOwnRelease=false;}
            bool special=false;
            bool beachToggle=!moved && beachPressed && HasBeachPreview && beachChangeAt<0;
            beachPressed=false;
            if(beachToggle){StartBeachChange(clock.ElapsedMilliseconds);e.Handled=true;return;}
            if(StaticBeach || beachChangeAt>=0){
                if(moved){PerchBadge(false);carriedPose=null;FinishDragMotion();}
                pendingClickAt=0;e.Handled=true;return;
            }
            if(IsKuroneko && !moved)
            {
                special=kuronekoClicks.End(FindKuronekoHit(e.GetPosition(sprite)),clock.ElapsedMilliseconds,Forms.SystemInformation.DoubleClickTime,
                    kuronekoStory.Beat==ManuscriptBeat.Offer?kuronekoStory.Until:long.MaxValue);
                if(special)pendingClickAt=0;
            }
            if (moved)
            {
                PerchBadge(false);
                FinishMovieDrag(clock.ElapsedMilliseconds);
                if(!TryPerchDrop(true))FinishDragMotion();
                else { carriedPose=null;ClearBridge(); }
            }
            else if(!perchAligned && !special && !deskScenePress){RememberUmaruTouch(e.GetPosition(sprite));pendingClickAt = clock.ElapsedMilliseconds + Forms.SystemInformation.DoubleClickTime;}
            e.Handled = true;
        }

        private void SetEffect(int newRow, int duration)
        {
            umaruActionAt=-1;
            if(perchAligned)return;
            EndDesktopScene(false);
            InterruptPerformance();
            row = newRow;
            shownSince = clock.ElapsedMilliseconds;
            effectUntil = shownSince + duration;
            DrawFrame(row, 0);
        }

        public void React(string action, string text)
        {
            if(InBedtime){bedsideTime.RequestWake(clock.ElapsedMilliseconds);return;}
            if(perchAligned)return;
            if(action=="pet" && QueueUmaruTouch()){if(!app.Data.Quiet)Say(text);return;}
            string part=action=="tea"?"tea":action=="game"?"game":action=="focus"||action=="study"||action=="work"?"focus":
                action=="rest"?"rest":null;
            if(part=="focus")EndIndependentVisit();
            if (part!=null && visitor==null && BeginPerformance(part,false))
            {
                ambientAt=NextAmbient();if(!app.Data.Quiet)Say(text);return;
            }
            int use = Wave;
            switch ((action ?? "").ToLowerInvariant())
            {
                case "focus": case "work": case "running": case "study": use = Work; break;
                case "tea": case "read": case "review": case "note": case "gift": use = Review; break;
                case "success": case "jump": case "jumping": case "win": case "finish": use = Jump; break;
                case "miss": case "lose": case "failed": use = Miss; break;
                case "wait": case "waiting": case "rest": use = Wait; break;
                case "idle": use = Idle; break;
            }
            SetEffect(use, Counts[use] * FrameMs[use] * (use == Jump || use == Miss ? 1 : 2));
            ambientAt = NextAmbient();
            if (!app.Data.Quiet) Say(text);
        }

        public void Notice(string text)
        {
            if (disposed || string.IsNullOrWhiteSpace(text)) return;
            noticePage = text.Contains("便签") ? "notes" : text.Contains("专注") ? "focus" : "home";
            tray.ShowBalloonTip(6000, app.CharacterName + "的提醒", text, Forms.ToolTipIcon.Info);
            if (IsVisible) { SetEffect(Wait, 2700); Say(text); }
        }

        private void Say(string text)
        {
            if (perchAligned || string.IsNullOrWhiteSpace(text)) return;
            words.Text = text;
            speechUntil = clock.ElapsedMilliseconds + Math.Max(3400, Math.Min(8500, 1100 + text.Length * 190L));
            bubble.Visibility = Visibility.Visible;
        }

        void SyncControllerTimer()
        {
            bool enabled=!disposed && handle!=IntPtr.Zero && (controllerYieldEnabled || controllerParked || controllerSettleMonitor!=IntPtr.Zero);
            if(controllerTimer.IsEnabled!=enabled)controllerTimer.IsEnabled=enabled;
        }

        void ExpireSpeech(long now)
        {
            if(now>=speechUntil && bubble.Visibility==Visibility.Visible)bubble.Visibility=Visibility.Collapsed;
        }

        bool ConsumePetClick(long now)
        {
            if(pendingClickAt<=0 || now<pendingClickAt)return false;
            pendingClickAt=0;
            app.Interact("pet");
            return true;
        }

        void RefreshFullscreenVisibility(long now)
        {
            shellCheckAt = now + 1450;
            bool hide = app.Data.HideFullscreen && IsOtherFullscreen();
            if (hide == fullscreenHidden) return;
            fullscreenHidden = hide;
            if (manuallyHidden) return;
            if (hide) { StopBedtime(false); EndDesktopScene(true); EndVisit(); Hide(); }
            else if (!perchCovered) Show();
        }

        private void Tick(object sender, EventArgs e)
        {
            long now = clock.ElapsedMilliseconds;
            umaruTicked=false;
            try { TickCore(now); } finally { AdvanceUmaruPause(now); }
        }

        private void TickCore(long now)
        {
            if(worldTick!=0 && now-worldTick>12000){StopWindowHide(true);CancelCatCameo();ClearKuronekoMoment();EndDesktopScene(true);ForgetPerformance();EndVisit();RefreshRoutinePace();}
            worldTick=now;
            if(interrupted!=null && now-interrupted.InterruptedAt>MaxInterruption.TotalMilliseconds)
            {interrupted=null;parkedProp.Source=null;}
            if (now >= shellCheckAt && !pressing)
            {
                RefreshFullscreenVisibility(now);
                if (IsVisible && !pressing && !WalkingToMovie) ClampCurrent();
            }
            if(TickPairScene(now))return;
            if(StaticBeach || beachChangeAt>=0){
                var step=TimeSpan.FromMilliseconds(34);
                if(timer.Interval!=step)timer.Interval=step;
                TickBeachPreview(now);return;
            }
            if(controllerParked && !pressing && !dragging) {
                var step=TimeSpan.FromMilliseconds(IsVisible?80:700);
                if(timer.Interval!=step)timer.Interval=step;
                ExpireSpeech(now);
                if(!IsVisible){pendingClickAt=0;return;}
                ConsumePetClick(now);
                // Keep direct, short reactions alive without restarting autonomous motion.
                int shown=now<effectUntil?row:Idle;
                long age=shown==Idle?now:Math.Max(0,now-shownSince);
                DrawFrame(shown,(int)(age/FrameMs[shown]%Counts[shown]));
                return;
            }
            if(TickBedtime(now)) {
                SuspendBeachBasket(now);
                var step=TimeSpan.FromMilliseconds(BedtimeHasMotion?17:80);
                if(timer.Interval!=step)timer.Interval=step;
                return;
            }
            var ordinary=TimeSpan.FromMilliseconds(!IsVisible ? 700 : visitor != null || ShowingDesktopScene || WalkingToMovie || ShowingMovie ||
                ShowingCatCameo || typingShowing || hideScene!=null || (IsKuroneko && kuronekoClip!=null) ||
                (ShowingSteveMining && focusCue.Pending) ? 34 : 80);
            if(timer.Interval!=ordinary)timer.Interval=ordinary;
            SyncTypingInput(now);
            if(typingShowing && !CanRenderTyping(now))ClearTypingPose();
            RefreshKaraokeOverlay();
            if(dragging){DrawDragMotion(now);return;}
            if(TickWatchMovie(now)){SuspendBeachBasket(now);ClearTypingPose();return;}
            if (!IsVisible) { StopWindowHide(true);CancelCatCameo();ClearKuronekoMoment(); PresentFocusCompanion(now,false); EndDesktopScene(true); EndVisit(); ForgetPerformance();ambientAt=now+16000; nearbySince = 0; pendingClickAt = 0; return; }
            if(HasBeachPreview && (app.Data.Quiet || !IsVisible || perchAligned || pressing && !beachPressed ||
                dragging || app.FocusActive || MusicPlaying || PaperPlaneActive || visitor!=null || activePoses!=null ||
                typingShowing || ShowingDesktopScene || hideScene!=null || ToolOpen()))SuspendBeachBasket(now);
            // The perch timer owns the sprite while seated. Ordinary idle and
            // transient prop animations must not fight over the same image.
            if(perchAligned){CancelCatCameo();return;}
            if(PaperPlaneActive){CancelCatCameo();if(now>=speechUntil)bubble.Visibility=Visibility.Collapsed;return;}
            if(AdvanceCatCameo(now))return;
            if(RenderWindowHide(now) || RenderKuroneko(now,false,false))return;
            if(AdvanceDesktopScene(now))return;
            parkedProp.Visibility=interrupted!=null && interrupted.Bridge=="guitarbridge" && (PlayingGuitarToMusic || MusicPaperGuitar)
                ?Visibility.Hidden:Visibility.Visible;
            if(AdvanceBridge(now))return;
            ExpireSpeech(now);
            if (ConsumePetClick(now))
            {
                if(character=="chitoge" && !app.Data.Quiet && visitor==null && !app.FocusActive && !MusicPlaying)BeginPerformance("chitogetap",false);
            }
            if(visitor!=null && visitor.Independent && (app.Data.Quiet || (app.Music!=null && app.Music.Playing) || (lyricPlaying && lyricLine.Length>0) ||
                (app.FocusActive && !app.FocusPaused)))EndIndependentVisit();
            if (visitor != null) {UpdateVisit(now);if(visitor!=null && (visitor.Duet!=null || (visitor.Phase==2 && visitor.HostTea!=null)))return;}
            if(visitor==null && activePoses!=null && !dragging)
            {
                bool yieldingToFocus=app.FocusActive && HasFocusCostume && app.Desk!=null && app.Desk.CurrentTool=="focus" &&
                    (quickMenu==null || !quickMenu.IsOpen) && !menu.Visible;
                if(independentPerformance && (app.Data.Quiet || MusicPlaying || (ToolOpen() && !yieldingToFocus) ||
                    (app.FocusActive && !app.FocusPaused && !HasFocusCostume && performance!="focus"))){
                    InterruptPerformance(PlayingGuitarToMusic);if(AdvanceBridge(now))return;
                }
                else if(AdvancePerformance(now))return;
            }
            if (PresentFocusCompanion(now,now>=effectUntil))return;
            if(typingShowing && RenderTypingPose(now))return;
            if (TryUmaruTransition(now))return;
            if (visitor == null && !dragging && now >= effectUntil)
            {
                if (row != Idle) SetEffect(Idle, 0);
                if (!pressing && PlayingGuitarToMusic && TakeStandingGuitar("musicpickup")) return;
                if (!pressing && (AnimateKaraoke(now) || TryUmaruMusic(now))) return;
                if(ResumePerformance(now))return;
                if(RenderBeachBasket(now,!pressing && !app.Data.Quiet && !app.FocusActive && !MusicPlaying &&
                    !ToolOpen() && row==Idle))return;
                if(!dragging && !pressing && !kuronekoClicks.HasPending && (TryStartWindowHide(now) || TryStartCatCameo(now) || TryStartDesktopScene(now)))return;
                if (!MusicPlaying && now >= ambientAt && !pressing && !kuronekoClicks.HasPending) {Ambient();if(activePoses!=null || visitor!=null)return;}
                if (row == Idle && !pressing && TryLook(now)) return;
            }
            int frame = (int)(((now - shownSince) / FrameMs[row]) % Counts[row]);
            DrawFrame(row, Math.Max(0, frame));
        }

        private bool IsPointerNearPet()
        {
            NativePoint p;
            if(!sprite.IsVisible || !GetCursorPos(out p))return false;
            Point center=sprite.PointToScreen(new Point(sprite.ActualWidth*.5,sprite.ActualHeight*.48));
            Point edge=sprite.PointToScreen(new Point(sprite.ActualWidth,sprite.ActualHeight*.48));
            double radius=Math.Max(32,(edge.X-center.X)*1.8);
            double dx=p.X-center.X,dy=p.Y-center.Y;
            return dx*dx+dy*dy<radius*radius;
        }
        private bool TryLook(long now)
        {
            if (frames.Length < 11) return false;
            NativePoint p;
            if (!GetCursorPos(out p) || !sprite.IsVisible) return false;
            bool beach = BeachMotionReady(currentArtId);
            Point eye = sprite.PointToScreen(new Point(sprite.ActualWidth*(beach?BeachWindowMotion.EyeX(currentArtId):.50),
                sprite.ActualHeight*(beach?BeachWindowMotion.EyeY(currentArtId):currentArtId==UmaruPack.HomeArt?.58:currentArtId==UmaruPack.OutsideArt?.22:.37)));
            double dx = p.X - eye.X, dy = p.Y - eye.Y;
            if(IsKuroneko || IsKuronekoHome)
            {
                bool canLook=IsKuroneko?KuronekoMayInteract() && !kuronekoClicks.HasPending:
                    IsVisible && !manuallyHidden && !fullscreenHidden && !app.Data.Quiet && !app.FocusActive &&
                    !perchAligned && !MusicPlaying && !PerformingPaper && !dragging && visitor==null && !KuronekoToolsOpen() && bridgeKind==null;
                int look=kuronekoGaze.Look(now,dx,dy,sprite.ActualWidth,canLook);
                if(look<0)return false;
                DrawFrame(9+look/8,look%8);
                return true;
            }
            double distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance < 24 || distance > Math.Max(105, sprite.ActualWidth * 1.45))
            { nearbySince = 0; beachGazeDirection=-1; return false; }
            if (nearbySince == 0) nearbySince = now;
            long dwell = now - nearbySince;
            if (dwell < 300 || dwell > 3300) return false;
            int angle = ((int)Math.Round(Math.Atan2(dx, -dy) * 8 / Math.PI) + 16) % 16;
            if(beach){
                angle=beachGazeDirection=BeachWindowMotion.GazeSector(dx,dy,beachGazeDirection);
                if(angle<0)return false;
            }
            DrawFrame(9 + angle / 8, angle % 8);
            return true;
        }

        private void PlaceSaved()
        {
            double x = app.Data.PetX, y = app.Data.PetY;
            if (double.IsNaN(x) || double.IsNaN(y) || double.IsInfinity(x) || double.IsInfinity(y) ||
                Math.Abs(x) > 100000 || Math.Abs(y) > 100000) PlaceDefault();
            else { Position((int)x, (int)y); ClampCurrent(); }
        }

        private void PlaceDefault()
        {
            NativeRect r;
            if (!GetWindowRect(handle, out r)) return;
            var area = Forms.Screen.PrimaryScreen.WorkingArea;
            Position(area.Right - (r.Right - r.Left) - 26, area.Bottom - (r.Bottom - r.Top) - 14);
            ClampCurrent();
        }

        private void ClampCurrent()
        {
            if (handle == IntPtr.Zero || perchAligned) return;
            NativeRect r;
            if (!GetWindowRect(handle, out r)) return;
            NativeMonitor monitor = new NativeMonitor();
            monitor.Size = Marshal.SizeOf(typeof(NativeMonitor));
            if (!GetMonitorInfo(MonitorFromWindow(handle, 2), ref monitor)) return;
            int x = Math.Max(monitor.Work.Left, Math.Min(r.Left, monitor.Work.Right - (r.Right - r.Left)));
            int y = Math.Max(monitor.Work.Top, Math.Min(r.Top, monitor.Work.Bottom - (r.Bottom - r.Top)));
            if (r.Left != x || r.Top != y) Position(x, y);
        }

        private void Position(int x, int y)
        {
            if (handle != IntPtr.Zero) SetWindowPos(handle, IntPtr.Zero, x, y, 0, 0, 0x1 | 0x4 | 0x10);
        }

        private void RememberPosition()
        {
            NativeRect r;
            if (!GetWindowRect(handle, out r)) return;
            app.Data.PetX = r.Left;
            app.Data.PetY = r.Top;
            app.Save();
        }

        // This short-lived, click-through window only covers the two sprites and their walking path.
        private sealed class VisitScene
        {
            public string Guest,GuestArtId;
            public Window Layer;
            public IntPtr Handle;
            public Image Actor;
            public BitmapSource[] HostTea,GuestTea,GuestSteps,GuestLeftSteps,HostSteps;
            public readonly Dictionary<BitmapSource,BitmapSource> Flips=new Dictionary<BitmapSource,BitmapSource>();
            public BitmapSource[][] Art;
            public DuetScene Duet;
            public long Since;
            public bool Independent;
            public double Side,HostSpriteTop,GuestSpriteTop;
            public int Phase = -1;
        }

        public void Visit(){StartVisit(false);}
        private void StartVisit(bool independent)
        {
            if (disposed || visitor != null) return;
            InterruptPerformance();
            Reveal();
            if (handle == IntPtr.Zero) return;
            NativeRect r;
            NativeMonitor mon = new NativeMonitor { Size = Marshal.SizeOf(typeof(NativeMonitor)) };
            if (!GetWindowRect(handle, out r) || r.Left>=r.Right || !GetMonitorInfo(MonitorFromWindow(handle, 2), ref mon)) return;
            double center = (r.Left + r.Right) * .5;
            double side=center - mon.Work.Left > mon.Work.Right - center ? -1 : 1;
            var duet=independent?PrepareDuet(side):null;
            string guest=duet!=null?duet.Guest:character=="rem"?"kurisu":"rem";
            double guestWidth=152*app.CompanionScaleFor(guest);
            double guestHeight=guestWidth*208/192;
            var scene = new VisitScene {
                Guest=guest,GuestArtId=app.CharacterArtId(guest),
                Actor = new Image { Width = guestWidth, Height = guestHeight, Stretch = Stretch.Fill },
                Art = LoadArt(guest),Duet=duet,
                GuestSteps=ActionFrames(guest,"turnstep"),HostSteps=duet!=null && character=="steve"?ActionFrames(character,"turnstep"):null,
                HostTea=duet==null?ActionFrames(character,"tea"):null,GuestTea=duet==null?ActionFrames(guest,"tea"):null,
                Since = clock.ElapsedMilliseconds, Independent=independent,
                Side = side
            };
            if(guest=="mutsumi")scene.GuestLeftSteps=MutsumiLeftSteps(scene.Art);
            var canvas = new Canvas { IsHitTestVisible = false };
            RenderOptions.SetBitmapScalingMode(scene.Actor, BitmapScalingMode.HighQuality);
            canvas.Children.Add(scene.Actor);
            if(duet!=null)canvas.Children.Add(duet.Prop);
            scene.Layer = new Window {
                Width = Math.Min((mon.Work.Right-mon.Work.Left)*Width/(r.Right-r.Left),
                    VisitLayout.LayerWidth(sprite.Width,guestWidth)),
                Height = Math.Max(sprite.Height,guestHeight),
                Background = Brushes.Transparent, Content = canvas, AllowsTransparency = true,
                WindowStyle = WindowStyle.None, ShowInTaskbar = false, ShowActivated = false,
                ResizeMode = ResizeMode.NoResize, Topmost = Topmost, Focusable = false,
                IsHitTestVisible = false, WindowStartupLocation = WindowStartupLocation.Manual,
                Title = "桌边来客",Owner=this
            };
            scene.Layer.SourceInitialized += delegate {
                scene.Handle = new WindowInteropHelper(scene.Layer).Handle;
                SetStyle(scene.Handle, -20, (GetStyle(scene.Handle, -20) | 0x080000A0L) & ~0x40000L);
            };
            visitor = scene;
            scene.Layer.Show();
            UpdateVisit(scene.Since);
            if(character=="mutsumi" && duet!=null && duet.MutsumiPhrase!=null && TakeStandingGuitar("musicpickup"))
                scene.Since=BridgeEnd;
        }

        private static double Smooth(double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        private void UpdateVisit(long now)
        {
            VisitScene scene = visitor;
            if (scene == null) return;
            double t = (now - scene.Since) / 1000.0;
            if (t >= 14.3) { CompleteVisit(scene);EndVisit(); SetEffect(Idle, 0); return; }
            NativeRect host, layer;
            NativeMonitor mon = new NativeMonitor { Size = Marshal.SizeOf(typeof(NativeMonitor)) };
            if (!GetWindowRect(handle, out host) || !GetWindowRect(scene.Handle, out layer) ||
                !GetMonitorInfo(MonitorFromWindow(handle, 2), ref mon)) return;
            double pixelRatio = (host.Right - host.Left) / Width;
            if (pixelRatio <= 0) return;
            int windowW = layer.Right - layer.Left, windowH = layer.Bottom - layer.Top;
            double cx = (host.Left + host.Right) * .5;
            int x = (int)Math.Round(cx - (scene.Side < 0 ? windowW - sprite.Width * .54 * pixelRatio : sprite.Width * .54 * pixelRatio));
            x = Math.Max(mon.Work.Left, Math.Min(x, mon.Work.Right - windowW));
            int y = host.Bottom - windowH + (int)Math.Round(VisitLayout.BottomExtension(sprite.Height,scene.Actor.Height)*pixelRatio);
            scene.HostSpriteTop=(host.Bottom-y)/pixelRatio-sprite.Height;
            scene.GuestSpriteTop=VisitLayout.GuestTop(scene.HostSpriteTop,sprite.Height,scene.Actor.Height);
            Canvas.SetTop(scene.Actor,scene.GuestSpriteTop);
            if (layer.Left != x || layer.Top != y)
                SetWindowPos(scene.Handle, IntPtr.Zero, x, y, 0, 0, 0x1 | 0x4 | 0x10);
            double hostCenter = (cx - x) / pixelRatio;
            double free = scene.Side < 0 ? hostCenter : windowW / pixelRatio - hostCenter;
            double pairWidth=VisitLayout.PairWidth(sprite.Width,scene.Actor.Width);
            double far = Math.Max(0, Math.Min(pairWidth * 1.68, free - scene.Actor.Width * .5));
            double near = Math.Min(pairWidth * .62, far * .82);
            if(scene.Duet!=null){UpdateDuet(scene,t,hostCenter,near,far);return;}
            double path = t < 3 ? 1 - Smooth(t / 3) : t > 11.1 ? Smooth((t - 11.1) / 3.2) : 0;
            double guestCenter = hostCenter + scene.Side * (near + (far - near) * path);
            Canvas.SetLeft(scene.Actor, guestCenter - scene.Actor.Width / 2);
            scene.Actor.Opacity = Math.Min(Smooth(t / .55), Smooth((14.3 - t) / .65));
            int phase = t < 3 ? 0 : t < 5 ? 1 : t < 10.2 ? 2 : t < 11.1 ? 3 : 4;
            if (phase != scene.Phase)
            {
                scene.Phase = phase;
                bool rem = character == "rem";
                switch (phase)
                {
                    case 0: SetEffect(character=="steve"?Idle:Wait, 3200); break;
                    case 1:
                        SetEffect(character=="steve"?Idle:Wave, 2100);
                        if (!app.Data.Quiet)
                        {
                            switch(character) {
                                case "rem": Say("红莉栖小姐，刚好泡了茶。");break;
                                case "kurisu": Say("蕾姆？来得正好，实验告一段落了。");break;
                                case "hitori": Say("蕾姆……要听我刚练好的那一小段吗？");break;
                                case "mutsumi": Say("蕾姆，茶泡好了。");break;
                                case "steve": Say("蕾姆，一起歇一会儿吧。");break;
                                default: Say("蕾姆，来窗边一起坐坐吧。");break;
                            }
                        }
                        break;
                    case 2: SetEffect(character=="steve"?Idle:Review, 3300); break;
                    case 3: case 4:
                        SetEffect(character=="steve"?Idle:Wave, 2200);
                        if (phase == 3 && !app.Data.Quiet) Say(character=="mutsumi"?"……下次见。":character=="steve"?"下次见。":rem ? "下次见，杯子放这里就好。" : "茶很好喝。下次换我请你。");
                        break;
                }
            }
            int guestState = phase == 0 ? (scene.Side < 0 ? Right : Leftward) : phase == 4 ?
                (scene.Side < 0 ? Leftward : Right) : phase == 2 ? Review : Wave;
            int frame = ((int)(t * 1000 / FrameMs[guestState])) % Counts[guestState];
            scene.Actor.Source = phase==0 || phase==4
                ?StepFrame(scene,false,phase==0?-scene.Side:scene.Side,phase==0?t:t-11.1,phase==0?3:3.2)
                :scene.Art[guestState][frame];
            if (phase == 2)
            {
                var score=ActionScore.For("tea");
                long beat=(long)((t-5)*1000);
                if(scene.HostTea!=null)ShowPose(scene.HostTea[score.At(beat)]);
                if(scene.GuestTea!=null)scene.Actor.Source=scene.GuestTea[score.At(Math.Max(0,beat-320))];
            }
        }

        private void EndVisit()
        {
            if (visitor == null) return;
            var old = visitor;
            visitor = null;
            if(old.Duet!=null && sprite.RenderTransform==old.Duet.HostStep)
                sprite.RenderTransform=old.Duet.PreviousTransform;
            old.Layer.Close();
            ambientAt = NextAmbient();
            bubble.Visibility = Visibility.Collapsed;
        }
        private void EndIndependentVisit()
        {
            if(visitor==null || !visitor.Independent)return;
            EndVisit();SetEffect(Idle,0);
        }

        private bool IsOtherFullscreen()
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || foreground == handle) return false;
            uint pid;
            GetWindowThreadProcessId(foreground, out pid);
            if (pid == GetCurrentProcessId()) return false;
            var name = new StringBuilder(96);
            GetClassName(foreground, name, name.Capacity);
            string type = name.ToString();
            if (type == "Progman" || type == "WorkerW" || type == "Shell_TrayWnd" || type == "Shell_SecondaryTrayWnd") return false;
            if (IsZoomed(foreground) && (GetStyle(foreground, -16) & 0x00C00000) == 0x00C00000) return false;
            IntPtr previous=PerchPhysicalCoordinates();
            try
            {
                IntPtr foregroundDisplay=MonitorFromWindow(foreground,2);
                IntPtr petDisplay=perchTarget!=IntPtr.Zero && perchDisplay!=IntPtr.Zero
                    ?perchDisplay:MonitorFromWindow(handle,2);
                if(foregroundDisplay==IntPtr.Zero || foregroundDisplay!=petDisplay)return false;
                NativeRect bounds;
                var monitor=new NativeMonitor{Size=Marshal.SizeOf(typeof(NativeMonitor))};
                return GetWindowRect(foreground,out bounds) && GetMonitorInfo(foregroundDisplay,ref monitor) &&
                    WindowPerchGeometry.FullscreenOnPetDisplay(true,PerchBounds(bounds),PerchBounds(monitor.Bounds));
            }
            finally { RestorePerchDpi(previous); }
        }

        public void DisposeTray()
        {
            if (disposed) return;
            disposed = true;
            StopPairScene();
            StopBedtime(false);
            SyncTypingInput(clock.ElapsedMilliseconds);
            CancelWatchMovie();
            StopWindowHide(false);
            StopPaperPlane();
            ClearWindowPerch(false);
            UpdateFlyoutDismissal();
            timer.Stop();
            controllerTimer.Stop();
            DisposeKaraoke();
            EndVisit();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            if (trayIcon != null) trayIcon.Dispose();
        }

        [StructLayout(LayoutKind.Sequential)] private struct NativePoint { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct NativeMonitor { public int Size; public NativeRect Bounds, Work; public int Flags; }
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out NativePoint point);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern bool GetMonitorInfo(IntPtr monitor, ref NativeMonitor info);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int size);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("kernel32.dll")] private static extern uint GetCurrentProcessId();
        [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")] private static extern int GetStyle32(IntPtr window, int index);
        [DllImport("user32.dll", EntryPoint="SetWindowLongW")] private static extern int SetStyle32(IntPtr window, int index, int value);
        [DllImport("user32.dll", EntryPoint="GetWindowLongPtrW")] private static extern IntPtr GetStyle64(IntPtr window, int index);
        [DllImport("user32.dll", EntryPoint="SetWindowLongPtrW")] private static extern IntPtr SetStyle64(IntPtr window, int index, IntPtr value);
        private static long GetStyle(IntPtr h, int i) { return IntPtr.Size == 8 ? GetStyle64(h, i).ToInt64() : GetStyle32(h, i); }
        private static void SetStyle(IntPtr h, int i, long v)
        { if (IntPtr.Size == 8) SetStyle64(h, i, new IntPtr(v)); else SetStyle32(h, i, (int)v); }
    }
}


