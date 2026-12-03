namespace DeskMate
{
    internal static class VisitLayout
    {
        // Tile baselines, not HWND bottoms, define the shared ground plane.
        internal const double Ground=192.0/208.0;
        internal static double PairWidth(double host,double guest){return (host+guest)*.5;}
        internal static double LayerWidth(double host,double guest){return host*.54+PairWidth(host,guest)*1.68+guest*.58;}
        internal static double BottomExtension(double host,double guest){return System.Math.Max(0,guest-host)*(1-Ground);}
        internal static double GuestTop(double hostTop,double hostHeight,double guestHeight)
        {return hostTop+(hostHeight-guestHeight)*Ground;}
        internal static double ActorX(double center,double width,double frameX,bool mirrored)
        {return center+((mirrored?192-frameX:frameX)-96)*width/192;}
    }
}
