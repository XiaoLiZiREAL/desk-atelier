using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace DeskMate {
    public sealed partial class PetWindow {
        BitmapSource[] beachOff, beachOn;
        long beachChangeAt=-1;
        bool beachPressed, beachWasWearing;
        readonly BeachBasketClock beachBasket=new BeachBasketClock();
        BitmapSource basketFrame;
        int beachBasketInterval;
        void ResetBeachBasket(long now){
            beachBasket.Reset(now);
            beachBasketInterval=random.Next(BeachBasketClock.GapVariation);
            basketFrame=null;
        }
        void SuspendBeachBasket(long now){beachBasket.Suspend(now);basketFrame=null;}
        bool RenderBeachBasket(long now,bool ready){
            if(!HasBeachPreview || beachChangeAt>=0)return false;
            int pose=beachBasket.Pose(now,ready,pressing && beachPressed,beachBasketInterval);
            if(pose<0){basketFrame=null;return false;}
            bool jacket=app.Data.ChitogeBeachJacket;
            var frame=pose==0?BeachSheet(jacket)[0]:BeachSheet(!jacket)[7];
            basketFrame=frame;
            if(!Object.ReferenceEquals(sprite.Source,frame))ShowPose(frame);
            return true;
        }
        bool HasBeachPreview {get{return Studio.HasChitogeBeachPreview && ChitogeWardrobe.IsBeach(currentArtId);}}
        bool StaticBeach {get{return HasBeachPreview && !Studio.HasBeachMotion(currentArtId);}}
        bool BeachMotionReady(string artId){return Studio.HasBeachMotion(artId);}
        void StartBeachChange(long now){
            StopBedtime(false); CancelWatchMovie(); StopWindowHide(true); EndDesktopScene(false);
            ClearWindowPerch(false); ClearBridge(); carriedPose=null; ForgetPerformance(); StopSongMovement(); ClearTypingPose();
            beachBasket.Consumed(now,beachBasketInterval);basketFrame=null;
            beachWasWearing=app.Data.ChitogeBeachJacket;
            beachChangeAt=now;pendingClickAt=0;
        }
        static readonly int[] BeachOffMs={210,220,170,180,195,220,190,220};
        static readonly int[] BeachOnMs={185,220,195,180,180,190,260,210};
        internal static int BeachPreviewCel(bool wearing,long elapsed) {
            if(elapsed<0)return -1;
            var ms=wearing?BeachOffMs:BeachOnMs;
            for(int i=0;i<ms.Length;i++){if(elapsed<ms[i])return i;elapsed-=ms[i];}
            return -1;
        }
        internal static bool BeachPreviewHit(bool wearing,double x,double y,double w,double h) {
            double s=Math.Min(w/384.0,h/288.0);
            if(s<=0)return false;
            x=(x-(w-384*s)/2)/s;y=(y-(h-288*s)/2)/s;
            return wearing ? ((x>=167&&x<=186&&y>=124&&y<=171)||(x>=174&&x<=192&&y>=95&&y<=119))
                           : (x>=218&&x<=283&&y>=207&&y<=247);
        }
        bool BeachPreviewHit(MouseButtonEventArgs e){
            if(!HasBeachPreview || beachChangeAt>=0)return false;
            var frame=sprite.Source as BitmapSource;
            if(frame==null || (!StaticBeach && (!beachBasket.Showing || !Object.ReferenceEquals(frame,basketFrame))))return false;
            var pt=e.GetPosition(sprite);
            double scale=Math.Min(sprite.ActualWidth/frame.PixelWidth,sprite.ActualHeight/frame.PixelHeight);
            if(scale<=0)return false;
            double x=(pt.X-(sprite.ActualWidth-frame.PixelWidth*scale)/2)/scale;
            double y=(pt.Y-(sprite.ActualHeight-frame.PixelHeight*scale)/2)/scale;
            return BeachBasketClock.Hit(x,y,frame.PixelWidth==192) && sprite.IsCharacterPixel(pt);
        }
        BitmapSource[] BeachSheet(bool wearing){
            var sheet=wearing?beachOff:beachOn;
            if(sheet!=null)return sheet;
            var stem=wearing?"chitoge-beach-jacket-off":"chitoge-beach-jacket-on";
            var stage=app.Asset(stem+"-aligned.png");
            bool aligned=Studio.HasBeachMotion(ChitogeWardrobe.CoveredArt) && File.Exists(stage);
            int w=aligned?192:384, h=aligned?208:288;
            var src=Ui.Bitmap(aligned?stage:app.Asset(stem+".png"));
            if(src==null || src.PixelWidth!=4*w || src.PixelHeight!=2*h)throw new InvalidDataException("Invalid beach preview sheet.");
            sheet=new BitmapSource[8];
            for(int i=0;i<sheet.Length;i++){
                var crop=new CroppedBitmap(src,new Int32Rect(i%4*w,i/4*h,w,h));
                crop.Freeze();sheet[i]=crop;
            }
            if(wearing)beachOff=sheet;else beachOn=sheet;
            return sheet;
        }
        BitmapSource[][] BeachStill(string key){
            var still=BeachSheet(key==ChitogeWardrobe.CoveredArt)[0];
            var rows=new BitmapSource[Counts.Length][];
            for(int i=0;i<rows.Length;i++){
                rows[i]=new BitmapSource[Counts[i]];
                for(int j=0;j<rows[i].Length;j++)rows[i][j]=still;
            }
            return rows;
        }
        void TickBeachPreview(long now) {
            if(beachChangeAt>=0){
                int i=BeachPreviewCel(beachWasWearing,now-beachChangeAt);
                if(i>=0){PresentFrame(BeachSheet(beachWasWearing)[i]);return;}
                beachChangeAt=-1;
                app.Data.ChitogeBeachJacket=!beachWasWearing;
                app.Save();Sync();return;
            }
            PresentFrame(BeachSheet(app.Data.ChitogeBeachJacket)[0]);
        }
    }
}