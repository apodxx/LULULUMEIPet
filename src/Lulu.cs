using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Runtime.InteropServices;

using System.Reflection;
using Forms=System.Windows.Forms;


[assembly: AssemblyTitle("噜噜和噜妹")]
[assembly: AssemblyVersion("5.14.0.0")]

static class Art {
    static Dictionary<string,SolidColorBrush> colors=new Dictionary<string,SolidColorBrush>();
    public static SolidColorBrush B(string hex){
        SolidColorBrush b;
        if(!colors.TryGetValue(hex,out b)){
            b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();colors.Add(hex,b);
        }
        return b;
    }
    public static RadialGradientBrush Rad(string high,string mid,string low,double x,double y,double w,double h){
        var b=new RadialGradientBrush{Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=w,RadiusY=h};
        b.GradientStops.Add(new GradientStop(B(high).Color,0));
        b.GradientStops.Add(new GradientStop(B(mid).Color,.61));
        b.GradientStops.Add(new GradientStop(B(low).Color,1));
        b.Freeze();return b;
    }
    public static RadialGradientBrush Glow(string color){
        var c=B(color).Color;var b=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
        b.Freeze();return b;
    }
    public static Pen P(string hex,double w){
        var p=new Pen(B(hex),w){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};p.Freeze();return p;
    }
    public static DrawingGroup Group(Action<DrawingContext> paint){
        var group=new DrawingGroup();using(var dc=group.Open())paint(dc);group.Freeze();return group;
    }
    public static void Place(DrawingContext dc, Drawing d, double x,double y,double angle=0,double scale=1){
        dc.PushTransform(new TranslateTransform(x,y));
        dc.PushTransform(new RotateTransform(angle));dc.PushTransform(new ScaleTransform(scale,scale));
        dc.DrawDrawing(d);dc.Pop();dc.Pop();dc.Pop();
    }
    public static void Box(DrawingContext dc,string fill,Pen edge,double x,double y,double w,double h,double r){
        dc.DrawRoundedRectangle(B(fill),edge,new Rect(x,y,w,h),r,r);
    }
    public static void Text(DrawingContext dc,string value,string color,double size,double x,double y){
        var f=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Bold"),size,B(color),1.0);
        dc.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
    }
}

