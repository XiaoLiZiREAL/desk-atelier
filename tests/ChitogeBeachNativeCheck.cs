using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DeskMate;

static class ChitogeBeachNativeCheck
{
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static int count;
    static bool requirePeek;
    static object Call(object obj,string name,params object[] args) {
        var method=obj.GetType().GetMethod(name,Flags,null,Array.ConvertAll(args,o=>o.GetType()),null);
        if(method==null)throw new MissingMethodException(name);
        return method.Invoke(obj,args);
    }
    static void Pass(bool yes,string message){if(!yes)throw new Exception(message);count++;}
    static void OutfitActions(Studio studio,PetWindow pet,string id)
    {
        var atlas=(BitmapSource[][])Call(pet,"AnimationFrames","chitoge");
        Pass(atlas.Length==11 && atlas[9].Length==8 && atlas[10].Length==8,id+" 16 native gaze cels");
        var gaze=new System.Collections.Generic.HashSet<string>();
        for(int row=9;row<=10;row++)foreach(var cel in atlas[row]){
            var rgba=new System.Windows.Media.Imaging.FormatConvertedBitmap(cel,System.Windows.Media.PixelFormats.Pbgra32,null,0);
            var pixels=new byte[192*208*4];rgba.CopyPixels(pixels,192*4,0);
            using(var sha=System.Security.Cryptography.SHA256.Create())gaze.Add(Convert.ToBase64String(sha.ComputeHash(pixels)));
        }
        Pass(gaze.Count==16,id+" 16 distinct visible gaze images");
        Pass(atlas[1].Length==8 && atlas[2].Length==8,id+" walking both ways");
        foreach(var key in new[]{"movieentry","moviewatch","moviepause","movieexit","focusmate","focusmate-desk","carry","song","handoff","projectwork"}){
            var cels=(BitmapSource[])Call(pet,"ActionFrames","chitoge",key);
            Pass(cels!=null&&cels.Length==6,id+" native action "+key);
        }
        Pass((bool)Call(pet,"CacheWindowPoses"),id+" window seat uses native resources");
        var lounge=(BitmapSource[])typeof(PetWindow).GetField("perchLoungePoses",Flags).GetValue(pet);
        Pass(lounge!=null && lounge.Length==18 && lounge[10]!=null && lounge[17]!=null,id+" original stretch remains loaded");
        for(int i=0;i<10;i++)Pass(lounge[i]!=null,id+" original side-rest cel "+i);

        var hide=(BitmapSource[][])Call(pet,"LoadHideCels",id);
        if(hide==null && !requirePeek)Pass(!File.Exists(studio.Asset("window-hide-"+id+"-crouch.png")),id+" missing peek explicitly disables the activity");
        else {
            Pass(hide!=null && hide.Length==2 && hide[0].Length==48 && hide[1].Length==48,id+" real-window peek resolves both sides");
            foreach(var slot in new[]{0,3,17,23,24,35,36,47})Pass(hide[0][slot]!=null && hide[1][slot]!=null,id+" authored or reused locomotion slot "+slot);
        }
        foreach(var name in new[]{id+"-typing.png","bedtime-"+id+"-sleep.png",id+"-paper-plane.png"})
            Pass(File.Exists(studio.Asset(name)),id+" native resource extraction "+name);
    }
    [StructLayout(LayoutKind.Sequential)]
    struct ScreenRect { public int Left,Top,Right,Bottom; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out ScreenRect r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int cx,int cy,uint flags);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd,int attr,out ScreenRect r,int size);
    static int Host(string ready,string stop)
    {
        var app=new Application();
        var window=new Window{Title="Perch geometry QA target",Width=650,Height=290,Left=90,Top=340,
            WindowStartupLocation=WindowStartupLocation.Manual};
        var start=Stopwatch.StartNew();
        var poll=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        poll.Tick+=delegate{if(File.Exists(stop)||start.ElapsedMilliseconds>25000)app.Shutdown();};
        window.ContentRendered+=delegate{
            var h=new System.Windows.Interop.WindowInteropHelper(window).Handle;
            File.WriteAllText(ready,h.ToInt64().ToString(CultureInfo.InvariantCulture));poll.Start();
        };
        return app.Run(window);
    }
    static void TestDragTarget(Studio studio,PetWindow pet,string folder)
    {
        var ready=Path.Combine(folder,"perch-host-hwnd.txt");
        var stop=Path.Combine(folder,"perch-host-stop.txt");
        using(var p=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,
            "host \""+ready+"\" \""+stop+"\""){UseShellExecute=false}))
        try {
            IntPtr host=IntPtr.Zero;
            for(int i=0;i<90 && !p.HasExited;i++){
                long value;
                if(File.Exists(ready) && long.TryParse(File.ReadAllText(ready),out value)){host=new IntPtr(value);break;}
                Thread.Sleep(75);
            }
            ScreenRect target=new ScreenRect(),own=new ScreenRect();
            var handle=new System.Windows.Interop.WindowInteropHelper(pet).Handle;
            Pass(host!=IntPtr.Zero && DwmGetWindowAttribute(host,9,out target,16)==0 &&
                GetWindowRect(handle,out own),"real test window and pet loaded on isolated desktop");
            var held=(BitmapSource[])Call(pet,"ActionFrames","chitoge","carry");
            typeof(PetWindow).GetField("carriedPose",Flags).SetValue(pet,held[2]);
            Call(pet,"MeasurePerchDragContact");
            double paint=(double)typeof(PetWindow).GetField("dragPaintedBottom",Flags).GetValue(pet);
            Pass(paint>.69 && paint<.80,"actual carried cel excludes its large bottom padding");
            int width=own.Right-own.Left,height=own.Bottom-own.Top;
            int gutter=(int)Math.Floor((pet.Height-152*studio.Data.CurrentCompanionScale*208/192)*height/pet.Height);
            int top=target.Top-gutter-(int)Math.Round((height-gutter)*paint);
            int left=(target.Left+target.Right-width)/2;
            Pass(top+height-target.Top>(int)Math.Ceiling(24*height/pet.Height),"old HWND-bottom hitbox would miss");
            const uint flags=0x1|0x4|0x10;
            Pass(SetWindowPos(handle,IntPtr.Zero,left,top+10,0,0,flags),"position painted feet just below true edge");
            Thread.Sleep(45);
            Pass((bool)Call(pet,"TryPerchDrop",false),"real edge detects near visible feet");
            Call(pet,"PerchBadge",true);
            var badge=(FrameworkElement)typeof(PetWindow).GetField("perchBadge",Flags).GetValue(pet);
            Pass(badge.Visibility==Visibility.Visible && badge.Margin.Bottom>20,"dash follows actual edge rather than the asset canvas bottom");
            Pass(SetWindowPos(handle,IntPtr.Zero,left,top+80,0,0,flags),"move away from edge");
            Thread.Sleep(45);
            Pass(!(bool)Call(pet,"TryPerchDrop",false),"does not show phantom snap far below host edge");
            Pass(SetWindowPos(handle,IntPtr.Zero,left,top+10,0,0,flags),"move back into landing zone");
            Pass((bool)Call(pet,"TryPerchDrop",true),"release uses the same hit zone as preview");
            Call(pet,"LeaveWindowPerch");
        }finally{
            File.WriteAllText(stop,"stop");
            p.WaitForExit(3000);
        }
    }
    [STAThread] static int Main(string[] args)
    {
        requirePeek=Array.IndexOf(args,"--require-peek")>=0;
        if(args[0]=="host")return Host(args[1],args[2]);
        var studio=new Studio(args[0]);studio.Data.Character="chitoge";studio.Data.PetWelcomeSeen=true;
        studio.Data.TypingCompanionEnabled=false;
        studio.Data.WatchMoviesEnabled=false;
        int exit=1;
        var limit=new DispatcherTimer{Interval=TimeSpan.FromSeconds(35)};
        limit.Tick+=delegate{limit.Stop();studio.Quit();};
        studio.Startup+=delegate{
            try{studio.StartStudio(null);}
            catch(Exception ex){File.WriteAllText(args[1],ex.ToString());studio.Quit();return;}
            studio.Dispatcher.BeginInvoke((Action)delegate{
                try{
                    var pet=studio.Pet;
                    Call(studio,"WearOutfit","chitoge","beach");
                    Pass(studio.CharacterArtId("chitoge")=="chitoge-beach-covered","legacy jacket default");
                    OutfitActions(studio,pet,"chitoge-beach-covered");
                    var menuText=typeof(PetWindow).GetField("chitogeBeachItem",Flags).GetValue(pet) as System.Windows.Forms.ToolStripMenuItem;
                    Pass(menuText!=null && menuText.Text=="海边装","wardrobe label drops the preview suffix");
                    Call(pet,"ResetBeachBasket",0L);
                    Pass(!(bool)Call(pet,"RenderBeachBasket",1699L,true),"first basket does not interrupt immediately");
                    Pass((bool)Call(pet,"RenderBeachBasket",1700L,true),"basket renders while wearing jacket");
                    Call(pet,"StartBeachChange",2000L);
                    Call(pet,"TickBeachPreview",2240L);
                    Pass(studio.Data.ChitogeBeachJacket,"early removal frame never flips wardrobe");
                    Call(pet,"TickBeachPreview",4300L);
                    var id=studio.CharacterArtId("chitoge");
                    Pass(id=="chitoge-beach-open","original removal clip commits");
                    OutfitActions(studio,pet,id);
                    Call(pet,"ResetBeachBasket",5000L);
                    Pass((bool)Call(pet,"RenderBeachBasket",6700L,true),"basket renders while not wearing jacket");
                    Call(pet,"StartBeachChange",7000L);
                    Call(pet,"TickBeachPreview",7240L);
                    Pass(!studio.Data.ChitogeBeachJacket,"early dressing frame never flips wardrobe");
                    Call(pet,"TickBeachPreview",9800L);
                    Pass(studio.CharacterArtId("chitoge")=="chitoge-beach-covered","original dressing clip commits");
                    if(Array.IndexOf(args,"real-perch")>=0)TestDragTarget(studio,pet,args[0]);
                    Call(studio,"WearOutfit","chitoge","uniform");
                    Pass(studio.CharacterArtId("chitoge")=="chitoge","uniform stays available");
                    File.WriteAllText(args[1],count+" native WPF entry/resource checks passed");
                    exit=0;
                }catch(Exception ex){File.WriteAllText(args[1],ex.ToString());}
                finally{limit.Stop();studio.Quit();}
            },DispatcherPriority.ApplicationIdle);
        };
        limit.Start();studio.Run();return exit;
    }
}
