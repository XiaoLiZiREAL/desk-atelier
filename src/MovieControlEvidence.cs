using System;
using System.Text.RegularExpressions;
namespace DeskMate {internal static class MovieControlEvidence {
  internal static readonly Regex Full=new Regex(@"full\s*screen|全屏|全螢幕|全熒幕",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  internal static readonly Regex Seek=new Regex(@"seek|timeline|progress|进度|進度|时间轴",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  internal static readonly Regex Pause=new Regex(@"^(pause(?:\b|[ (（])|暂停|暫停)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  internal static readonly Regex Play=new Regex(@"^(play(?:$|[ (（])|播放(?:$|[ (（])|继续播放|繼續播放)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  internal static readonly Regex Time=new Regex(@"\b\d{1,2}:\d{2}(?::\d{2})?\b");
  internal static bool Classify(string play,string full,string seek,out MovieSignal signal) {
   signal=MovieSignal.Unknown;
   if(!Full.IsMatch(full??"") || !(Seek.IsMatch(seek??"") || Time.IsMatch(seek??"")))return false;
   if(Pause.IsMatch(play??"")){signal=MovieSignal.Playing;return true;}
   if(Play.IsMatch(play??"")){signal=MovieSignal.Paused;return true;}
   return false;
  }
}}