class Pet {
    public DrawingGroup body,love,desk,mouse;
    public Portrait portrait;
    public string accent,mid,dark;
    public static readonly Rect Board=KeyLayout.Board;
    public const string ink="#94603c";
    public Pet(bool girl){
        portrait=new Portrait(girl);
        body=portrait.body;
        love=Art.Group(dc=>{
            var heart=Geometry.Parse("M0 29 C-7 23 -38 2 -31 -18 C-27 -32 -7 -32 0 -18 C7 -32 27 -32 31 -18 C38 2 7 23 0 29 Z");
            dc.DrawGeometry(Art.Rad("#ffe5db","#ff8498","#dd4662",.37,.26,.69,.68),null,heart);
            dc.DrawEllipse(Art.B("#fff2df"),null,new Point(-17,-19),5,3);
            dc.DrawGeometry(Art.Rad("#fff9d7","#ffdc67","#ffa734",.32,.34,.7,.64),null,
                Geometry.Parse("M-50 -4 Q-49 10 -39 11 Q-49 12 -50 26 Q-51 12 -61 11 Q-51 10 -50 -4 Z M47 -31 Q48 -18 58 -17 Q48 -16 47 -3 Q46 -16 36 -17 Q46 -18 47 -31 Z"));
        });
        accent=girl?"#ffb4c1":"#a4d8bf";mid=girl?"#df8797":"#6bb6a6";dark=girl?"#a6535f":"#457a71";
        desk=Art.Group(Desk);mouse=Art.Group(MouseArt);
    }
    static void Shell(DrawingContext dc,Brush brush,double x,double y,double w,double h,double radius){
        dc.DrawRoundedRectangle(brush,null,new Rect(x,y,w,h),radius,radius);
    }
    static Brush Fade(string from,string to){
        return new LinearGradientBrush(Art.B(from).Color,Art.B(to).Color,90);
    }
    void MouseArt(DrawingContext dc){
        dc.DrawEllipse(Art.Glow("#525c4122"),null,new Point(0,-39),45,16);
        Shell(dc,Art.B(dark),-31,-44,62,84,28);
        Shell(dc,Art.Rad("#ffffff","#fffaf4","#ddc6ab",.38,.33,.6,.73),-32,-40,64,85,29);
        Shell(dc,Art.Rad("#fffefa",accent,mid,.31,.2,.78,.84),-30,-4,60,48,23);
        dc.DrawLine(Art.P("#b1977f",1.6),new Point(0,-38),new Point(0,-13));
        Shell(dc,Art.B(dark),-5,-31,10,20,5);
        Shell(dc,Fade("#ffffff",accent),-3,-30,6,15,3);
    }
    void Desk(DrawingContext dc){
        dc.DrawEllipse(Art.Glow("#6850351f"),null,new Point(263,479),208,17);
        Shell(dc,Fade(mid,dark),91,357,344,129,17);
        Shell(dc,Fade("#fffbf2",mid),91,351,344,129,16);
        Shell(dc,Fade("#fff9ef",accent),93,352,340,124,15);
        Shell(dc,Fade("#947663","#c4ac93"),99,359,328,113,10);
        foreach(var cap in KeyLayout.caps){
            Point p=cap.center;double width=cap.width,x=p.X-width/2,y=p.Y-8.5;
            Shell(dc,cap.special?Art.B(mid):Art.B("#c6a993"),x,y+2.5,width,17.5,4.5);
            Shell(dc,cap.special?Fade("#fffcf3",accent):Fade("#ffffff","#f5e9dd"),x,y,width,17,4);
            Shell(dc,cap.special?Art.B(accent):Art.B("#fffaf2"),x+1,y+2,width-2,14.5,3.6);
            if(cap.id==32){Shell(dc,Art.B(mid),p.X-19,p.Y-1,38,3,1.5);continue;}
            dc.PushTransform(new RotateTransform(180,p.X,p.Y));
            Art.Text(dc,cap.label,"#885940",cap.label.Length>2?8.5:10.7,p.X,p.Y);dc.Pop();
        }
    }
}
class DeskWindow:Window {
    [StructLayout(LayoutKind.Sequential)]
    struct Last {public uint size,tick;}
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Last state);
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int button);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int n,int v);
    readonly Scene scene=new Scene();
    readonly DispatcherTimer keyTimer=new DispatcherTimer();
    bool showKeys=true;
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly Random random=new Random();
    readonly string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LuluDesk","settings.txt");
    Forms.NotifyIcon tray;
    System.Drawing.Icon trayIcon;
    System.Drawing.Point previous=Forms.Cursor.Position,start;
    uint stamp;
    readonly IdleSchedule idle;
    readonly MusicMonitor music=new MusicMonitor();
    bool followMusic=true;
    double begin,lastTap=-1,lastMouse=-3,launch,scale=.5,change=-1;
    double rx,ry,pinch;
    int dragMode;
    bool paused,pass,clicked,testing;
    int testStage;
    Point startLocation;
    double downAt;
    bool twice,petting,dragged,restorePass;
    GameWindow gameWindow;
    readonly DailyTasks daily;
    DailyWindow diary;
    double nextDayCheck,badgeUntil,hoverUntil;
    string reward="";
    bool counted;
    static readonly Rect taskBadge=new Rect(448,427,138,56);
    IntPtr hwnd;
    public DeskWindow(bool test){
        testing=test;idle=new IdleSchedule(random);
        daily=new DailyTasks(test?null:Path.Combine(Path.GetDirectoryName(prefs),"daily.txt"),()=>DateTime.Today);
        daily.Changed+=delegate(string note){
            reward=note;badgeUntil=watch.Elapsed.TotalSeconds+3;
            InvalidateVisual();
        };
        Title="噜噜和噜妹";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=null;ShowInTaskbar=false;Topmost=true;ShowActivated=false;
        WindowStartupLocation=WindowStartupLocation.Manual;
        SetSize(.5);if(test){Left=Top=-10000;}else Home();
        if(!test)LoadPrefs();
        SourceInitialized+=delegate {
            hwnd=new WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd,-20,GetWindowLong(hwnd,-20)|0x08000080);
        };
        keyTimer.Interval=TimeSpan.FromMilliseconds(10);keyTimer.Tick+=UpdateKeys;
        IsVisibleChanged+=delegate{
            SyncKeys();
            if(!IsVisible){
                music.Poll(0,false);
                if(scene.action=="listen")Play("");
            }
        };
        Loaded+=delegate{
            trayIcon=System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location);
            tray=new Forms.NotifyIcon{Text=Title,Icon=trayIcon,Visible=true};
            tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs e){
                if(gameWindow!=null){gameWindow.Activate();return;}
                if(e.Button==Forms.MouseButtons.Left){if(!IsVisible)Show();SetPass(false);Home();SavePrefs();}
                else if(e.Button==Forms.MouseButtons.Right)MenuOpen();
            };
            launch=watch.Elapsed.TotalSeconds;
            timer.Interval=TimeSpan.FromMilliseconds(25);timer.Tick+=Update;timer.Start();
            if(test){Left=Top=-10000;Play("sip");}
        };
        Closed+=delegate{if(diary!=null)diary.Close();music.Poll(0,false);keyTimer.Stop();timer.Stop();if(tray!=null){tray.Visible=false;tray.Dispose();trayIcon.Dispose();}};
        MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){MenuOpen();e.Handled=true;};
        MouseLeftButtonDown+=Down;
        MouseMove+=MovePet;
        MouseLeftButtonUp+=Up;
        LostMouseCapture+=delegate{dragMode=0;};
    }
    void LoadPrefs(){
        try{
            if(!File.Exists(prefs))return;
            var a=File.ReadAllLines(prefs);
            double x=double.Parse(a[0]),y=double.Parse(a[1]),s=double.Parse(a[2]);
            if(s>=.32&&s<=1)SetSize(s);
            scene.who=a[3]=="1"?1:0;
            if(a.Length>4)paused=a[4]=="1";
            if(a.Length>5)Opacity=a[5]=="1"?.72:1;
            if(a.Length>6)showKeys=a[6]!="0";
            if(a.Length>7)followMusic=a[7]!="0";
            Left=x;Top=y;if(!OnScreen())Home();
        }catch{Home();}
    }
    void SavePrefs(){
        if(testing)return;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(prefs));
            File.WriteAllLines(prefs,new[]{Left.ToString(),Top.ToString(),scale.ToString(),scene.who.ToString(),paused?"1":"0",Opacity<1?"1":"0",showKeys?"1":"0",followMusic?"1":"0"});
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    bool OnScreen(){
        var transform=PresentationSource.FromVisual(this);
        double dpi=transform==null?SystemParameters.PrimaryScreenWidth/Forms.Screen.PrimaryScreen.Bounds.Width:1/transform.CompositionTarget.TransformToDevice.M11;
        foreach(var s in Forms.Screen.AllScreens){
            var a=s.WorkingArea;
            if(new Rect(a.X*dpi,a.Y*dpi,a.Width*dpi,a.Height*dpi).Contains(Left+Width/2,Top+Height/2))return true;
        }
        return false;
    }
    void Home(){Left=SystemParameters.WorkArea.Right-Width-16;Top=SystemParameters.WorkArea.Bottom-Height-8;}
    void SetSize(double size){
        double dx=Width,dy=Height;scale=size;Width=600*scale;Height=514*scale;
        if(IsLoaded){Left+=dx-Width;Top+=dy-Height;if(!testing&&!OnScreen())Home();SavePrefs();InvalidateVisual();}
    }
    void SetPass(bool value){
        restorePass=false;pass=value;int style=GetWindowLong(hwnd,-20);SetWindowLong(hwnd,-20,value?style|32:style&~32);
    }
    void Play(string id,bool automatic=false){
        if(restorePass&&id!="bubbles"){restorePass=false;SetPass(true);}
        begin=watch.Elapsed.TotalSeconds;
        counted=automatic;
        if(!automatic)idle.Reset(begin);
        scene.StartAction(id,begin);lastTap=-1;lastMouse=-3;
    }
    void Exchange(){
        if(change>=0)return;
        if(!IsVisible)Show();
        scene.PrepareRelay();scene.ClearKeys();Play("");change=begin;scene.exchange=0;
        scene.followMouse=scene.mouseX=scene.mouseY=0;
        timer.Interval=TimeSpan.FromMilliseconds(16);
    }
    Rect WorkArea(){
        var area=Forms.Screen.FromHandle(hwnd).WorkingArea;
        var matrix=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
        return new Rect(matrix.Transform(new Point(area.Left,area.Top)),matrix.Transform(new Point(area.Right,area.Bottom)));
    }
    void OpenTasks(){
        if(gameWindow!=null||dragMode!=0)return;
        daily.Refresh();
        if(diary==null){
            diary=new DailyWindow(daily,DoTask,WorkArea(),new Rect(Left,Top,Width,Height),testing);
            diary.Closed+=delegate{diary=null;SyncKeys();};
            diary.IsKeyboardFocusWithinChanged+=delegate{SyncKeys();};
        }
        diary.Show();
        if(!testing)diary.Activate();
    }
    void DoTask(string id){
        if(change>=0||gameWindow!=null||dragMode!=0)return;
        if(!IsVisible)Show();
        scene.ClearKeys();
        if(id=="relay")Exchange();
        else if(id=="game")OpenGame(new MoleGame(random));
        else if(id=="five")Play(daily.Pets.Find(g=>g.Id=="five").Count==0?"fiveR":"fiveL");
        else Play(id);
    }
    void OpenGame(MiniGame game){
        if(change>=0||gameWindow!=null||dragMode!=0)return;
        bool restoreVisible=IsVisible,restoreTasks=diary!=null&&diary.IsVisible;
        if(restoreTasks)diary.Hide();
        bool hadReward=daily.Pets.Find(g=>g.Id=="game").Done;
        game.Scored+=points=>daily.Record("game",points);
        Play("");
        gameWindow=new GameWindow(game,WorkArea(),testing);
        gameWindow.Closed+=delegate{
            gameWindow=null;Play("");
            if(restoreVisible)Show();
            if(restoreTasks&&diary!=null)diary.Show();
            if(!hadReward&&daily.Pets.Find(g=>g.Id=="game").Done)
                badgeUntil=watch.Elapsed.TotalSeconds+3;
            SyncKeys();timer.Start();
        };
        timer.Stop();Hide();SyncKeys();
        gameWindow.Show();
    }
    void MenuOpen(){
        if(gameWindow!=null){gameWindow.Activate();return;}
        var m=new ContextMenu{FontSize=14,Padding=new Thickness(4),Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint};
        Action<string,Action> add=(label,fn)=>{
            var item=new MenuItem{Header=label,Padding=new Thickness(10,5,14,5)};
            item.Click+=delegate{fn();};m.Items.Add(item);
        };
        daily.Refresh();
        add("每日任务   "+daily.Done+" / "+daily.Total+"    Lv. "+daily.Level,OpenTasks);
        if(change<0){
            add(scene.who==0?"叫噜妹来换班":"叫噜噜来换班",Exchange);
            var games=new MenuItem{Header="陪我玩",Padding=new Thickness(10,5,14,5)};
            Action<string,string> addMove=(label,id)=>{
                var option=new MenuItem{Header=label,Padding=new Thickness(10,5,14,5)};
                option.Click+=delegate{
                    if(change>=0)return;
                    if(!IsVisible)Show();
                    if(pass&&id=="bubbles"){SetPass(false);restorePass=true;}
                    scene.ClearKeys();Play(id);
                };
                games.Items.Add(option);
            };
            for(int i=0;i<Playtime.Actions.Length;i++)addMove(Playtime.Labels[i],Playtime.Actions[i]);
            games.Items.Add(new Separator());
            addMove("伸个懒腰","stretch");
            if(scene.who==0){
                addMove("吹口哨","whistle");addMove("偷偷抠鼻子","mischief");
            }else addMove("照镜子补妆","makeup");
            games.Items.Add(new Separator());
            var whack=new MenuItem{Header="打地鼠",Padding=new Thickness(10,5,14,5)};
            whack.Click+=delegate{OpenGame(new MoleGame(random));};
            games.Items.Add(whack);
            var basket=new MenuItem{Header="接住小饼干",Padding=new Thickness(10,5,14,5)};
            basket.Click+=delegate{OpenGame(new CatchGame(random));};
            games.Items.Add(basket);
            var hide=new MenuItem{Header="捉迷藏",Padding=new Thickness(10,5,14,5)};
            hide.Click+=delegate{OpenGame(new HideGame(random));};
            games.Items.Add(hide);
            var merge=new MenuItem{Header="合成大噜噜",Padding=new Thickness(10,5,14,5)};
            merge.Click+=delegate{OpenGame(new MergeGame(random));};
            games.Items.Add(merge);
            m.Items.Add(games);
            add("送你一颗心",()=>Play("love"));add("招招手",()=>Play("wave"));
            add(scene.who==0?"喝橘子汽水":"喝草莓奶茶",()=>Play("sip"));
            add(scene.action=="sleep"?"起床啦":"打个盹",()=>Play(scene.action=="sleep"?"":"sleep"));
        }else m.Items.Add(new MenuItem{Header="正在换班…",IsEnabled=false});
        m.Items.Add(new Separator());
        var size=new MenuItem{Header="桌宠大小",Padding=new Thickness(10,5,14,5)};
        foreach(double v in new[]{.36,.5,.66,.85,1}){
            double s=v;
            var item=new MenuItem{Header=(600*s).ToString("0")+" 像素",IsChecked=Math.Abs(scale-s)<.001};
            item.Click+=delegate{SetSize(s);};size.Items.Add(item);
        }
        m.Items.Add(size);
        add(paused?"恢复键鼠跟随":"暂停键鼠跟随",()=>{paused=!paused;Play("");SyncKeys();SavePrefs();});
        add(showKeys?"关闭按键显示":"开启按键显示",()=>{showKeys=!showKeys;SyncKeys();SavePrefs();});
        add(followMusic?"关闭音乐跟随":"开启音乐跟随",()=>{
            followMusic=!followMusic;
            if(!followMusic&&scene.action=="listen")Play("");
            SavePrefs();
        });
        add(Opacity<1?"恢复不透明":"半透明显示",()=>{Opacity=Opacity<1?1:.72;SavePrefs();});
        add(pass?"关闭鼠标穿透":"鼠标穿透（点托盘恢复）",()=>SetPass(!pass));
        add("回到右下角",()=>{Show();SetPass(false);Home();SavePrefs();});
        add(IsVisible?"暂时隐藏":"显示桌宠",()=>{if(IsVisible)Hide();else Show();});
        m.Items.Add(new Separator());add("退出桌宠",()=>Close());
        m.IsOpen=true;
    }
    static Point ScenePoint(Point p,double size){
        return new Point(p.X/size,p.Y/size-12);
    }
    void Down(object sender,MouseButtonEventArgs e){
        if(change>=0)return;
        Point p=ScenePoint(e.GetPosition(this),scale);double y=p.Y;
        if(ShowBadge&&taskBadge.Contains(p)){OpenTasks();e.Handled=true;return;}
        if(scene.action=="bubbles"&&scene.play.Pop(p,scene.age)){
            idle.Reset(watch.Elapsed.TotalSeconds);e.Handled=true;InvalidateVisual();return;
        }
        downAt=watch.Elapsed.TotalSeconds;
        twice=e.ClickCount==2;petting=false;dragged=false;
        dragMode=y<184?1:y<277?2:3;
        start=Forms.Cursor.Position;startLocation=new Point(Left,Top);
        Play("");CaptureMouse();e.Handled=true;
    }
    Vector Delta(){
        var p=Forms.Cursor.Position;
        return PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice.Transform(new Vector(p.X-start.X,p.Y-start.Y));
    }
    void MovePet(object sender,MouseEventArgs e){
        if(dragMode==0)return;
        Vector d=Delta();
        if(d.Length>=4)dragged=true;
        if(dragMode==3){if(dragged){Left=startLocation.X+d.X;Top=startLocation.Y+d.Y;}}
        else{
            rx=Math.Max(-1,Math.Min(1,d.X/(scale*68)));
            ry=Math.Max(-1,Math.Min(1,d.Y/(scale*48)));
            pinch=dragMode==2?Scene.Clamp(d.Length/(scale*55)):0;
        }
    }
    void Up(object sender,MouseButtonEventArgs e){
        if(dragMode==0)return;
        Point local=ScenePoint(e.GetPosition(this),scale);
        bool tap=!dragged&&Delta().Length<4;
        if(petting){
            double now=watch.Elapsed.TotalSeconds;
            begin=now-Math.Min(now-begin,1.77);
        }else if(tap&&Pet.Board.Contains(local)){
            scene.key=KeyLayout.Nearest(local);
            lastTap=watch.Elapsed.TotalSeconds;scene.Strike(scene.key,lastTap);
        }else if(tap)Play(Playtime.Tap(local,twice));
        else if(dragMode==3){if(!OnScreen())Home();SavePrefs();}
        ReleaseMouseCapture();
    }
    // Poll only the current down state of mapped buttons while visible.
    // No text conversion, system hooks or input history.
    static readonly Func<int,bool> IsDown=id=>GetAsyncKeyState(id)<0;
    void UpdateKeys(object sender,EventArgs e){
        if(testing||!IsVisible||paused||!showKeys||dragMode!=0||change>=0||(diary!=null&&diary.IsKeyboardFocusWithin))return;
        RefreshKeys(watch.Elapsed.TotalSeconds,IsDown);
    }
    void RefreshKeys(double now,Func<int,bool> keyDown){
        bool updated=false;
        foreach(int id in KeyLayout.buttons){
            bool down=keyDown(id);
            if(down==scene.lights.Held(id))continue;
            updated=true;
            if(scene.lights.Change(id,down,now)){
                if(scene.action!="")Play("");
                scene.Strike(id,now,false);
                lastTap=now;lastMouse=-3;idle.Reset(now);
            }
        }
        if(updated){scene.time=now;timer.Interval=TimeSpan.FromMilliseconds(16);InvalidateVisual();}
    }
    void SyncKeys(){
        keyTimer.Stop();scene.ClearKeys();
        if(!testing&&IsVisible&&!paused&&showKeys)keyTimer.Start();
        InvalidateVisual();
    }
    void Update(object sender,EventArgs e){
        double t=watch.Elapsed.TotalSeconds;
        if(testing){
            double dt=t-launch;
            if(testStage==0&&dt>.56){
                KeyLayout.Check();IdleSchedule.Check();MusicMonitor.Check();DailyTasks.Check();
                OpenTasks();diary.CheckWindow();
                if(diary!=null||daily.Done!=2||scene.action!="pet"||TaskAt("cookie",2)!=null||
                    TaskAt("cookie",2.8)!="cookie"||TaskAt("fiveL",.5)!="five"||
                    TaskAt("fiveR",.5)!="five"||TaskAt("pet",.42)!="pet")throw new Exception("Daily panel");
                foreach(string move in new[]{"stretch","whistle","mischief","makeup"}){
                    scene.who=move=="makeup"?1:0;
                    Play(move,true);scene.age=1.2;
                    RefreshKeys(t,id=>id=='A');
                    if(scene.action!=""||idle.Automatic||scene.key!='A')throw new Exception("Interrupt idle action");
                    RefreshKeys(t+.01,id=>false);
                    using(var dc=new DrawingVisual().RenderOpen())scene.Paint(dc);
                }
                scene.who=0;scene.ClearKeys();Play("sip");
                if(Playtime.Tap(new Point(202,335),false)!="fiveL"||
                   Playtime.Tap(new Point(398,335),false)!="fiveR"||
                   Playtime.Tap(new Point(300,212),true)!="shy"||
                   Playtime.Tap(new Point(300,212),false)!="love"||
                   Playtime.Tap(new Point(300,310),false)!="wave")throw new Exception("Tap map");
                foreach(double size in new[]{.36,.5,.66,.85,1.0}){
                    var game=new Playtime();game.Reset();
                    using(var dc=new DrawingVisual().RenderOpen())game.Bubbles(dc,0,.87);
                    Point bubble=ScenePoint(new Point(73*size,271*size),size);
                    if(game.Pop(new Point(300,100),.87)||!game.Pop(bubble,.87)||game.Pop(bubble,.87))
                        throw new Exception("Bubble scaling");
                    if(Playtime.Tap(ScenePoint(new Point(202*size,347*size),size),false)!="fiveL")
                        throw new Exception("Paw scaling");
                }
                RefreshKeys(t,id=>id==162||id=='C');
                if(scene.key!='C'||scene.lights.Caption!="Ctrl + C")throw new Exception("Chord");
                RefreshKeys(t+.02,id=>id==162||id=='C');
                if(lastTap!=t)throw new Exception("Repeated press");
                RefreshKeys(t+.03,id=>false);
                if(scene.lights.Held('C')||scene.lights.Held(162))throw new Exception("Release");
                foreach(int testKey in KeyLayout.buttons){
                    RefreshKeys(t,id=>id==testKey);
                    if(scene.key!=testKey||scene.lights.Caption!=KeyLayout.names[testKey])
                        throw new Exception("Key mapping");
                    RefreshKeys(t,id=>false);
                }
                scene.ClearKeys();
                if((GetWindowLong(hwnd,-20)&0x80000)==0)throw new Exception("Window is not layered");
                if(!Topmost||!AllowsTransparency||tray==null||!tray.Visible)throw new Exception("Tray or topmost window unavailable");
                var b=new RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);b.Render(this);
                var pixels=new byte[(int)Width*(int)Height*4];b.CopyPixels(pixels,(int)Width*4,0);
                if(pixels[3]!=0||pixels[4*((int)Width*85+150)+3]<200)throw new Exception("Alpha check failed");
                var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));
                using(var f=File.Create("test/window.png"))enc.Save(f);
                SetPass(true);
                if((GetWindowLong(hwnd,-20)&32)==0)throw new Exception("Click through failed");
                MoleGame.Check();
                CatchGame.Check();
                HideGame.Check();
                MergeGame.Check();
                int before=scene.who;
                foreach(var mini in new MiniGame[]{new MoleGame(random),new CatchGame(random),new HideGame(random),new MergeGame(random)}){
                    int expected=daily.Pets.Find(g=>g.Id=="game").Count;
                    mini.Scored+=points=>expected=Math.Min(5,expected+points);
                    OpenGame(mini);
                    if(gameWindow==null||IsVisible||keyTimer.IsEnabled)throw new Exception("Game launch");
                    gameWindow.CheckWindow();
                    if((mini is MoleGame&&expected!=4)||daily.Pets.Find(g=>g.Id=="game").Count!=expected)
                        throw new Exception("Game task progress: "+mini.Title);
                    if(gameWindow!=null||!IsVisible||!pass||scene.who!=before)throw new Exception("Game restore");
                }
                SetPass(false);SetSize(.66);Left-=15;Top-=10;Exchange();testStage++;
            }
            if(testStage==1&&scene.who==1&&change<0){
                if(pass||Width!=396||scene.exchange>=0||!daily.Pets.Find(g=>g.Id=="relay").Done)
                    throw new Exception("Restore, relay task or resize failed");
                Exchange();testStage++;
            }
            if(testStage==2&&scene.who==0&&change<0){
                if(scene.exchange>=0)throw new Exception("Return exchange failed");
                testStage++;Play("");lastTap=t;scene.Strike(65,t);
            }
            if(testStage==3&&t-lastTap>.35){Close();return;}
            if(t>2*Relay.Duration+8)throw new Exception("Smoke test timeout");
        }
        if(t>=nextDayCheck){daily.Refresh();nextDayCheck=t+1;}
        if(!IsVisible){timer.Interval=TimeSpan.FromMilliseconds(280);return;}
        var p=Forms.Cursor.Position;
        double dx=p.X-previous.X,dy=p.Y-previous.Y;previous=p;
        bool moving=dx!=0||dy!=0;
        bool button=!paused&&(GetAsyncKeyState(1)<0||GetAsyncKeyState(2)<0||GetAsyncKeyState(4)<0);
        bool newClick=button!=clicked;clicked=button;
        Last info=new Last{size=8};
        bool input=!paused&&GetLastInputInfo(ref info)&&stamp!=0&&stamp!=info.tick;stamp=info.tick;
        bool busy=dragMode!=0||change>=0;
        if(!paused&&(moving||input||newClick)&&!busy){
            if((idle.Automatic&&scene.action!="")||(scene.action=="sleep"&&t-begin>.65))Play("");
            else idle.Reset(t);
            if(moving||newClick){
                lastMouse=t;
                scene.mouseX+=(Math.Tanh(dx/38)-scene.mouseX)*.26;scene.mouseY+=(Math.Tanh(dy/38)-scene.mouseY)*.26;
            }
        }
        if(change>=0&&t-change>=Relay.Duration){
            scene.who=1-scene.who;change=-1;Play("");SavePrefs();
            daily.Record("relay");
        }
        scene.exchange=change>=0?t-change:-1;
        if(dragMode==1&&!petting&&t-downAt>=.45&&change<0){
            Play("pet");petting=true;
        }
        scene.age=Math.Max(0,t-begin);
        if(!counted){
            string task=TaskAt(scene.action,scene.age);
            if(task!=null){counted=true;daily.Record(task);}
        }
        if(petting&&dragMode==1&&scene.action=="pet"&&scene.age>1.77){
            begin=t-1.77;scene.age=1.77;
        }
        if(scene.action!=""&&scene.age>Playtime.Duration(scene.action)){
            scene.action="";
            if(restorePass){restorePass=false;SetPass(true);}
        }
        if(!busy){
            bool playing=music.Poll(t,followMusic&&!testing);
            bool free=t-launch>.55&&t-lastTap>1.3&&t-lastMouse>1.65&&!button&&
                !(playing&&scene.lights.Held(scene.key));
            string listen=MusicMonitor.Next(scene.action,idle.Automatic,playing,free);
            if(listen!=null)Play(listen);
            else{
                string move=idle.Tick(t,scene.action,scene.who);
                if(move!=null)Play(move,true);
            }
        }
        bool listening=scene.action=="listen"&&!busy&&followMusic&&!testing;
        float peak=music.Sample(listening);
        if(listening)scene.motion.Step(scene.age,peak);
        if(dragMode==0){rx*=.73;ry*=.73;pinch*=.73;}
        scene.rubX=rx;scene.rubY=ry;scene.squeeze=pinch;
        double frameStep=Math.Min(.055,t-scene.time);
        scene.time=t;scene.enter=Scene.Clamp((t-launch)/.39);

        scene.click=button;
        double mouseAge=t-lastMouse;
        bool holdMouse=mouseAge<1.4&&!paused&&scene.action==""&&!busy;
        scene.followMouse=Scene.Clamp(scene.followMouse+frameStep*(holdMouse?1/.30:-1/.32));
        Point local=PointFromScreen(new Point(p.X,p.Y));
        if(IsMouseOver)hoverUntil=t+.85;
        var cursor=ShowBadge&&taskBadge.Contains(ScenePoint(local,scale))?Cursors.Hand:null;
        if(Cursor!=cursor)Cursor=cursor;
        scene.lookX=paused?0:Math.Tanh((local.X-Width/2)/260);
        scene.lookY=paused?0:Math.Tanh((local.Y-Height*.33)/240);
        bool animate=busy||scene.action!=""||t-lastTap<.42||t-lastMouse<1.85||t-launch<.5||Math.Abs(rx)+Math.Abs(ry)>.03||t%3.77<.32||t%4.35<.32;
        bool transitioning=scene.Waking||(scene.action=="sleep"&&scene.age<.65);
        timer.Interval=TimeSpan.FromMilliseconds(change>=0?15:scene.action=="listen"?40:transitioning||(animate&&scene.action!="sleep")?18:52);
        InvalidateVisual();
    }
    static string TaskAt(string action,double age){
        switch(action){
            case "pet":return age>=.32?"pet":null;
            case "fiveL":case "fiveR":return age>=.4?"five":null;
            case "cookie":return age>=2.72?"cookie":null;
            default:return null;
        }
    }
    bool ShowBadge {get{return change<0&&dragMode==0&&scene.action!="bubbles"&&
        (IsMouseOver||watch.Elapsed.TotalSeconds<Math.Max(badgeUntil,hoverUntil));}}
    protected override void OnRender(DrawingContext dc){
        dc.PushTransform(new ScaleTransform(scale,scale));dc.PushTransform(new TranslateTransform(0,12));scene.Paint(dc);
        if(ShowBadge){
            var b=taskBadge;
            Art.Box(dc,"#FFF8E9",Art.P("#F0C68A",2),b.X,b.Y,b.Width,b.Height,22);
            double x=b.X+b.Width/2;
            bool gained=reward!=""&&watch.Elapsed.TotalSeconds<badgeUntil;
            if(gained){
                var heart=scene.pets[scene.who].love;
                Art.Place(dc,heart,x-26,b.Top+20,0,.33);
                double age=3+watch.Elapsed.TotalSeconds-badgeUntil;
                for(int i=0;i<3;i++){
                    double u=Scene.Clamp((age-i*.18)/1.04);
                    if(u<=0||u>=1)continue;
                    Art.Place(dc,heart,99+10*Math.Sin(u*7)+32*(i-1),275-149*u,
                        -12+25*i,.48*Math.Sin(Math.PI*u));
                }
            }
            Art.Text(dc,gained?"+10":"Lv."+daily.Level+"  "+Math.Floor(daily.Progress*100+.0001)+"%",
                gained?"#B34C23":"#724628",21,x+(gained?12:0),b.Top+19);
            Art.Box(dc,"#EFDFC9",null,b.X+15,b.Y+37,108,9,4.5);
            Art.Box(dc,"#F49135",null,b.X+15,b.Y+37,108*daily.Progress,9,4.5);
        }
        dc.Pop();dc.Pop();
    }
}

