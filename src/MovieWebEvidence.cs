using System;
using System.Text.RegularExpressions;
namespace DeskMate {
 internal enum MovieWebSite {Other,Bilibili,Douyu,Douyin}
 internal static class MovieWebEvidence {
  static readonly Regex NumericRoom=new Regex(@"^/[0-9]+/?$",RegexOptions.CultureInvariant);
  static readonly Regex AudioLabel=new Regex(@"(?:^|[\s,，.。:：—\-])(?:audio playing|playing audio|正在播放音频|正在播放音訊|播放音频中|正在播放声音|正在播放音效)[.。\s]*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  internal static MovieWebSite Site(string address){
   if(String.IsNullOrWhiteSpace(address)||address.Length>4096)return MovieWebSite.Other;
   Uri u;
   if(!Uri.TryCreate(address.IndexOf("://",StringComparison.Ordinal)<0?"https://"+address:address,UriKind.Absolute,out u)
      || (u.Scheme!="https" && u.Scheme!="http") || u.UserInfo.Length!=0)return MovieWebSite.Other;
   var h=u.Host.ToLowerInvariant();var p=u.AbsolutePath.ToLowerInvariant();
   if(((h=="www.bilibili.com"||h=="bilibili.com")&&(p.StartsWith("/video/")||p.StartsWith("/bangumi/play/")||p.StartsWith("/cheese/play/")))
       ||(h=="live.bilibili.com"&&NumericRoom.IsMatch(p)))return MovieWebSite.Bilibili;
   if((h=="www.douyu.com"||h=="douyu.com")&&(NumericRoom.IsMatch(p)||p.StartsWith("/topic/")))return MovieWebSite.Douyu;
   if(h=="v.douyu.com" && p.StartsWith("/show/"))return MovieWebSite.Douyu;
   if((h=="www.douyin.com"||h=="douyin.com")&&(p=="/"||p=="/recommend"||p.StartsWith("/video/")))return MovieWebSite.Douyin;
   if(h=="live.douyin.com"&&NumericRoom.IsMatch(p))return MovieWebSite.Douyin;
   return MovieWebSite.Other;
  }
  static readonly Regex TabAudioButton = new Regex(@"^(?:mute (?:this )?tab|将(?:此)?标签页静音|(?:将)?(?:此|该)?标签页(?:设为)?静音|静音(?:此|该)?标签页|將(?:這個|此)?分頁設為靜音|將(?:這個|此)?分頁靜音)$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  internal static bool IsMuteAction(string label){return label!=null&&label.Length<60&&TabAudioButton.IsMatch(label.Trim());}
  internal static bool IsDouyuPageTitle(string s){return s!=null&&s.Length<300&&s.TrimEnd().EndsWith("斗鱼直播",StringComparison.Ordinal);}
  internal static string DouyuLiveKey(string s){
   if(!IsDouyuPageTitle(s))return null;
   int i=s.IndexOf('_');if(i<0)return null;
   return NormalizeMedia(s.Substring(0,i));
  }
  static string NormalizeMedia(string s){
   if(String.IsNullOrWhiteSpace(s)||s.Length>280)return null;
   string n=Regex.Replace(s,@"[^\p{L}\p{Nd}]","").ToLowerInvariant();
   return n.Length>=4?n:null;
  }
  internal static bool MatchesLiveMedia(string browser,string key,string source,string sessionTitle){
   if(String.IsNullOrEmpty(key)||String.IsNullOrEmpty(source))return false;
   var name=source.ToLowerInvariant();
   bool same=browser=="chrome"&&(name=="chrome"||name.StartsWith("chrome.")||name.EndsWith("\\chrome.exe")) ||
     browser=="msedge"&&(name=="msedge"||name.StartsWith("microsoft.microsoftedge")||name.StartsWith("msedge.")||name.EndsWith("\\msedge.exe"));
   if(!same)return false;
   string candidate=IsDouyuPageTitle(sessionTitle)?DouyuLiveKey(sessionTitle):NormalizeMedia(sessionTitle);
   if(candidate==null)return false;
   foreach(var k in key.Split('|'))if(k==candidate)return true;
   return false;
  }
  internal static string DouyuHeadingsKey(string[] headings){
   if(headings==null)return null;
   var keys=new System.Collections.Generic.List<string>();
   foreach(var heading in headings){
    var n=NormalizeMedia(heading);
    if(n!=null && !keys.Contains(n))keys.Add(n);
    if(keys.Count>=3)break;
   }
   return keys.Count==0?null:String.Join("|",keys);
  }
  internal static bool IsDouyuRoom(string address){
   if(Site(address)!=MovieWebSite.Douyu)return false;
   Uri u;if(!Uri.TryCreate(address.IndexOf("://",StringComparison.Ordinal)<0?"https://"+address:address,UriKind.Absolute,out u))return false;
   if(u.Host!="www.douyu.com"&&u.Host!="douyu.com")return false;
   if(NumericRoom.IsMatch(u.AbsolutePath))return true;
   return u.AbsolutePath.StartsWith("/topic/",StringComparison.OrdinalIgnoreCase) &&
      Regex.IsMatch(u.Query,@"(?:[?&])rid=[1-9][0-9]{0,14}(?:&|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
  }
  internal static bool IsAudible(string selectedTabLabel){return !String.IsNullOrEmpty(selectedTabLabel)&&AudioLabel.IsMatch(selectedTabLabel);}
  internal static readonly string[] DouyuVideoIds={"js-player-video-case","js-player-video-first","js-player-multicontainer"};
  internal static bool IsPlayer(MovieWebSite site,string id,string name){
   id=(id??"").ToLowerInvariant();name=(name??"").Trim();
   if(site==MovieWebSite.Bilibili)return id=="playerwrap"||id=="bilibili-player"||id=="bilibiliplayer"||
      name=="哔哩哔哩播放器"||name.Equals("Bilibili Player",StringComparison.OrdinalIgnoreCase);
   if(site==MovieWebSite.Douyu)return id=="js-player-video-case"||id=="js-player-video-first"||id=="js-player-multicontainer"||id=="js-player-controlbar";
   if(site==MovieWebSite.Douyin)return id=="douyin-player"||id=="video-player"||id=="xgplayer"||
      name=="抖音播放器"||name.Equals("Douyin Player",StringComparison.OrdinalIgnoreCase);
   return false;
  }
  static readonly Regex ClockPair=new Regex(@"^\s*(?<now>(?:[0-9]{1,3}:)?[0-9]{1,2}:[0-9]{2})\s*[/／]\s*(?<end>(?:[0-9]{1,3}:)?[0-9]{1,2}:[0-9]{2})\s*$",RegexOptions.CultureInvariant);
  static int Seconds(string v){
   int sum=0;
   foreach(var s in v.Split(':'))sum=sum*60+Int32.Parse(s,System.Globalization.CultureInfo.InvariantCulture);
   return sum;
  }
  internal static bool Clock(string text,out int at,out int end){
   at=end=0;
   if(String.IsNullOrEmpty(text)||text.Length>36)return false;
   var m=ClockPair.Match(text);if(!m.Success)return false;
   at=Seconds(m.Groups["now"].Value);end=Seconds(m.Groups["end"].Value);
   return end>0&&at<=end;
  }
  internal static MovieSignal Resolve(MovieWebSite site,bool player,bool audible,MovieSignal controls,bool isDirectLiveRoom=false){
   if(controls==MovieSignal.Playing||controls==MovieSignal.Paused)return controls;
   if(site!=MovieWebSite.Other && (player || (site==MovieWebSite.Douyu && isDirectLiveRoom)) && audible)return MovieSignal.Playing;
   return MovieSignal.Unknown;
  }
 }
 internal sealed class MovieBrowserAnchor {
  IntPtr last;
  internal IntPtr Observe(IntPtr current,bool browser,bool pet,Func<IntPtr,bool> active){
   if(browser){last=current;return current;}
   if(pet && last!=IntPtr.Zero && active(last))return last;
   last=IntPtr.Zero;return last;
  }
 }
 internal sealed class MovieWebClock {
  string key; int at,end; long last,changed; bool started;
  internal MovieSignal Observe(string k,int pos,int duration,long now){
   if(k==null||k!=key||duration!=end||now<last||now-last>3200){
    key=k;at=pos;end=duration;changed=last=now;started=false;return MovieSignal.Unknown;
   }
   long gap=now-last;last=now;
   if(pos>=duration)return MovieSignal.Ended;
   int d=pos-at;
   if(d!=0){
    changed=now;at=pos;
    if(d<0||d>Math.Max(2,gap/480+1)){started=false;return MovieSignal.Seeking;}
    started=true;return MovieSignal.Playing;
   }
   if(started && now-changed<=1800)return MovieSignal.Playing;
   if(now-changed>=2400 || started)return MovieSignal.Paused;
   return MovieSignal.Unknown;
  }
 }
}
