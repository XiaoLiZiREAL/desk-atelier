using System;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DeskMate;
class WardrobeCheck {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
 static void Check(bool v,string name){if(!v)throw new Exception(name);Console.WriteLine("PASS "+name);}
 static object Call(object p,string m,params object[] args){return p.GetType().GetMethod(m,F).Invoke(p,args);}
 static void Put(object p,string f,object v){p.GetType().GetField(f,F).SetValue(p,v);}
 static MenuItem Find(System.Collections.IEnumerable items,string text){
  foreach(var item in items){var i=item as MenuItem;if(i==null)continue;if((i.Header as string ?? "").Contains(text))return i;var child=Find(i.Items,text);if(child!=null)return child;}return null;
 }
 [STAThread] static int Main(string[] args) {
  var app=new Studio(args[0]);app.Data.Character="chitoge";app.Data.PetWelcomeSeen=true;
  int result=1;
  app.Startup+=delegate {
   app.StartStudio(null);
   app.Dispatcher.BeginInvoke((Action)delegate {
    try{
     var p=app.Pet;
     var m=(ContextMenu)Call(p,"CreateOverlayMenu",false);
     var outfit=Find(m.Items,"换衣服");Check(outfit!=null&&Find(((ContextMenu)Call(p,"CreateOverlayMenu",true)).Items,"海边装（预览）")!=null,"beach outfit inside original wardrobe menu");
     Check(Find(m.Items,"手动陪看")==null&&Find(m.Items,"准备睡觉")==null&&Find(m.Items,"9点")==null,"no removed menu actions restored");
     Call(app,"WearOutfit","chitoge","beach");
     Check(app.CharacterArtId("chitoge")=="chitoge-beach-covered","wardrobe enters jacket-on beach art");
     var covered=(BitmapSource[][])Call(p,"AnimationFrames","chitoge");
     Check(covered[0][0].PixelWidth==384&&ReferenceEquals(covered[0][0],covered[2][1]),"missing actions remain on still instead of uniform");
     var off=(BitmapSource[])Call(p,"BeachSheet",true);var on=(BitmapSource[])Call(p,"BeachSheet",false);
     Check(off.Length==8&&on.Length==8&&!ReferenceEquals(off[0],on[0]),"both original eight-frame sheets loaded");
     var hit=typeof(PetWindow).GetMethod("BeachPreviewHit",BindingFlags.NonPublic|BindingFlags.Static);
     Check((bool)hit.Invoke(null,new object[]{true,176d,135d,384d,288d})&&
           (bool)hit.Invoke(null,new object[]{false,241d,228d,384d,288d})&&
           !(bool)hit.Invoke(null,new object[]{false,176d,135d,384d,288d}),"jacket and tote hit targets are distinct");
     Put(p,"beachWasWearing",true);Put(p,"beachChangeAt",100L);Call(p,"TickBeachPreview",200L);
     Check(app.Data.ChitogeBeachJacket,"state remains on during removal animation");
     Call(p,"TickBeachPreview",2500L);
     Check(!app.Data.ChitogeBeachJacket && app.CharacterArtId("chitoge")=="chitoge-beach-open","removal finishes in open beach outfit");
     Put(p,"beachWasWearing",false);Put(p,"beachChangeAt",3000L);Call(p,"TickBeachPreview",5500L);
     Check(app.Data.ChitogeBeachJacket,"jacket-on animation commits");
     Call(app,"WearOutfit","chitoge","uniform");
     Check(app.CharacterArtId("chitoge")=="chitoge","switching back to uniform works");
     result=0;
    }catch(Exception e){Console.Error.WriteLine(e);}
    finally{app.Quit();}
   },DispatcherPriority.ApplicationIdle);
  };app.Run();return result;
 }
}