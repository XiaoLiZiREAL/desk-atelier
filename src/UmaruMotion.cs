using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace DeskMate {
    public partial class PetWindow {
        UmaruFormClock umaruClock;
        BitmapSource[] umaruHome,umaruSchool;
        long umaruActionAt=-1,umaruNextAction;
        string umaruAction,umaruTouch="tap-hand";
        int umaruNextBeat;
        bool UmaruOwnsSprite {get{return umaruClock!=null && (umaruActionAt>=0 || umaruClock.Beat!=UmaruBeat.Waiting);}}
        static readonly string[] UmaruHomeActions={"manga","cola","game-full","chips","tantrum","rest"};
        static readonly string[] UmaruSchoolActions={"review","rest","focus","bow"};
        static readonly int[] UmaruActionScore={210,215,240,765,230,235};
        static readonly int[] UmaruPropScore={130,210,150,210,240,250,760,540,240,170,210,180};
        static readonly int[] UmaruReadScore={220,420,650,295,980,290};
        static readonly int[] UmaruTapScore={130,120,160,460,155,190};
        bool umaruTicked,umaruUnavailable;
        int umaruFrame=-1;
        UmaruBeat umaruLastBeat;
        internal string UmaruActiveArt {
            get { return currentArtId==UmaruPack.HomeArt?UmaruPack.HomeArt:UmaruPack.OutsideArt; }
        }
        void ResetUmaru(long now) {
            umaruClock=character==UmaruPack.Role?new UmaruFormClock(now,UmaruForm.Outside):null;
            umaruHome=umaruSchool=null;umaruActionAt=-1;umaruNextBeat=0;umaruNextAction=now+10000;umaruUnavailable=false;umaruFrame=-1;
        }
        BitmapSource[] LoadUmaruClip(string stem) {
            string path=app.Asset("motion-"+stem+".png");
            if(!File.Exists(path))return null;
            try {
                BitmapSource sheet;
                using(var stream=File.OpenRead(path))
                    sheet=new PngBitmapDecoder(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad).Frames[0];
                const int w=192,h=208,cols=6;
                if(sheet.PixelWidth!=cols*w||sheet.PixelHeight%h!=0||sheet.PixelHeight<h||sheet.PixelHeight>3*h)return null;
                var poses=new BitmapSource[cols*sheet.PixelHeight/h];
                for(int i=0;i<poses.Length;i++){
                    var cel=new CroppedBitmap(sheet,new System.Windows.Int32Rect(i%cols*w,i/cols*h,w,h));
                    cel.Freeze();poses[i]=cel;
                }
                return poses;
            }catch(IOException){return null;}
             catch(UnauthorizedAccessException){return null;}
             catch(System.IO.FileFormatException){return null;}
             catch(NotSupportedException){return null;}
        }
        bool TryUmaruTransition(long now) {
            if(umaruClock==null||umaruUnavailable||!Studio.HasUmaruPack)return false;
            if(!IsVisible||app.Data.Quiet||app.FocusActive||MusicPlaying||pressing||dragging||
                row!=Idle||now<effectUntil||visitor!=null||activePoses!=null||typingShowing||
                hideScene!=null||ShowingDesktopScene||ToolOpen())return false;
            if(umaruHome==null||umaruSchool==null){
                umaruHome=LoadUmaruClip(UmaruPack.GoingHome);umaruSchool=LoadUmaruClip(UmaruPack.GoingOut);
                if(umaruHome==null||umaruSchool==null){umaruUnavailable=true;return false;}
            }
            umaruTicked=true;
            umaruClock.Tick(now,true,umaruActionAt<0,true);
            UmaruBeat beat=umaruClock.Beat;
            if(beat==UmaruBeat.Waiting){
                umaruFrame=-1;
                string next=UmaruPack.ArtId(umaruClock.Form);
                if(next==currentArtId)return TryUmaruAction(now);
                var nextFrames=LoadArt(next,true);
                ClearTypingPose();nearbySince=0;
                currentArtId=next;frames=nextFrames;umaruActionAt=-1;umaruNextBeat=0;umaruNextAction=now+5000;currentFrame=currentRow=-1;
                DrawFrame(Idle,0);return true;
            }
            var poses=beat==UmaruBeat.GoingHome?umaruHome:umaruSchool;
            int index=Math.Min(poses.Length-1,(int)(umaruClock.Phase*poses.Length/UmaruFormClock.TransitionLength));
            if(index!=umaruFrame||beat!=umaruLastBeat||currentRow>=0){
                umaruLastBeat=beat;umaruFrame=index;ShowPose(poses[index]);
            }
            var step=TimeSpan.FromMilliseconds(34);
            if(timer.Interval!=step)timer.Interval=step;
            return true;
        }
        void RememberUmaruTouch(Point at){
            if(!UmaruPack.IsArt(currentArtId) || sprite.ActualHeight<=0 || sprite.ActualWidth<=0)return;
            double x=at.X/sprite.ActualWidth, y=at.Y/sprite.ActualHeight;
            bool home=currentArtId==UmaruPack.HomeArt;
            umaruTouch=y<(home?.57:.33)?"tap-head":y>.77?"tap-feet":
                (x<.40 || x>.61)?"tap-hand":"tap-clothes";
        }
        bool QueueUmaruTouch(){
            if(!UmaruPack.IsArt(currentArtId)||umaruClock==null||umaruClock.Beat!=UmaruBeat.Waiting||
               app.Data.Quiet||app.FocusActive||MusicPlaying||controllerParked||visitor!=null||perchAligned||
               hideScene!=null||activePoses!=null||InBedtime||ShowingMovie||WalkingToMovie||row!=Idle)return false;
            var clip=ActionFrames(character,umaruTouch);
            if(clip==null || clip.Length!=6)return false;
            umaruAction=umaruTouch;umaruActionAt=clock.ElapsedMilliseconds;umaruFrame=-1;
            return true;
        }
        bool TryUmaruMusic(long now){
            if(!UmaruPack.IsArt(currentArtId)||app.Data.Quiet||app.FocusActive||visitor!=null||!MusicPlaying)return false;
            var cels=ActionFrames(character,"listenbeat");
            if(cels==null||cels.Length!=6)return false;
            int cel=(int)(now/(currentArtId==UmaruPack.HomeArt?160:215)%cels.Length);
            if(!Object.ReferenceEquals(sprite.Source,cels[cel]))ShowPose(cels[cel]);
            return true;
        }
        bool TryUmaruAction(long now){
            bool home=currentArtId==UmaruPack.HomeArt;
            if(umaruActionAt<0){
                if(now<umaruNextAction)return false;
                var order=home?UmaruHomeActions:UmaruSchoolActions;
                umaruAction=order[umaruNextBeat++%order.Length];umaruActionAt=now;umaruFrame=-1;
            }
            var poses=ActionFrames(character,umaruAction);
            var score=umaruAction.StartsWith("tap-",StringComparison.Ordinal)?UmaruTapScore:umaruAction=="manga"?UmaruReadScore:poses!=null && poses.Length==12?UmaruPropScore:UmaruActionScore;
            long age=Math.Max(0,now-umaruActionAt);
            if(poses!=null && poses.Length==score.Length){
                for(int i=0;i<score.Length;i++){
                    if(age<score[i]){
                        if(!Object.ReferenceEquals(sprite.Source,poses[i]))ShowPose(poses[i]);
                        var step=TimeSpan.FromMilliseconds(34);
                        if(timer.Interval!=step)timer.Interval=step;
                        return true;
                    }
                    age-=score[i];
                }
            }
            umaruActionAt=-1;umaruNextAction=now+(home?11000:18000);
            return false;
        }
        BitmapSource[][] LoadUmaruHideCels(string role){
            var actors=LoadUmaruClip(role+"-peek");
            if(actors==null || actors.Length!=12 || role!=currentArtId)return null;
            var result=new BitmapSource[2][];
            var index=new[]{0,1,2,3,0,0,0,0,0,0,0,0,0,0,0,0,0,6,7,8,9,10,11,0,3,4,5,6,7,8,4,5,6,7,8,3};
            for(int direction=0;direction<2;direction++){
                var cels=new BitmapSource[48];
                var side=new BitmapSource[12];
                for(int i=0;i<side.Length;i++){
                    if(direction==0)side[i]=actors[i];
                    else{var flip=new TransformedBitmap(actors[i],new ScaleTransform(-1,1));flip.Freeze();side[i]=flip;}
                }
                for(int i=0;i<36;i++)cels[i]=side[index[i]];
                Array.Copy(frames[direction==0?Right:Leftward],0,cels,36,8);
                cels[44]=side[2];cels[45]=side[3];cels[46]=side[4];cels[47]=side[5];result[direction]=cels;
            }
            return result;
        }
        void AdvanceUmaruPause(long now){
            if(!umaruTicked&&umaruClock!=null){
                umaruClock.Tick(now,false,false,true);umaruFrame=-1;
                if(umaruActionAt>=0){umaruActionAt=-1;umaruNextAction=now+9000;}
            }
        }
    }
}
