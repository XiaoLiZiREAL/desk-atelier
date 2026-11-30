using System;
using System.Windows;
using System.Windows.Media.Imaging;

namespace DeskMate
{
    public sealed partial class PetWindow
    {
        readonly KuronekoCatBeat catBeat=new KuronekoCatBeat();
        BitmapSource[][] catArt;
        BitmapSource catLast;
        long catDue=-1;
        bool ShowingCatCameo { get { return catBeat.Active; } }

        bool CatSpaceFree(long now)
        {
            return IsKuronekoHome && !CompanionOccupied() && !ShowingDesktopScene && hideScene==null &&
                perchTarget==IntPtr.Zero && !perchAligned && !PaperPlaneActive && activePoses==null &&
                String.IsNullOrEmpty(bridgeKind) && !kuronekoClicks.HasPending && now>=effectUntil &&
                !(app.FocusActive && !app.FocusPaused);
        }
        bool TryStartCatCameo(long now)
        {
            if(!IsKuronekoHome){catDue=-1;return false;}
            if(!CatSpaceFree(now))return false;
            if(catDue<0)
            {
#if DESKATELIER_PREVIEW
                catDue=now+12000;
#else
                catDue=now+1000L*random.Next(50,85);
#endif
                return false;
            }
            if(now<catDue)return false;
            catDue=now+1000L*random.Next(280,460);
            var clips=new BitmapSource[][] {
                ActionFrames(character,"catarrival"),ActionFrames(character,"catoccupy"),
                ActionFrames(character,"catlure"),ActionFrames(character,"catspare"),
                ActionFrames(character,"catentry"),ActionFrames(character,"catexit"),ActionFrames(character,"cataftersleep") };
            foreach(var clip in clips)if(clip==null || clip.Length!=6)return false;
            catArt=clips;
            catBeat.Start(now);
            catLast=null;
            backpackButton.Visibility=Visibility.Collapsed;
            return AdvanceCatCameo(now);
        }
        int CatPointerZone()
        {
            NativePoint p;
            if(!IsVisible || !sprite.IsVisible || !GetCursorPos(out p))return 0;
            var box=sprite.PointFromScreen(new Point(p.X,p.Y));
            var w=sprite.ActualWidth;
            var h=sprite.ActualHeight;
            if(w<=0 || h<=0 || box.Y<h*.53 || box.Y>h*.96)return 0;
            double x=box.X/w;
            // Open gate beside the sleeping kitten, not directly on the character.
            return x>=.72 && x<.92?1:x>=.92 && x<1.24?2:0;
        }
        void CancelCatCameo()
        {
            if(!catBeat.Active && catArt==null)return;
            catBeat.Cancel();catArt=null;catLast=null;
            if(!disposed)RefreshBagAttachment();
        }
        bool AdvanceCatCameo(long now)
        {
            if(!catBeat.Active)return false;
            int index=catBeat.Step(now,CatSpaceFree(now),CatPointerZone());
            if(index<0)
            {
                CancelCatCameo();
                if(!perchAligned && now>=effectUntil && activePoses==null && !disposed)DrawFrame(Idle,0);
                return false;
            }
            if(now>=speechUntil)bubble.Visibility=Visibility.Collapsed;
            var pose=catArt[index/6][index%6];
            if(pose!=catLast){ShowPose(pose);catLast=pose;}
            return true;
        }
    }
}
