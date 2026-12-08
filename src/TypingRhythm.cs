namespace DeskMate
{
    // Keeps no key, device, window or text history. Only the most recent pulse is eligible.
    public sealed class TypingRhythm
    {
        public static string AssetFor(string artId)
        {
            switch(ChitogeWardrobe.RoleOf(artId))
            {
                case UmaruPack.OutsideArt: case UmaruPack.HomeArt:
                case "kuroneko": case "kuroneko-home": case "kurisu": case "rem":
                case "chitoge": case "hitori": case "mutsumi": case "mutsumi-stage": case "steve":
                    return artId+"-typing.png";
                default: return null;
            }
        }

        long latest = -1;
        bool left = true;
        public void Reset(){latest=-1;left=true;}
        public bool Pulse(long now)
        {
            if(latest>=0 && now>=latest && now-latest<45)return false;
            left=latest<0 || now<latest || now-latest>=1300 || !left;
            latest=now;return true;
        }
        public int Frame(long now)
        {
            if(latest<0 || now<latest || now-latest>=1300)return -1;
            long age=now-latest;
            if(age<80)return left?1:3;
            if(age<150)return left?2:4;
            return age<370?0:5;
        }
    }
}
