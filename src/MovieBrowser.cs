using System;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace DeskMate {
 internal sealed class MovieBrowser {
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out WinRect rect);
  [StructLayout(LayoutKind.Sequential)] struct WinRect {internal int L,T,R,B;}
  internal MovieArea WindowArea {get;private set;}
  internal string LiveKey {get;private set;}
  internal string LiveBrowser {get;private set;}
  internal bool LiveRoomSeen {get;private set;}
  readonly MovieBrowserAnchor anchor=new MovieBrowserAnchor();
  internal MovieArea PlayerArea {get;private set;}
  readonly MovieWebClock clock=new MovieWebClock();
  internal MovieSignal Sample(IntPtr petWindow) {
   var foreground=GetForegroundWindow();
   bool browser=IsBrowser(foreground);
   return SampleWindow(anchor.Observe(foreground,browser,foreground!=IntPtr.Zero && foreground==petWindow,
      h=>IsWindowVisible(h) && !IsIconic(h) && IsBrowser(h)));
  }
  static bool IsBrowser(IntPtr h){
   try{
    uint id;if(h==IntPtr.Zero || GetWindowThreadProcessId(h,out id)==0)return false;
    using(var p=Process.GetProcessById((int)id))return p.ProcessName.Equals("chrome",StringComparison.OrdinalIgnoreCase) ||
       p.ProcessName.Equals("msedge",StringComparison.OrdinalIgnoreCase);
   }catch(Exception){return false;}
  }
  internal MovieSignal SampleWindow(IntPtr h) {
   PlayerArea=null;WindowArea=null;LiveKey=LiveBrowser=null;LiveRoomSeen=false;
   try{
    uint id;
    if(h==IntPtr.Zero || GetWindowThreadProcessId(h,out id)==0)return MovieSignal.Unknown;
    string app;
    using(var process=Process.GetProcessById((int)id))app=process.ProcessName.ToLowerInvariant();
    if(app!="chrome" && app!="msedge")return MovieSignal.Unknown;
    var root=AutomationElement.FromHandle(h);
    if(root==null)return MovieSignal.Unknown;
    var doc=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Document));
    if(doc==null)return MovieSignal.Unknown;
    // Do not read history, cookies or DOM; only the visible address control and selected
    // tab, then process these values locally without writing them anywhere.
    bool isDirectLiveRoom;
    bool topicRoom;
    var site=ReadSite(root,out isDirectLiveRoom,out topicRoom);
    string title=(site==MovieWebSite.Douyu||site==MovieWebSite.Other)?doc.Current.Name:null;
    if(MovieWebEvidence.IsDouyuPageTitle(title) && site==MovieWebSite.Other) {
     var livePlayer=FindPlayer(doc,MovieWebSite.Douyu);
     if(livePlayer!=null){site=MovieWebSite.Douyu;isDirectLiveRoom=true;}
    }
    if(site==MovieWebSite.Douyu && isDirectLiveRoom){
     LiveRoomSeen=true;LiveKey=MovieWebEvidence.DouyuLiveKey(title);LiveBrowser=app;
    }
    if(site!=MovieWebSite.Other){
     WinRect window;
     if(GetWindowRect(h,out window) && window.R-window.L>=260 && window.B-window.T>=160)
       WindowArea=new MovieArea(window.L,window.T,window.R,window.B);
    }
    bool audible=site!=MovieWebSite.Other && AudibleTab(root);
    var player=site==MovieWebSite.Other?null:FindPlayer(doc,site);
    // On a topic page, the title often names the promo, not the actual stream.
    // Match the live heading only in the verified room with a visible player.
    if(topicRoom){
     LiveRoomSeen=true;
     var keys=player==null?null:LiveHeadings(doc);
     if(keys!=null)LiveKey=LiveKey==null?keys:LiveKey+"|"+keys;
     if(player==null){LiveKey=null;LiveBrowser=null;}
     else if(HasLiveGate(doc)){LiveKey=null;return MovieSignal.Unknown;}
    }
    if(player!=null && player.Current.AutomationId!="js-player-controlbar"){
     var b=player.Current.BoundingRectangle;var viewport=doc.Current.BoundingRectangle;
     b.Intersect(viewport);
     if(!b.IsEmpty && b.Width>=208 && b.Height>=122 && b.Width<16384 && b.Height<16384 &&
        Math.Abs(b.X)<50000 && Math.Abs(b.Y)<50000)
      PlayerArea=new MovieArea((int)Math.Floor(b.Left),(int)Math.Floor(b.Top),(int)Math.Ceiling(b.Right),(int)Math.Ceiling(b.Bottom));
    }
    var sel=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
      new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Slider));
    var walker=TreeWalker.ControlViewWalker;
    var sw=Stopwatch.StartNew();
    var all=(player??doc).FindAll(TreeScope.Descendants,sel);
    for(int i=0;i<Math.Min(240,all.Count) && sw.ElapsedMilliseconds<260;i++){
     var node=all[i];string name=(node.Current.Name??"").Trim();
     if(name.Length>60 || !(MovieControlEvidence.Pause.IsMatch(name)||MovieControlEvidence.Play.IsMatch(name)))continue;
     var parent=walker.GetParent(node);
     for(int level=0;parent!=null && level<3 && sw.ElapsedMilliseconds<270;level++,parent=walker.GetParent(parent)){
      if(parent.Current.ControlType==ControlType.Document)break;
      var near=parent.FindAll(TreeScope.Descendants,sel);
      if(near.Count>45)break;
      string fullscreen="",seek="";
      for(int j=0;j<near.Count && sw.ElapsedMilliseconds<275;j++){
       var n=near[j];string s=n.Current.Name??"";
       if(MovieControlEvidence.Full.IsMatch(s))fullscreen=s;
       if(n.Current.ControlType==ControlType.Slider && (MovieControlEvidence.Seek.IsMatch(s)||MovieControlEvidence.Time.IsMatch(s)))seek=s;
      }
      MovieSignal movie;
      if(MovieControlEvidence.Classify(name,fullscreen,seek,out movie))return movie;
     }
    }
    var evidence=MovieWebEvidence.Resolve(site,player!=null,audible,MovieSignal.Unknown,isDirectLiveRoom && !topicRoom);
    if(player!=null){
     int at,end;
     if(ReadClock(player,out at,out end)){
      // Runtime IDs distinguish different documents without storing title or URL.
      string k=h.ToInt64()+":"+String.Join(",",doc.GetRuntimeId());
      var timed=clock.Observe(k,at,end,DateTime.UtcNow.Ticks/TimeSpan.TicksPerMillisecond);
      if(timed!=MovieSignal.Unknown)return timed;
     }
    }
    return evidence;
   }catch(Exception){}
   return MovieSignal.Unknown;
  }
  static MovieWebSite ReadSite(AutomationElement root,out bool isDirectLiveRoom,out bool topicRoom){
   isDirectLiveRoom=topicRoom=false;
   var edit=new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit);
   var address=new OrCondition(
     new PropertyCondition(AutomationElement.NameProperty,"Address and search bar",PropertyConditionFlags.IgnoreCase),
     new PropertyCondition(AutomationElement.NameProperty,"地址和搜索栏"),
     new PropertyCondition(AutomationElement.NameProperty,"地址和搜尋列"),
     new PropertyCondition(AutomationElement.NameProperty,"地址栏"),
     new PropertyCondition(AutomationElement.NameProperty,"在地址栏中搜索或输入 Web 地址"),
     new PropertyCondition(AutomationElement.NameProperty,"Search or enter web address",PropertyConditionFlags.IgnoreCase));
   var finder=new AndCondition(edit,address);
   var node=root.FindFirst(TreeScope.Descendants,finder);
   object pattern;
   if(node==null || !node.TryGetCurrentPattern(ValuePattern.Pattern,out pattern))return MovieWebSite.Other;
   // Ignore temporary text in an address bar being edited.
   if(node.Current.HasKeyboardFocus)return MovieWebSite.Other;
   var value=((ValuePattern)pattern).Current.Value;
   var site=MovieWebEvidence.Site(value);
   isDirectLiveRoom=site==MovieWebSite.Douyu && MovieWebEvidence.IsDouyuRoom(value);
   topicRoom=isDirectLiveRoom && value.IndexOf("/topic/",StringComparison.OrdinalIgnoreCase)>=0;
   return site;
  }
  static string LiveHeadings(AutomationElement doc){
   try{
    // Chromium on Windows exposes document headings as text with an HTML heading type.
    var all=doc.FindAll(TreeScope.Descendants,new OrCondition(
     new PropertyCondition(AutomationElement.LocalizedControlTypeProperty,"heading",PropertyConditionFlags.IgnoreCase),
     new PropertyCondition(AutomationElement.LocalizedControlTypeProperty,"标题"),
     new PropertyCondition(AutomationElement.LocalizedControlTypeProperty,"標題")));
    var names=new System.Collections.Generic.List<string>();
    for(int i=0;i<Math.Min(all.Count,8);i++){var node=all[i].Current;if(!node.IsOffscreen)names.Add(node.Name);}
    return MovieWebEvidence.DouyuHeadingsKey(names.ToArray());
   }catch(Exception){return null;}
  }
  static bool HasLiveGate(AutomationElement doc){
   // Text from the account-wall UI is not a playback signal.
   return doc.FindFirst(TreeScope.Descendants,new AndCondition(
    new PropertyCondition(AutomationElement.IsOffscreenProperty,false),
    new OrCondition(
     new PropertyCondition(AutomationElement.NameProperty,"斗鱼APP扫码登录"),
     new PropertyCondition(AutomationElement.NameProperty,"您的浏览器不支持视频自动播放"))))!=null;
  }
  static bool AudibleTab(AutomationElement root){
   // Ignore tabs inside the website. Chrome can select multiple tabs; don't let
   // a highlighted background tab stand in for the active tab.
   var tabs=root.FindAll(TreeScope.Descendants,new AndCondition(
    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.TabItem),
    new OrCondition(new PropertyCondition(SelectionItemPattern.IsSelectedProperty,true),
                    new PropertyCondition(AutomationElement.HasKeyboardFocusProperty,true))));
   var walker=TreeWalker.RawViewWalker;
   AutomationElement sel=null;
   for(int i=0;i<Math.Min(16,tabs.Count);i++){
    var tab=tabs[i];if(tab.Current.IsOffscreen)continue;
    var parent=walker.GetParent(tab);bool insidePage=false;
    int depth=0;
    while(parent!=null && !parent.Equals(root) && depth++<14){
     if(parent.Current.ControlType==ControlType.Document){insidePage=true;break;}
     parent=walker.GetParent(parent);
    }
    if(insidePage || parent==null || !parent.Equals(root))continue;
    if(sel!=null)return false;
    sel=tab;
   }
   if(sel==null)return false;
   if(MovieWebEvidence.IsAudible(sel.Current.Name)||MovieWebEvidence.IsAudible(sel.Current.HelpText))return true;
   var buttons=sel.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button));
   for(int i=0;i<Math.Min(6,buttons.Count);i++){
    var a=buttons[i].Current;
    if(!a.IsOffscreen && (MovieWebEvidence.IsMuteAction(a.Name)||MovieWebEvidence.IsMuteAction(a.HelpText)))return true;
   }
   return false;
  }
  static bool ReadClock(AutomationElement player,out int at,out int end){
   at=end=0;var timer=Stopwatch.StartNew();
   var nodes=player.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text));
   for(int i=0;i<Math.Min(nodes.Count,220) && timer.ElapsedMilliseconds<150;i++)
    if(MovieWebEvidence.Clock(nodes[i].Current.Name,out at,out end))return true;
   return false;
  }
  static AutomationElement FindPlayer(AutomationElement doc,MovieWebSite site){
   // Provider may not expose HTML IDs. Match only exact known accessibility
   // names/IDs and only if they describe a substantial visible player.
   // On event pages the player can be below hundreds of promotion/chat groups
   // or exposed with a different control type. Query its exact IDs before any
   // capped candidate walk. Restrict the search to the selected tab's document.
   if(site==MovieWebSite.Douyu){
    foreach(var id in MovieWebEvidence.DouyuVideoIds){
     // FindAll hides Chromium elements with IsControlElement=false.
     // A custom tree view lifts only matching raw elements under this document.
     var exact=new TreeWalker(new AndCondition(
      new PropertyCondition(AutomationElement.AutomationIdProperty,id),
      new PropertyCondition(AutomationElement.IsOffscreenProperty,false)));
     var candidate=exact.GetFirstChild(doc);
     for(int i=0;candidate!=null && i<4;i++,candidate=exact.GetNextSibling(candidate)){
      var b=candidate.Current.BoundingRectangle;
      if(b.Width>=208 && b.Height>=122)return candidate;
     }
    }
   }
   var all=doc.FindAll(TreeScope.Descendants,new OrCondition(
    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Group),
    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Pane),
    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Custom)));
   var sw=Stopwatch.StartNew();
   for(int i=0;i<Math.Min(220,all.Count) && sw.ElapsedMilliseconds<130;i++){
    var a=all[i].Current;
    if(a.IsOffscreen || !MovieWebEvidence.IsPlayer(site,a.AutomationId,a.Name))continue;
    var b=a.BoundingRectangle;
    if(b.Width>=208 && b.Height>=122)return all[i];
   }
   return null;
  }
 }
}
