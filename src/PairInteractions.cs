using System;

namespace DeskMate
{
    internal static class PairInteractions
    {
        internal static readonly string[] Keys={
            "pairwave","pairhands","pairsit","pairlean","pairkiss",
            "pairhighfive","pairfist","pairmirror","pairgift","pairstar","pairbook",
            "pairwing","pairtail","pairpeek"
        };
        internal static readonly string[] Labels={
            "招手回应","牵牵手","并肩坐下","靠靠肩","亲亲脸颊",
            "击掌","碰拳","学对方的动作","送小礼物","一起看星星","一起看书",
            "龙翼遮一遮","看看小龙尾","翼边躲猫猫"
        };
        internal static int[] Holds(string key)
        {
            switch (key) {
                case "pairhighfive":return new[]{550,330,300,310,530,550};
                case "pairfist":return new[]{600,370,320,330,560,530};
                case "pairkiss":return new[]{700,460,495,670,800,610};
                case "pairbook":return new[]{610,620,970,920,990,560};
                case "pairwing":return new[]{620,610,740,1180,640,550};
                case "pairgift":return new[]{620,540,690,650,720,600};
                default:return new[]{620,470,570,740,650,560};
            }
        }
    }
}