class Program {
    static void ExportRelay(){
        Directory.CreateDirectory("test/relay");
        var scene=new Scene();
        int frames=(int)Math.Round(Relay.Duration*30)+12;
        for(int frame=0;frame<frames*2;frame++){
            scene.who=frame/frames;
            scene.time=1+frame/30.0;
            scene.exchange=Math.Max(0,Math.Min(Relay.Duration,(frame%frames-6)/30.0));
            var visual=new DrawingVisual();
            using(var dc=visual.RenderOpen()){
                dc.DrawRectangle(Art.B("#f6f1eb"),null,new Rect(0,0,600,524));
                dc.PushTransform(new TranslateTransform(0,12));scene.Paint(dc);dc.Pop();
            }
            var bmp=new RenderTargetBitmap(600,524,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create("test/relay/"+frame.ToString("000")+".png"))png.Save(f);
        }
    }
    static void Icon(){
        var graphic=new DrawingVisual();
        using(var dc=graphic.RenderOpen())dc.DrawImage(Portrait.Badge(),new Rect(0,0,256,256));
        var bmp=new RenderTargetBitmap(256,256,96,96,PixelFormats.Pbgra32);bmp.Render(graphic);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using(var data=new MemoryStream()){
            png.Save(data);
            using(var w=new BinaryWriter(File.Create("art/Lulu.ico"))){
                w.Write(new byte[]{0,0,1,0,1,0,0,0,0,0,1,0,32,0});
                w.Write((int)data.Length);w.Write(22);w.Write(data.ToArray());
            }
        }
    }
    static void Export(bool movie,bool gestures=false,bool nap=false,bool playtime=false,bool idleDemo=false,bool musicDemo=false){
        var duo=new[]{new Scene(),new Scene()};
        int frames=musicDemo?450:idleDemo?390:playtime?855:nap?120:gestures?150:movie?240:1;
        for(int frame=0;frame<frames;frame++){
            int w=movie?960:1320,h=movie?424:566;
            var visual=new DrawingVisual();
            using(DrawingContext dc=visual.RenderOpen()){
                dc.DrawRectangle(Art.B("#f6f1eb"),null,new Rect(0,0,w,h));
                for(int i=0;i<2;i++){
                    dc.PushTransform(new TranslateTransform(i*w/2,16));
                    dc.PushTransform(new ScaleTransform(w/1200.0,w/1200.0));
                    var scene=duo[i];scene.who=i;double t=frame/30.0;
                    scene.time=t+1+i*.4;scene.lookX=i==0?.65:-.65;
                    if(musicDemo){
                        bool playing=frame>=21&&frame<417;
                        if(frame==305){
                            scene.StartAction("",scene.time);scene.Strike('M',scene.time);
                        }
                        string next=MusicMonitor.Next(scene.action,false,playing,frame<305||frame>=347);
                        if(next!=null)scene.StartAction(next,scene.time);
                        else scene.age+=1.0/30;
                        if(scene.action=="listen"){
                            // Synthetic accents exercise both tempos without playing audio.
                            int beat=frame<147?20:12;
                            double level=.04+(frame%beat<2?.34:.02);
                            scene.motion.Step(scene.age,level);
                        }
                        scene.Paint(dc);dc.Pop();dc.Pop();continue;
                    }
                    if(idleDemo){
                        int from=frame<108?0:i==1?108:frame<240?108:240;
                        string move=from==0?"stretch":i==1?"makeup":from==108?"whistle":"mischief";
                        scene.age=(frame-from)/30.0;
                        scene.action=scene.age<Playtime.Duration(move)?move:"";
                        scene.Paint(dc);dc.Pop();dc.Pop();continue;
                    }
                    if(playtime){
                        int[] at={0,72,144,189,297,438,702,753};
                        string[] acts={"pet","shy",i==0?"fiveL":"fiveR", "cookie","dance","bubbles","love","sip"};
                        int n=0;while(n+1<at.Length&&frame>=at[n+1])n++;
                        if(frame==at[n])scene.StartAction(acts[n],scene.time);
                        scene.age=(frame-at[n])/30.0;
                        if(n==5){
                            for(int k=0;k<8;k++){
                                if(frame!=474+21*k+i*7)continue;
                                double u=(scene.age-1.0/30-.12-.69*k)/3.08;
                                Point target=new Point(300+(k%2==0?-1:1)*(210+17*Math.Sin(u*6+k)),325-273*u);
                                if(!scene.play.Pop(target,scene.age)||scene.play.Pop(target,scene.age)||scene.play.Score!=k+1)
                                    throw new Exception("Bubble hit test");
                            }
                        }
                        scene.Paint(dc);dc.Pop();dc.Pop();continue;
                    }
                    if(nap){
                        int start=9+i*5;
                        if(frame==start)scene.StartAction("sleep",scene.time);
                        if(frame==99+i*4)scene.StartAction("",scene.time);
                        if(scene.action=="sleep")scene.age=(frame-start)/30.0;
                        scene.Paint(dc);dc.Pop();dc.Pop();continue;
                    }
                    scene.action="";
                    scene.age=i==0?1.48:.72;
                    if(gestures){
                        // Fixed examples only. Exports never sample the physical keyboard.
                        int f=frame%18;
                        if(frame<72){
                            int id=(i==0?new[]{65,55,32,67}:new[]{75,13,37,83})[frame/18];
                            if(frame==54){scene.lights.Change(162,true,scene.time);scene.Strike(162,scene.time,false);}
                            if(f==(frame<54?0:3)){scene.lights.Change(id,true,scene.time);scene.Strike(id,scene.time,false);}
                            if(f==9)scene.lights.Change(id,false,scene.time);
                            if(frame==65)scene.lights.Change(162,false,scene.time);
                        }
                        if(t>2.62){scene.action="wave";scene.age=t-2.62;}
                    }else if(movie){
                        scene.action="";scene.followMouse=0;
                        if(i==0){
                            if(t<1.85||t>=7.36){
                                if(frame%7==0)scene.Strike("DIEFUXKAB7"[(frame/7)%10],scene.time);
                            }else if(t>=2.13&&t<5.33){scene.action="sip";scene.age=t-2.13;}
                            else if(t>=5.36&&t<7.36){scene.action="wave";scene.age=t-5.36;}
                        }else{
                            if(t<2){scene.action="wave";scene.age=t;}
                            else if(t<3.8){
                                scene.followMouse=Scene.Clamp((t-2)/.30)*Scene.Clamp((3.8-t)/.32);
                                scene.mouseX=Math.Sin(t*6);scene.mouseY=Math.Cos(t*6);scene.click=t>2.68&&t<2.85;
                            }else if(t<5.35){scene.action="love";scene.age=t-3.8;}
                            else if(frame%8==0)scene.Strike("IDJR7FKW"[(frame/8)%8],scene.time);
                        }
                    }
                    scene.Paint(dc);dc.Pop();dc.Pop();
                }
            }
            var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
            string dir=musicDemo?"test/music/frames/":idleDemo?"test/idle/":playtime?"test/play/":nap?"test/nap/":gestures?"test/gestures/":"test/frames/";
            using(var f=File.Create(movie?dir+frame.ToString("000")+".png":"preview.png"))encoder.Save(f);
        }
    }
    [STAThread]static void Main(string[] args){
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        bool test=args.Length==1&&(args[0]=="--play"||args[0]=="--relay"||args[0]=="--icon"||args[0]=="--test"||args[0]=="--preview"||args[0]=="--movie"||args[0]=="--gestures"||args[0]=="--nap");
        try{
            if(args.Length==1&&args[0]=="--mole"){test=true;MoleGame.Check();new MoleGame(new Random(28)).Export("test/mole");return;}
            if(args.Length==1&&args[0]=="--catch"){test=true;CatchGame.Check();new CatchGame(new Random(59)).Export("test/catch");return;}
            if(args.Length==1&&args[0]=="--hide"){test=true;HideGame.Check();new HideGame(new Random(24)).Export("test/hide");return;}
            if(args.Length==1&&args[0]=="--merge"){test=true;MergeGame.Check();new MergeGame(new Random(1)).Export("test/merge",120);return;}
            if(args.Length==1&&args[0]=="--music"){test=true;Directory.CreateDirectory("test/music/frames");Export(true,musicDemo:true);return;}
            if(args.Length==1&&args[0]=="--idle"){test=true;Directory.CreateDirectory("test/idle");Export(true,false,false,false,true);return;}
            if(test&&args[0]=="--play"){Directory.CreateDirectory("test/play");Export(true,false,false,true);return;}
            if(test&&args[0]=="--relay"){ExportRelay();return;}
            if(test&&args[0]=="--icon"){Icon();return;}
            if(test&&args[0]=="--preview"){Export(false);return;}
            if(test&&args[0]=="--movie"){Directory.CreateDirectory("test/frames");Export(true);return;}
            if(test&&args[0]=="--gestures"){Directory.CreateDirectory("test/gestures");Export(true,true);return;}
            if(test&&args[0]=="--nap"){Directory.CreateDirectory("test/nap");Export(true,false,true);return;}
            if(test)Directory.CreateDirectory("test");
            bool first;
            using(var guard=new System.Threading.Mutex(true,test?"LuluDeskTest":"LuluDesk_v1",out first)){
                if(!first){MessageBox.Show("桌宠已经在运行。单击系统托盘里的噜噜头像可找回桌宠。","噜噜和噜妹");return;}
                var app=new Application();app.Run(new DeskWindow(test));
            }
        }catch(Exception ex){
            if(test)Directory.CreateDirectory("test");
            if(test)File.WriteAllText("test/error.log",ex.ToString());else MessageBox.Show(ex.Message,"噜噜和噜妹");
            Environment.ExitCode=1;
        }
    }
}
