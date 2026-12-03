using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using DeskMate;

static class CompanionSettingsNativeCheck
{
    static int count;
    static void Check(bool condition,string label)
    { if(!condition)throw new Exception(label);count++; }
    static bool Near(double a,double b){return Math.Abs(a-b)<.001;}
    static T Find<T>(DependencyObject root,Predicate<T> pred) where T:DependencyObject
    {
        if(root is T && pred((T)root))return (T)root;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++){
            var found=Find<T>(VisualTreeHelper.GetChild(root,i),pred);
            if(found!=null)return found;
        }
        return null;
    }
    static void CompleteScaleDrag(Slider slider)
    {
        slider.RaiseEvent(new DragCompletedEventArgs(0,0,false){RoutedEvent=Thumb.DragCompletedEvent});
    }
    static Slider ScaleSlider(StudioWindow desk){return Find<Slider>(desk,s=>AutomationProperties.GetName(s)=="桌宠大小");}
    static void SwitchTo(UniformGrid cards,string name)
    {
        var b=cards.Children.OfType<Button>().Single(x=>AutomationProperties.GetName(x)==name);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
    }
    static void Restart(string[] args)
    {
        var restarted=Store.Load();
        Check(restarted.Character=="kurisu","restart loads selected role");
        Check(Near(restarted.CurrentCompanionScale,.85),"restart restores Kurisu");
        restarted.Character="chitoge";
        Check(Near(restarted.CurrentCompanionScale,1.55),"restart restores Chitoge");
        restarted.ChitogeOutfit="beach";
        Check(Near(restarted.CurrentCompanionScale,.90),"separate beach setting survives restart");
        restarted.ChitogeBeachJacket=!restarted.ChitogeBeachJacket;
        Check(Near(restarted.CurrentCompanionScale,.90),"jacket variants use same saved beach setting");
        restarted.Character="mutsumi";restarted.MutsumiOutfit="stage";
        Check(Near(restarted.CurrentCompanionScale,.75),"stage size survives a fresh process");
        restarted.MutsumiOutfit="uniform";
        Check(Near(restarted.CurrentCompanionScale,1.40),"school size survives independently");
        restarted.Character="steve";
        Check(Near(restarted.CurrentCompanionScale,1),"unadjusted role defaults to 100 percent");
        restarted.Character="custom-"+new string('a',64);
        Check(Near(restarted.CurrentCompanionScale,1.35),"imported companion has its own persisted scale");
        restarted.Character="custom-"+new string('b',64);
        Check(Near(restarted.CurrentCompanionScale,1),"other imported companion retains default");
        File.WriteAllText(args[1],count+" fresh-process store checks passed");
    }
    [STAThread] static int Main(string[] args)
    {
        try{
            Environment.SetEnvironmentVariable("DESKATELIER_DATA",args[0]);
            if(args.Length>2){Restart(args);return 0;}
            Directory.CreateDirectory(args[0]);
            File.WriteAllText(Path.Combine(args[0],"state.xml"),
                "<SaveData><Character>chitoge</Character><PetScale>1.2</PetScale><PetWelcomeSeen>true</PetWelcomeSeen><MutsumiOutfit>stage</MutsumiOutfit><CompanionSizes><CompanionSize><Role>mutsumi</Role><Scale>0.75</Scale></CompanionSize></CompanionSizes></SaveData>");
            var studio=new Studio(args[0]);studio.Data.PetWelcomeSeen=true;
            studio.Data.TypingCompanionEnabled=false;studio.Data.WatchMoviesEnabled=false;
            int exit=1;
            var limit=new DispatcherTimer{Interval=TimeSpan.FromSeconds(60)};
            limit.Tick+=delegate{limit.Stop();studio.Quit();};
            studio.Startup+=delegate{
                try{studio.StartStudio(null);}
                catch(Exception ex){File.WriteAllText(args[1],ex.ToString());studio.Quit();return;}
                studio.Dispatcher.BeginInvoke((Action)delegate{
                    try{
                        studio.Open("settings");var desk=studio.Desk;desk.UpdateLayout();
                        var cards=Find<UniformGrid>(desk,g=>g.Children.Count==7);
                        Check(cards!=null && cards.Columns==3,"seven roles, three columns");
                        var first=(Button)cards.Children[0];var fourth=(Button)cards.Children[3];
                        Check(first.ActualWidth>85,"wider role card");
                        var chitogeCard=cards.Children.OfType<Button>().Single(x=>AutomationProperties.GetName(x)=="桐崎千棘");
                        var portrait=Find<Image>(chitogeCard,im=>im.Source is System.Windows.Media.Imaging.BitmapSource);
                        Check(portrait!=null && Near(portrait.Height,72),"portrait increased to 72 DIP");
                        Check(((Vector)(fourth.TranslatePoint(new Point(),desk)-first.TranslatePoint(new Point(),desk))).Y>=70,"second physical row");
                        var exp=Find<Expander>(desk,e=>e.Header is TextBlock && ((TextBlock)e.Header).Text=="大小与称呼");
                        Check(exp!=null,"size control available");exp.IsExpanded=true;desk.UpdateLayout();
                        var slider=ScaleSlider(desk);
                        Check(slider!=null && Near(slider.Value,1.2),"Chitoge school outfit starts at 120 percent");
                        var sprite=(FrameworkElement)typeof(PetWindow).GetField("sprite",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(studio.Pet);
                        slider.RaiseEvent(new DragStartedEventArgs(0,0){RoutedEvent=Thumb.DragStartedEvent});
                        slider.Value=1.35;slider.Value=1.45;slider.Value=1.55;
                        Check(Near(sprite.Width,152*1.2),"thumb movement never resizes the actual window");
                        CompleteScaleDrag(slider);
                        Check(Near(sprite.Width,152*1.55),"release applies final size exactly once");
                        SwitchTo(cards,"牧濑红莉栖");desk.UpdateLayout();
                        slider=ScaleSlider(desk);
                        Check(slider!=null && Near(slider.Value,1),"Kurisu not changed by Chitoge");
                        slider.Value=.85;CompleteScaleDrag(slider);desk.UpdateLayout();
                        cards=Find<UniformGrid>(desk,g=>g.Children.Count==7);
                        SwitchTo(cards,"桐崎千棘");desk.UpdateLayout();
                        Check(Near(ScaleSlider(desk).Value,1.55) && Near(sprite.Width,152*1.55),"Chitoge restores slider and sprite width");
                        var wear=typeof(Studio).GetMethod("WearOutfit",BindingFlags.Instance|BindingFlags.NonPublic);
                        wear.Invoke(studio,new object[]{"chitoge","beach"});desk.UpdateLayout();
                        Check(Near(ScaleSlider(desk).Value,1.35) && Near(sprite.Width,152*1.35),"new beach outfit starts at 135 percent");
                        var beachSlider=ScaleSlider(desk);beachSlider.Value=.9;CompleteScaleDrag(beachSlider);
                        studio.Data.ChitogeBeachJacket=false;studio.Pet.Sync();
                        Check(Near(sprite.Width,152*.9),"taking off jacket does not resize the actor");
                        wear.Invoke(studio,new object[]{"chitoge","uniform"});desk.UpdateLayout();
                        Check(Near(ScaleSlider(desk).Value,1.55) && Near(sprite.Width,152*1.55),"returning to school outfit restores its own size");
                        wear.Invoke(studio,new object[]{"chitoge","beach"});desk.UpdateLayout();
                        Check(Near(ScaleSlider(desk).Value,.9) && Near(sprite.Width,152*.9),"returning to beach restores its own size");
                        wear.Invoke(studio,new object[]{"chitoge","uniform"});desk.UpdateLayout();
                        Check(Near(studio.Data.CompanionScale("mutsumi","stage"),.75) && Near(studio.Data.CompanionScale("mutsumi","uniform"),1.30),
                            "old role-only setting migrates to then-selected outfit, not to all outfits");

                        cards=Find<UniformGrid>(desk,g=>g.Children.Count==7);
                        SwitchTo(cards,"牧濑红莉栖");desk.UpdateLayout();
                        Check(Near(ScaleSlider(desk).Value,.85) && Near(sprite.Width,152*.85),"Kurisu restores slider and sprite width");
                        var defaults=new SaveData();
                        Check(Near(defaults.CompanionScale("mutsumi","stage"),1.30) &&
                            Near(defaults.CompanionScale("mutsumi","uniform"),1.30),"both Mutsumi outfits default to 130 percent");
                        Check(Near(defaults.CompanionScale("kuroneko","home"),1.20) &&
                            Near(defaults.CompanionScale("kuroneko","gothic"),1.20),"both Kuroneko outfits default to 120 percent");
                        Check(new[]{"rem","steve","kurisu","hitori"}.All(role=>Near(defaults.CompanionScale(role,""),1)), "other built-in roles default to 100 percent");
                        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
                        var currentRow=typeof(PetWindow).GetField("currentRow",flags);
                        var updateDrag=typeof(PetWindow).GetMethod("UpdateDragMotion",flags);
                        // Exercise the real renderer, not only classification math.
                        updateDrag.Invoke(studio.Pet,new object[]{25,0});
                        Check((int)currentRow.GetValue(studio.Pet)==1,"horizontal motion reaches actual right walk row");
                        updateDrag.Invoke(studio.Pet,new object[]{0,0});
                        Check((int)currentRow.GetValue(studio.Pet)==2,"left drag changes rendered facing");
                        updateDrag.Invoke(studio.Pet,new object[]{0,30});
                        Check((int)currentRow.GetValue(studio.Pet)==4,"vertical drag reaches actual jump row");
                        studio.Data.Character="rem";studio.Data.SetCurrentCompanionScale(1.45);studio.Data.Character="kurisu";
                        var invokeFlags=BindingFlags.Instance|BindingFlags.NonPublic;
                        typeof(PetWindow).GetMethod("StartVisit",invokeFlags).Invoke(studio.Pet,new object[]{false});
                        var visit=typeof(PetWindow).GetField("visitor",invokeFlags).GetValue(studio.Pet);
                        var actor=(Image)visit.GetType().GetField("Actor").GetValue(visit);
                        Check(Near(sprite.Width,152*.85) && Near(actor.Width,152*1.45),"a guest uses its saved scale independently of the host");
                        double hostTop=(double)visit.GetType().GetField("HostSpriteTop").GetValue(visit);
                        Check(Near(hostTop+192.0/208*sprite.Height,Canvas.GetTop(actor)+192.0/208*actor.Height),"mixed heights share a ground line");
                        typeof(PetWindow).GetMethod("EndVisit",invokeFlags).Invoke(studio.Pet,null);
                        studio.Data.SetCompanionScale("mutsumi","uniform",1.4);
                        studio.Data.Character="hitori";studio.Data.HitoriVisit=HitoriVisitTurn.Rehearsal;
                        studio.Pet.Sync();
                        var start=typeof(PetWindow).GetMethod("StartVisit",invokeFlags);
                        var visitor=typeof(PetWindow).GetField("visitor",invokeFlags);
                        var end=typeof(PetWindow).GetMethod("EndVisit",invokeFlags);
                        foreach(var costume in new[]{"stage","uniform"}){
                            studio.Data.MutsumiOutfit=costume;
                            start.Invoke(studio.Pet,new object[]{true});
                            var scene=visitor.GetValue(studio.Pet);
                            Check((string)scene.GetType().GetField("Guest").GetValue(scene)=="mutsumi","actual rehearsal uses Mutsumi");
                            var guest=(Image)scene.GetType().GetField("Actor").GetValue(scene);
                            Check(Near(guest.Width,152*(costume=="stage"?.75:1.4)),"visitor uses worn outfit scale "+costume);
                            end.Invoke(studio.Pet,null);
                        }
                        studio.Data.Character="custom-"+new string('a',64);
                        studio.Data.SetCurrentCompanionScale(1.35);
                        studio.Data.Character="kurisu";studio.Save();
                        File.WriteAllText(args[1],count+" native WPF settings checks passed");
                        exit=0;
                    }catch(Exception ex){File.WriteAllText(args[1],ex.ToString());}
                    finally{limit.Stop();studio.Quit();}
                },DispatcherPriority.ApplicationIdle);
            };
            limit.Start();studio.Run();return exit;
        }catch(Exception ex){File.WriteAllText(args[1],ex.ToString());return 1;}
    }
}
