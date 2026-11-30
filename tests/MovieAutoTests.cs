using System;
using DeskMate;
class MovieAutoTests {
 static void Check(bool v){if(!v)throw new Exception("movie assert");}
 static int Main(){
  MovieSignal state;
  Check(MovieControlEvidence.Classify("Pause (k)","Full screen (f)","Seek slider",out state)&&state==MovieSignal.Playing);
  Check(MovieControlEvidence.Classify("播放 (k)","退出全屏","进度条",out state)&&state==MovieSignal.Paused);
  Check(!MovieControlEvidence.Classify("暂停","","进度条",out state));
  Check(!MovieControlEvidence.Classify("Play all","Full screen","volume slider",out state));
  var roles=new[]{"kuroneko-home","kuroneko","rem","kurisu","hitori","mutsumi","mutsumi-stage","steve"};
  foreach(string r in roles){
   var b=new MovieBeat();Check(MovieBeat.Supports(r));b.Start(0,r);
   Check(b.Step(0,MovieSignal.Playing)==0);
   Check(b.Step(2000,MovieSignal.Playing)==6);
   Check(b.Step(2400,MovieSignal.Paused)==6);
   Check(b.Step(4600,MovieSignal.Paused)==15);
   Check(b.Step(4900,MovieSignal.Buffering)==15);
   Check(b.Step(5200,MovieSignal.Playing)==16);
   Check(b.Step(6100,MovieSignal.Playing)==6);
   Check(b.Step(7200,MovieSignal.Lost)==18);
   Check(b.Step(9000,MovieSignal.Lost)==-1);
  }
  Console.WriteLine("PASS browser control evidence and playback sequence across eight variants");
  return 0;
 }
}
