using System;
namespace DeskMate
{
    internal static class KuronekoWardrobeChecks
    {
        static int count;
        static void Check(bool yes,string name)
        { if(!yes)throw new Exception(name);count++; }
        public static void Main()
        {
            Check(KuronekoWardrobe.Normalize(null)=="gothic","old save");
            Check(KuronekoWardrobe.Normalize("garbage")=="gothic","invalid save");
            Check(KuronekoWardrobe.ArtId("kuroneko","home",false)=="kuroneko","missing art");
            Check(KuronekoWardrobe.ArtId("kuroneko","home",true)=="kuroneko-home","opt in");
            Check(KuronekoWardrobe.ArtId("mutsumi-stage","home",true)=="mutsumi-stage","Mutsumi unchanged");
            Check(KuronekoWardrobe.ArtId("kuroneko","gothic",true)=="kuroneko","switch back");
            Check(!KuronekoWardrobe.CanChange("rem","home","gothic",true),"unrelated role");
            Check(!KuronekoWardrobe.CanChange("kuroneko","unknown","gothic",true),"unknown selection");
            Check(!KuronekoWardrobe.CanChange("kuroneko","home","gothic",false),"unavailable");
            Check(!KuronekoWardrobe.CanChange("kuroneko","home","home",true),"already active");
            Check(KuronekoWardrobe.CanChange("kuroneko","home",null,true),"upgrade");
            Check(KuronekoWardrobe.CanChange("kuroneko","gothic","home",true),"restore");
            Check(KuronekoWardrobe.CelCount("kuroneko-home","homebreakfast")==8,"story format");
            Check(KuronekoWardrobe.CelCount("kuroneko","listenbeat")==8,"original action format");
            Check(KuronekoWardrobe.CelCount("rem","rest")==6,"other role format");
            Check(WindowPerchMotion.PoseCount(KuronekoWardrobe.HomeArt,PerchMode.Edge)==6,"seated format");
            Check(WindowPerchMotion.PoseCount(KuronekoWardrobe.HomeArt,PerchMode.Scene)==0,"no duplicate home window scene");
            Check(WindowPerchMotion.DesktopFrameAt(0,KuronekoWardrobe.HomeArt)==-1,"no gothic fallback vignette");
            for(int t=0;t<12000;t++)
                Check(WindowPerchMotion.FrameAt(t,KuronekoWardrobe.HomeArt,PerchMode.Edge)<6,"bounded seated timeline");
            Check(PaperPlaneAct.For("kuroneko-home").Asset=="kuroneko-home-paper-plane.png","correct paper plane art");
            Check(PaperPlaneAct.For("kuroneko").Asset=="kuroneko-paper-plane.png","original paper plane art");
            var plane=PaperPlaneAct.For("kuroneko-home");
            for(int i=0;i<15;i++)
                Check(plane.Cel(plane.FrameStart(i))==i,"paper plane phase");
            Check(KuronekoWardrobe.BreakfastHolds.Length==8,"breakfast timing count");
            foreach(int hold in KuronekoWardrobe.BreakfastHolds)Check(hold>0,"visible breakfast pose");
            Console.WriteLine(count+" wardrobe checks passed");
        }
    }
}
