using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DeskMate;

internal static class BedtimeNativeChecks
{
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static object Call(PetWindow pet,string name,params object[] args) {
        return typeof(PetWindow).GetMethod(name,Private).Invoke(pet,args);
    }
    static T Get<T>(PetWindow pet,string name) {
        return (T)typeof(PetWindow).GetField(name,Private).GetValue(pet);
    }
    static void Need(bool value,string message) {if(!value)throw new Exception(message);}
    static MenuItem FindQuickItem(PetWindow pet,string label) {
        var menu=(ContextMenu)Call(pet,"CreateOverlayMenu",false);
        foreach(var row in menu.Items) {
            var item=row as MenuItem;
            if(item!=null && String.Equals(item.Header as string,label))return item;
        }
        throw new Exception("Quick menu missing: "+label);
    }
    static void ChooseQuickItem(PetWindow pet,string label) {
        FindQuickItem(pet,label).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
    }
    static void CadenceProbe(PetWindow pet,string role,int minFrames)
    {
        long now=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds;
        Need((bool)Call(pet,"StartBedtime",now,false),"live "+role+" cadence starts");
        var observe=Stopwatch.StartNew();
        var samples=new System.Collections.Generic.List<long>();
        var pump=new DispatcherFrame();
        var t=new DispatcherTimer(DispatcherPriority.ApplicationIdle);
        t.Interval=TimeSpan.FromMilliseconds(7);
        ImageSource last=null;
        t.Tick+=delegate {
            var art=Get<Image>(pet,"bedsideImage");
            if(art!=null && art.Source!=null && art.Source!=last) {
                samples.Add(observe.ElapsedMilliseconds);last=art.Source;
            }
            if(observe.ElapsedMilliseconds>=3450){t.Stop();pump.Continue=false;}
        };
        t.Start();Dispatcher.PushFrame(pump);
        Need(samples.Count>=minFrames,"real WPF timer draws enough updates: "+role+" actual "+samples.Count);
        var gaps=new System.Collections.Generic.List<long>();
        for(int i=2;i<samples.Count;i++)gaps.Add(samples[i]-samples[i-1]);
        gaps.Sort();
        long p95=gaps[(int)Math.Floor((gaps.Count-1)*.95)];
        Console.WriteLine("PASS live WPF bedtime cadence ("+role+"): updates="+samples.Count+", median="+gaps[gaps.Count/2]+"ms, p95="+p95+"ms.");
        Call(pet,"StopBedtime",true);
    }

