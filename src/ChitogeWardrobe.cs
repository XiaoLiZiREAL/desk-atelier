using System;
using System.Collections.Generic;

namespace DeskMate
{
    internal static class ChitogeWardrobe
    {
        internal const string Role="chitoge", Uniform="uniform", Beach="beach";
        internal const string CoveredArt="chitoge-beach-covered", OpenArt="chitoge-beach-open";
        internal const string BeachLabel="海边装", UniformLabel="校服";
        internal static bool IsBeach(string art){return art==CoveredArt || art==OpenArt;}
        internal static string RoleOf(string art){return IsBeach(art)?Role:art;}
        internal static string Normalize(string outfit){return outfit==Beach?Beach:Uniform;}
        internal static string ArtId(string role,string outfit,bool jacket,bool complete)
        {return role==Role && complete && Normalize(outfit)==Beach?(jacket?CoveredArt:OpenArt):role;}
        internal static bool Complete(string[] resources)
        {
            var all=new HashSet<string>(resources,StringComparer.Ordinal);
            bool baseAtlas=false;
            foreach(string res in resources)
            {
                if(!res.StartsWith("art.",StringComparison.Ordinal)||!res.EndsWith(".png",StringComparison.Ordinal))continue;
                string name=res.Substring(4);
                if(IsBeachAsset(name)||name.IndexOf(Role,StringComparison.Ordinal)<0)continue;
                if(name=="chitoge.png")baseAtlas=true;
                int roleAt=name.IndexOf(Role,StringComparison.Ordinal);
                string prefix=name.Substring(0,roleAt), suffix=name.Substring(roleAt+Role.Length);
                if(!all.Contains("art."+prefix+CoveredArt+suffix) ||
                   !all.Contains("art."+prefix+OpenArt+suffix))return false;
            }
            return baseAtlas && all.Contains("art.chitoge-beach-jacket-off.png") &&
                   all.Contains("art.chitoge-beach-jacket-on.png");
        }
        static bool IsBeachAsset(string name){return name.IndexOf("chitoge-beach-",StringComparison.Ordinal)>=0;}
    }
}
