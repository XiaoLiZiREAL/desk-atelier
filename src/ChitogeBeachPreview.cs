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
        bool StaticBeach {get{return Studio.HasChitogeBeachPreview && !Studio.HasChitogeBeachOutfit && ChitogeWardrobe.IsBeach(currentArtId);}}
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
            if(!StaticBeach||beachChangeAt>=0)return false;
            var pt=e.GetPosition(sprite);
            return BeachPreviewHit(app.Data.ChitogeBeachJacket,pt.X,pt.Y,sprite.ActualWidth,sprite.ActualHeight);
        }
        BitmapSource[] BeachSheet(bool wearing){
            var sheet=wearing?beachOff:beachOn;
            if(sheet!=null)return sheet;
            var src=Ui.Bitmap(app.Asset(wearing?"chitoge-beach-jacket-off.png":"chitoge-beach-jacket-on.png"));
            if(src==null || src.PixelWidth!=1536 || src.PixelHeight!=576)throw new InvalidDataException("Invalid beach preview sheet.");
            sheet=new BitmapSource[8];
            for(int i=0;i<sheet.Length;i++){
                var crop=new CroppedBitmap(src,new Int32Rect(i%4*384,i/4*288,384,288));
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