using System;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

namespace DeskMate
{
    public partial class SaveData { public bool TypingCompanionEnabled; }
    public sealed partial class PetWindow
    {
        Forms.ToolStripMenuItem typingItem;
        readonly TypingRhythm typingRhythm = new TypingRhythm();
        BitmapSource[] typingArt;
        string typingArtId;
        bool SupportsTyping { get { return !StaticBeach && TypingRhythm.AssetFor(currentArtId)!=null &&
            (!ChitogeWardrobe.IsBeach(currentArtId) || Studio.HasBeachAsset(TypingRhythm.AssetFor(currentArtId))); } }
        bool typingRegistered, typingShowing;
        long typingRegistrationRetry;
        const uint RawHeaderOnly = 0x10000005;

        // Receives keyboard packets only when explicitly enabled and visible in
        // the supported outfit. The packet is not decoded into key IDs or text.
        // For the keyboard payload, the only field ever read is the make/break flags.
        [StructLayout(LayoutKind.Explicit, Size=40)]
        struct TypingPacket
        {
            [FieldOffset(0)] public uint Type;
            [FieldOffset(18)] public ushort Flags32;
            [FieldOffset(26)] public ushort Flags64;
        }

        [DllImport("user32.dll", EntryPoint="GetRawInputData")]
        static extern uint ReadTypingPacket(IntPtr input,uint command,out TypingPacket packet,ref uint size,uint headerSize);

        bool WantsTypingInput
        {
            get {return !disposed && handle!=IntPtr.Zero && app.Data.TypingCompanionEnabled &&
                    SupportsTyping && IsVisible && !app.Data.Quiet && !manuallyHidden && !fullscreenHidden;}
        }
        void SyncTypingInput(long now)
        {
            bool want=WantsTypingInput;
            if(want==typingRegistered || (want && now<typingRegistrationRetry))return;
            var device=new RawDevice {UsagePage=1,Usage=6,Flags=want?InputSink:RemoveDevice,
                Target=want?handle:IntPtr.Zero};
            if(RegisterRawInputDevices(ref device,1,(uint)Marshal.SizeOf(typeof(RawDevice))))
            {typingRegistered=want;typingRegistrationRetry=0;}
            else typingRegistrationRetry=now+1500;
        }
        void SetTypingCompanion(bool enabled)
        {
            app.Data.TypingCompanionEnabled=enabled;
            typingItem.Checked=enabled;
            if(!enabled)ClearTypingPose();
            typingRegistrationRetry=0;
            SyncTypingInput(clock.ElapsedMilliseconds);
            app.Save();
        }
        bool CanRenderTyping(long now)
        {
            return WantsTypingInput && !InBedtime && !CompanionOccupied() && !perchAligned && perchTarget==IntPtr.Zero &&
                !PaperPlaneActive && !ShowingMovie && !WalkingToMovie && !movieManual && !app.FocusActive &&
                !ShowingCatCameo && !ShowingDesktopScene && hideScene==null && kuronekoClip==null &&
                !kuronekoClicks.HasPending && activePoses==null && bridgeKind==null && now>=effectUntil;
        }
        IntPtr HandleTypingInput(IntPtr window,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
        {
            if(message!=MouseInputMessage || !typingRegistered || !WantsTypingInput)return IntPtr.Zero;
            long now=clock.ElapsedMilliseconds;
            if(!CanRenderTyping(now))return IntPtr.Zero;
            TypingPacket packet;
            uint size=HeaderSize;
            if(ReadTypingPacket(lParam,RawHeaderOnly,out packet,ref size,HeaderSize)!=HeaderSize || packet.Type!=1)
                return IntPtr.Zero;
            uint expected=HeaderSize+16;
            size=expected;
            if(ReadTypingPacket(lParam,ReadInput,out packet,ref size,HeaderSize)!=expected ||
               ((IntPtr.Size==8 ? packet.Flags64 : packet.Flags32)&1)!=0)return IntPtr.Zero;
            if(typingRhythm.Pulse(now))RenderTypingPose(now);
            return IntPtr.Zero; // Never consume/block the foreground app's input.
        }
        bool RenderTypingPose(long now)
        {
            int cel=typingRhythm.Frame(now);
            if(cel<0 || !CanRenderTyping(now)){ClearTypingPose();return false;}
            if(typingArtId!=currentArtId){
                typingArtId=currentArtId;
                typingArt=LoadPerchAtlas(TypingRhythm.AssetFor(currentArtId),6);
            }
            if(typingArt==null){ClearTypingPose();return false;}
            typingShowing=true;
            ShowPose(typingArt[cel]);
            return true;
        }
        void ClearTypingPose()
        {
            typingRhythm.Reset();
            if(!typingShowing)return;
            typingShowing=false;
            if(typingArt!=null && System.Array.IndexOf(typingArt,sprite.Source as BitmapSource)>=0)
                DrawFrame(Idle,0);
        }
    }
}
