using System;
using System.Collections.Generic;
namespace DeskMate {
    internal static class UmaruPack {
        internal const string Role="umaru", OutsideArt="umaru", HomeArt="umaru-home";
        internal const string GoingHome="umaru-goinghome", GoingOut="umaru-goingout";
        internal static bool LongAction(string art,string action){return art==HomeArt && (action=="cola" || action=="chips" || action=="game-full");}
        internal static bool IsArt(string art){return art==OutsideArt || art==HomeArt;}
        internal static readonly string[] SharedActions={"movieentry","moviewatch","moviepause","movieexit","listenbeat","focusmate-desk","focusmate","focusmate-entry","focusmate-exit","focus","game","rest","review","turnstep","tap-head","tap-clothes","tap-hand","tap-feet"};
        internal static readonly string[] Required;
        static UmaruPack(){Required=BuildRequired();}
        static string[] BuildRequired(){
            var list=new List<string>(Core);
            foreach(string art in new[]{OutsideArt,HomeArt}){
                foreach(string key in SharedActions)list.Add("motion-"+art+"-"+key+".png");
                foreach(string key in new[]{"window-lounge-","window-sit-entry-"})list.Add(key+art+".png");
                list.Add(art+"-typing.png");list.Add("motion-"+art+"-peek.png");
                foreach(string key in new[]{"entry1","sleep","wake"})list.Add("bedtime-"+art+"-"+key+".png");
            }
            list.Add("motion-"+OutsideArt+"-bow.png");
            list.Add("motion-"+HomeArt+"-cola.png");
            list.Add("motion-"+HomeArt+"-game-full.png");
            list.Add("motion-"+HomeArt+"-chips.png");
            list.Add("motion-"+HomeArt+"-tantrum.png");
            return list.ToArray();
        }
        static readonly string[] Core={
            OutsideArt+".png",OutsideArt+"-still.png",HomeArt+".png",HomeArt+"-still.png",
            "motion-"+GoingHome+".png","motion-"+GoingOut+".png",
            "window-edge-"+OutsideArt+".png","window-edge-"+HomeArt+".png","motion-"+HomeArt+"-manga.png"};
        internal static bool Complete(IEnumerable<string> resources){
            if(resources==null)return false;
            var names=new HashSet<string>(resources,StringComparer.Ordinal);
            foreach(string path in Required)if(!names.Contains("art."+path))return false;
            return true;
        }
        internal static string ArtId(UmaruForm form){return form==UmaruForm.Home?HomeArt:OutsideArt;}
    }
}
