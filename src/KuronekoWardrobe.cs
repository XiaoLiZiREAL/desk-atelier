namespace DeskMate
{
    internal static class KuronekoWardrobe
    {
        internal const string HomeArt="kuroneko-home";
        internal const int PerchStepMs=125;
        internal static readonly int[] BreakfastHolds={520,640,1050,1050,1350,840,1020,910};
        internal static readonly string[] HomeDay={"homebreakfast","hometidy","game","homerest","homediscs","visit","homerest"};
        internal static string Normalize(string value){return value=="home"?"home":"gothic";}
        internal static string ArtId(string role,string outfit,bool ready)
        {return role=="kuroneko" && ready && Normalize(outfit)=="home"?HomeArt:role;}
        internal static bool CanChange(string role,string next,string current,bool ready)
        {return role=="kuroneko" && ready && (next=="home" || next=="gothic") && Normalize(current)!=next;}
        internal static int CelCount(string art,string key)
        {return UmaruPack.LongAction(art,key)?12:(art==HomeArt && (key=="homebreakfast" || key=="homerest" || key=="listenbeat")) || (art=="kuroneko" && key=="listenbeat")?8:6;}
    }
}