    [STAThread] static int Main()
    {
        string folder=Path.Combine(Path.GetTempPath(),"DeskAtelier-BedsideQA-"+Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("DESKATELIER_DATA",folder);
        Directory.CreateDirectory(folder);
        var app=new Studio(folder);
        app.Data.PetWelcomeSeen=true;app.Data.Quiet=false;app.Data.SingAlongEnabled=false;app.Data.WatchMoviesEnabled=false;app.Data.KuronekoBedtimeEnabled=false;app.Data.SteveBedtimeEnabled=false;app.Data.MutsumiBedtimeEnabled=false;app.Data.KuronekoOutfit="gothic";app.Data.HideFullscreen=false;app.Data.AlwaysOnTop=false;
        int result=1;
        app.Startup+=delegate {
            app.StartStudio(null);
            app.Dispatcher.BeginInvoke((Action)delegate {
                try {
                    var pet=app.Pet;
                    Need(!((bool)typeof(PetWindow).GetProperty("InBedtime",Private).GetValue(pet,null)),"no autoplay on first launch");
                    long now=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds;
                    var elapsed=Stopwatch.StartNew();
                    foreach(Window w in app.Windows)if(!ReferenceEquals(w,pet) && w.IsVisible)w.Hide();
                    now+=5000; // Let the startup appearance effect expire before the queued request.
                    ChooseQuickItem(pet,"准备睡觉");
                    Need(Get<long>(pet,"bedsidePendingUntil")>0,"real menu click queues bedtime");
                    if(!(bool)Call(pet,"TickBedtime",now+1)) {
                        Console.WriteLine("Idle gate: occupied="+Call(pet,"CompanionOccupied",false)+", tools="+Call(pet,"ToolOpen")+", effect="+Get<long>(pet,"effectUntil")+", now="+now+", visible="+pet.IsVisible+", hidden="+Get<bool>(pet,"manuallyHidden")+", fullscreen="+Get<bool>(pet,"fullscreenHidden")+", music="+typeof(PetWindow).GetProperty("MusicPlaying",Private).GetValue(pet,null));
                        throw new Exception("No sleep scene on first menu click");
                    }
                    elapsed.Stop();
                    var window=Get<Window>(pet,"bedsideWindow");
                    var atlas=Get<BitmapSource[]>(pet,"bedsideAtlas");
                    Need(window.IsVisible && window.AllowsTransparency && !window.ShowActivated,"non-activating transparent layer");
                    Need(pet.LiveSprite.Visibility==Visibility.Hidden && atlas.Length==16,"asset lazy-loaded; no duplicate pet");
                    var rgba=new FormatConvertedBitmap(atlas[0],PixelFormats.Bgra32,null,0);var pixel=new byte[4];
                    rgba.CopyPixels(new Int32Rect(0,0,1,1),pixel,4,0);
                    Need(pixel[3]==0,"background corner transparent");
                    var map=Get<int[]>(pet,"bedsideEntryMap");
                    Need(map.Length==78 && Array.IndexOf(map,4)==-1 && Array.IndexOf(map,11)==-1,"only clean cels in the full new entry");
                    string[] stages={"shoes","dress","socks","change","entry"};
                    long[] probes={100L,2250L,4850L,7150L,10200L};
                    for(int i=0;i<stages.Length;i++) {
                        Need((bool)Call(pet,"TickBedtime",now+probes[i]),"entry stage "+stages[i]+" is live");
                        Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-kuroneko-"+stages[i]+".png","correct new atlas "+stages[i]);
                    }
                    Need((bool)Call(pet,"TickBedtime",now+20000),"night-entry transitions to sleep");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-kuroneko-sleep.png","sleep loop installed in actual WPF renderer");

                    ChooseQuickItem(pet,"叫醒黑猫");
                    Need((bool)Call(pet,"TickBedtime",Get<Stopwatch>(pet,"clock").ElapsedMilliseconds+1),"wake scene plays");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-kuroneko-wake.png","distinct wake playback");
                    Call(pet,"TickBedtime",now+26000);
                    Need(Get<Window>(pet,"bedsideWindow")==null && Get<BitmapSource[]>(pet,"bedsideAtlas")==null &&
                        pet.LiveSprite.Visibility==Visibility.Visible,"wake closes layer and releases decoded art");
                    Need(app.Data.KuronekoOutfit=="home","wake returns her in the home outfit");
                    // Deliberately record tonight as seen: automatic bedtime is once per
                    // night, but that must not block either of the manual menu clicks.
                    app.Data.KuronekoBedtimeEnabled=true;
                    DateTime today=DateTime.Now;
                    app.Data.KuronekoBedtimeNight=(today.Hour<12?today.Date.AddDays(-1):today.Date).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
                    Need(!(bool)Call(pet,"TickBedtime",now+27000),"already used automatic bedtime cannot fire again");
                    ChooseQuickItem(pet,"准备睡觉");
                    Need((bool)Call(pet,"TickBedtime",now+28000),"home outfit can sleep a second time from the menu");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-kuroneko-entry.png","home outfit skips the gothic changing scene");
                    Need((bool)Call(pet,"TickBedtime",now+34000),"second entry reaches sleep");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-kuroneko-sleep.png","second sleep remains visible through the art guard");
                    ChooseQuickItem(pet,"叫醒黑猫");
                    Need((bool)Call(pet,"TickBedtime",Get<Stopwatch>(pet,"clock").ElapsedMilliseconds+1),"second wake begins");
                    Call(pet,"TickBedtime",now+44000);
                    Need(Get<Window>(pet,"bedsideWindow")==null && pet.LiveSprite.Visibility==Visibility.Visible,"second wake restores her");
                    FindQuickItem(pet,"准备睡觉");
                    Console.WriteLine("PASS two actual quick-menu sleep/wake cycles (gothic then home), third entry visible, no extra automatic sleep");
                    Console.WriteLine("PASS native non-activating window, actual PNG alpha, entry, sleep, wake and cleanup. First frame: "+elapsed.ElapsedMilliseconds+" ms");
                    app.Data.Character="steve";
                    app.Data.SteveBedtimeEnabled=false;
                    pet.Sync();
                    Need((string)typeof(PetWindow).GetProperty("BedtimeActorName",Private).GetValue(pet,null)=="史蒂夫","Steve sprite profile selected");
                    long steveNow=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds+52000;
                    ChooseQuickItem(pet,"准备睡觉");
                    Need((bool)Call(pet,"TickBedtime",steveNow),"Steve starts without the optional focus pack");
                    Need(Get<int[]>(pet,"bedsideEntryMap").Length==48,"Steve uses three independent opening atlases");
                    var stagesSteve=new[]{"put-away","walk","lie","sleep"};
                    long[] atSteve={100L,2200L,3650L,7000L};
                    for(int i=0;i<stagesSteve.Length;i++){
                        Need((bool)Call(pet,"TickBedtime",steveNow+atSteve[i]),"Steve stage stays active");
                        Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-steve-"+stagesSteve[i]+".png","expected Steve art: "+stagesSteve[i]);
                    }
                    ChooseQuickItem(pet,"叫醒史蒂夫");
                    long steveWake=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds;
                    Need((bool)Call(pet,"TickBedtime",steveWake+100L),"Steve wake begins");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-steve-rise.png","Steve is standing up");
                    Need((bool)Call(pet,"TickBedtime",steveWake+2500L),"Steve finishes wake on second atlas");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-steve-retrieve.png","Steve retrieves the pick");
                    Call(pet,"TickBedtime",steveWake+4900L);
                    Need(Get<Window>(pet,"bedsideWindow")==null && app.Data.Character=="steve","Steve is restored without changing role");
                    FindQuickItem(pet,"准备睡觉");
                    ChooseQuickItem(pet,"准备睡觉");
                    Need((bool)Call(pet,"TickBedtime",steveNow+15000L),"Steve can sleep again");
                    Call(pet,"StopBedtime",true);
                    Console.WriteLine("PASS Steve all six atlases, no optional pack, wake and repeat");

                    app.Data.Character="mutsumi";
                    app.Data.MutsumiOutfit="uniform";
                    app.Data.MutsumiBedtimeEnabled=false;
                    pet.Sync();
                    long muNow=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds+65000;
                    ChooseQuickItem(pet,"准备睡觉");
                    Need((bool)Call(pet,"TickBedtime",muNow),"uniform bedtime starts");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-uniform.png","uniform opening uses correct atlas");
                    Need((bool)Call(pet,"TickBedtime",muNow+3100),"uniform proceeds to common settle");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-settle.png","settle uses shared pajama atlas");
                    Need((bool)Call(pet,"TickBedtime",muNow+20000),"uniform enters sleep");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-sleep.png","Mutsumi sleep atlas active");
                    ChooseQuickItem(pet,"叫醒睦");
                    long muWake=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds;
                    Need((bool)Call(pet,"TickBedtime",muWake+70),"waking plays");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-wake.png","Mutsumi wake atlas active");
                    Need((bool)Call(pet,"TickBedtime",muWake+8000),"awake pajamas do not disappear");
                    Need(Get<bool>(pet,"bedsideLounge"),"Mutsumi keeps awake bedside pajama pose");
                    ChooseQuickItem(pet,"再睡一会");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-settle.png","repeat from pajamas skips outfit change");
                    Need((bool)Call(pet,"TickBedtime",muNow+28000),"repeat reaches sleep");
                    ChooseQuickItem(pet,"叫醒睦");
                    muWake=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds;
                    Need((bool)Call(pet,"TickBedtime",muWake+8000) && Get<bool>(pet,"bedsideLounge"),"second wake returns to pajamas");
                    ChooseQuickItem(pet,"换回原服装");
                    Need(Get<Window>(pet,"bedsideWindow")==null && app.Data.MutsumiOutfit=="uniform","manual exit restores the real outfit");
                    app.Data.MutsumiOutfit="stage";
                    pet.Sync();
                    ChooseQuickItem(pet,"准备睡觉");
                    Need((bool)Call(pet,"TickBedtime",muNow+34000),"stage bedtime starts");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-stage.png","stage starts from its own wardrobe atlas");
                    Need((bool)Call(pet,"TickBedtime",muNow+37100),"stage leads into common settle");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-settle.png","stage shares the same bed scene");
                    Console.WriteLine("PASS Mutsumi uniform + stage paths, common settle, wake, pajama hold and repeat");

                    // In the staged branch, verify the timed return to the *same* outfit
                    // and that the switch to the redress sheet uses warmed frozen images.
                    Need((bool)Call(pet,"TickBedtime",muNow+43000),"stage enters sleep");
                    ChooseQuickItem(pet,"叫醒睦");
                    muWake=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds;
                    Need((bool)Call(pet,"TickBedtime",muWake+50),"stage wake animates");
                    Need((bool)Call(pet,"TickBedtime",muWake+5000) && Get<bool>(pet,"bedsideLounge"),"sits on the bed after waking");
                    Need((bool)Call(pet,"TickBedtime",muWake+11000) && !Get<bool>(pet,"bedsideRedressing"),"does not change before 6.5 seconds");
                    var warm=(System.Threading.Tasks.Task) Get<object>(pet,"bedsidePrefetch");
                    Need(warm!=null && warm.Wait(3000),"asynchronous redress decode completes");
                    var warmArt=warm.GetType().GetProperty("Result").GetValue(warm,null) as BitmapSource[];
                    Need(warmArt!=null && warmArt[0].IsFrozen,"decoded atlas is frozen before UI thread uses it");
                    int prevHits=Get<int>(pet,"bedsidePreloadedHits");
                    Need((bool)Call(pet,"TickBedtime",muWake+11501) && Get<bool>(pet,"bedsideRedressing"),"auto redress begins after the pause");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-redress-stage.png","stage uses its own redressing animation");
                    Need(Get<int>(pet,"bedsidePreloadedHits")==prevHits+1,"next atlas was not synchronously decoded at the redress seam");
                    Call(pet,"TickBedtime",muWake+14200);
                    Need(!Get<bool>(pet,"bedsideLounge") && app.Data.MutsumiOutfit=="stage","auto redress returns stage clothes");
                    app.Data.MutsumiOutfit="uniform";
                    pet.Sync();
                    ChooseQuickItem(pet,"准备睡觉");
                    Need((bool)Call(pet,"TickBedtime",muNow+52000),"uniform can start after stage");
                    Need((bool)Call(pet,"TickBedtime",muNow+59000),"uniform enters sleep");
                    ChooseQuickItem(pet,"叫醒睦");
                    muWake=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds;
                    Need((bool)Call(pet,"TickBedtime",muWake+5000),"uniform keeps awake pose");
                    Need((bool)Call(pet,"TickBedtime",muWake+11501),"uniform starts redressing on its own");
                    Need(Get<string>(pet,"loadedBedsideAtlas")=="bedtime-mutsumi-redress-uniform.png","uniform uses its own redressing animation");
                    Call(pet,"TickBedtime",muWake+14200);
                    Need(app.Data.MutsumiOutfit=="uniform" && Get<Window>(pet,"bedsideWindow")==null,"automatic redress restores uniform");
                    Console.WriteLine("PASS Mutsumi timed redress in both outfits, verified frozen background decode");
                    app.Data.Character="steve";
                    pet.Sync();
                    CadenceProbe(pet,"steve",24);
                    app.Data.Character="mutsumi";
                    pet.Sync();
                    CadenceProbe(pet,"mutsumi",18);
                    app.Data.Character="kuroneko";
                    app.Data.KuronekoOutfit="gothic";
                    pet.Sync();
                    CadenceProbe(pet,"kuroneko",18);

                    string[] newerRoles={"kurisu","hitori","rem"};
                    string[] newerNames={"红莉栖","后藤独","蕾姆"};
                    app.Data.KurisuBedtimeEnabled=false;
                    app.Data.HitoriBedtimeEnabled=false;
                    app.Data.RemBedtimeEnabled=false;
                    for (int i=0;i<newerRoles.Length;i++) {
                        string role=newerRoles[i];
                        app.Data.Character=role;
                        pet.Sync();
                        long nextNow=Get<Stopwatch>(pet,"clock").ElapsedMilliseconds+60000;
                        ChooseQuickItem(pet,"准备睡觉");
                        Need((bool)Call(pet,"TickBedtime",nextNow),"manual sleep starts without the automatic toggle: "+role);
                        string art="bedtime-"+role+"-";
                        Need(Get<string>(pet,"loadedBedsideAtlas")==art+"entry1.png","first chapter for "+role);
                        Need((bool)Call(pet,"TickBedtime",nextNow+3200L),"second chapter remains active for "+role);
                        Need(Get<string>(pet,"loadedBedsideAtlas")==art+"entry2.png","second chapter for "+role);
                        Need((bool)Call(pet,"TickBedtime",nextNow+7000L),"sleep reached for "+role);
                        Need(Get<string>(pet,"loadedBedsideAtlas")==art+"sleep.png","correct sleep atlas");
                        ChooseQuickItem(pet,"叫醒"+newerNames[i]);
                        var liveClock=Get<Stopwatch>(pet,"clock");
                        Need((bool)Call(pet,"TickBedtime",liveClock.ElapsedMilliseconds+80L),"wake starts for "+role);
                        Need(Get<string>(pet,"loadedBedsideAtlas")==art+"wake.png","correct wake atlas");
                        Call(pet,"TickBedtime",liveClock.ElapsedMilliseconds+9500L);
                        Need(Get<Window>(pet,"bedsideWindow")==null && app.Data.Character==role,"same pet restored after wake");
                        ChooseQuickItem(pet,"准备睡觉");
                        Need((bool)Call(pet,"TickBedtime",nextNow+13000L),"repeat manual from visible menu for "+role);
                        Call(pet,"StopBedtime",true);
                    }
                    Console.WriteLine("PASS Kurisu, Hitori and Rem entry, sleep, click-wake, restore and repeat.");

                    result=0;
                } catch(Exception e){Console.Error.WriteLine(e);}
                app.Quit();
            }, DispatcherPriority.ApplicationIdle);
        };
        app.Run();
        return result;
    }
}
