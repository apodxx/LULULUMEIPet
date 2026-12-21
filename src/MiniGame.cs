using System;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

abstract class MiniGame {
    public const double Width=768,Height=512,Duration=30,Ready=2;
    protected readonly Random random;
    protected double shown;
    public int Score {get;protected set;}
    public int Best {get;protected set;}
    public abstract string Title {get;}
    public virtual double EndTime {get{return Duration;}}
    protected virtual string Result {get{return "时间到啦";}}
    public virtual Cursor FieldCursor {get{return Cursors.Arrow;}}
    protected MiniGame(Random rng){random=rng;}
    public abstract void Reset();
    public abstract void Advance(double t);
    public virtual void Move(double x){}
    public virtual void Press(Point p,double now){}
    protected abstract void DrawBoard(DrawingContext dc);
    protected abstract void DrawReady(DrawingContext dc);
    protected virtual void DrawPointer(DrawingContext dc,Point p){}
    protected abstract Point Demo(double t,Point previous);
    public event Action<int> Scored;
    protected void Award(int points){
        Score=Math.Max(0,Score+points);
        Best=Math.Max(Best,Score);
        if(points>0&&Scored!=null)Scored(points);
    }
    protected static Brush Gradient(string top,string bottom){
        return new LinearGradientBrush(Art.B(top).Color,Art.B(bottom).Color,90);
    }
    protected static readonly Typeface font=new Typeface(new FontFamily("Microsoft YaHei UI"),
        FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
    protected static void Label(DrawingContext dc,string text,double x,double y,double size,string ink="#754125"){
        var f=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,font,size,Art.B(ink),1.0);
        dc.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
    }
    protected static void Oval(DrawingContext dc,string color,double x,double y,double a,double b){
        dc.DrawEllipse(Art.B(color),null,new Point(x,y),a,b);
    }
    protected static void Panel(DrawingContext dc,Rect r,double radius,string top="#fffef3",string bottom="#ffecbd",string edge="#ce8849"){
        var shadow=r;shadow.Offset(0,5);
        dc.DrawRoundedRectangle(Art.B("#4750230d"),null,shadow,radius,radius);
        shadow.Offset(0,-2);
        dc.DrawRoundedRectangle(Art.B(edge),null,shadow,radius,radius);
        dc.DrawRoundedRectangle(Gradient(top,bottom),Art.P("#fffbed",2.5),r,radius,radius);
    }
    protected static readonly DrawingGroup star=Art.Group(dc=>{
        var path=Geometry.Parse("M0 -17 L5 -7 L16 -5 L8 3 L10 14 L0 9 L-10 14 L-8 3 L-16 -5 L-5 -7 Z");
        dc.DrawGeometry(Gradient("#fff680","#ffac10"),Art.P("#e5811d",3.2),path);
        dc.DrawGeometry(null,Art.P("#ffce37",1.4),path);
        dc.DrawLine(Art.P("#fff9b9",2),new Point(-2,-6),new Point(0,-11));
    });
    static readonly Rect quit=new Rect(704,18,44,44);
    static readonly Rect again=new Rect(246,300,134,48),back=new Rect(397,300,124,48);
    public enum Control { Field, Title, Close, Retry, Return, Idle }
    public Control At(Point p,double t){
        if(quit.Contains(p))return Control.Close;
        if(t>=EndTime){
            if(again.Contains(p))return Control.Retry;
            if(back.Contains(p))return Control.Return;
        }
        if(p.Y<83)return Control.Title;
        return t>=EndTime?Control.Idle:Control.Field;
    }
    static readonly DrawingGroup header=Art.Group(dc=>{
        Panel(dc,new Rect(20,17,126,46),23);
        Art.Place(dc,star,46,39,-10,.99);
        // Felt title patch with a stitched border.
        Panel(dc,new Rect(267,14,234,60),28,"#ffbc64","#f48636","#b65b27");
        var stitches=Art.P("#fff1b2",1.6).Clone();
        stitches.DashStyle=new DashStyle(new[]{2.5,3.0},0);
        dc.DrawRoundedRectangle(null,stitches,new Rect(273,20,222,48),22,22);
    });
    protected virtual void DrawStatus(DrawingContext dc){
        Panel(dc,new Rect(560,17,127,46),23);
        Oval(dc,"#468c7d",587,40,16,16);
        Oval(dc,"#fffdf3",587,40,12.5,12.5);
        dc.DrawLine(Art.P("#43776b",2.7),new Point(587,32),new Point(587,40));
        dc.DrawLine(Art.P("#43776b",2.7),new Point(587,40),new Point(593,43));
        int left=(int)Math.Ceiling(Duration-Math.Max(0,Math.Min(shown,Duration)));
        Label(dc,left+" 秒",640,39,22,left<=5?"#d63630":"#335f53");
    }
    protected virtual void DrawTrophy(DrawingContext dc){
        Art.Place(dc,star,322,139,-16,1.26);
        Art.Place(dc,star,384,120,0,1.95);
        Art.Place(dc,star,446,139,16,1.26);
    }
    public void Draw(DrawingContext dc,Point? mouse){
        double t=shown;
        var field=new Rect(0,0,Width,Height);
        dc.PushClip(new RectangleGeometry(field,26,26));
        DrawBoard(dc);
        dc.DrawDrawing(header);
        Label(dc,Title,384,46,29,"#b45821");
        Label(dc,Title,384,43,29,"#fffdf0");
        Label(dc,Score.ToString(),97,39,28);
        DrawStatus(dc);
        Control hover=mouse.HasValue?At(mouse.Value,t):Control.Idle;
        if(t<0){
            DrawReady(dc);
        }else if(t>=EndTime){
            dc.DrawRectangle(Art.B("#6a3b2e13"),null,field);
            Panel(dc,new Rect(205,131,358,248),36);
            DrawTrophy(dc);
            Label(dc,Result,384,181,25);
            Label(dc,Score+" 分",384,229,46,"#d65e21");
            Label(dc,"本次最高  "+Best+" 分",384,271,17);
            Panel(dc,again,24,hover==Control.Retry?"#ffae68":"#ffa84a","#f1772c","#b4531e");
            Label(dc,"再来一局",313,324,21,"#ffffff");
            Panel(dc,back,24,hover==Control.Return?"#fff5cb":"#fffdf7","#fff1cc");
            Label(dc,"回桌面",459,324,21);
        }
        Panel(dc,quit,22,hover==Control.Close?"#ffad91":"#ff8a78","#e74b40","#a73728");
        for(int i=-1;i<=1;i+=2)
            dc.DrawLine(Art.P("#fffdf1",4.2),new Point(719,40+7*i),new Point(733,40-7*i));
        if(hover==Control.Field)DrawPointer(dc,mouse.Value);
        dc.Pop();
        dc.DrawRoundedRectangle(null,Art.P("#fff4d5",4),new Rect(2,2,Width-4,Height-4),24,24);
    }
    public void Export(string dir,double maxSeconds=Duration){
        Directory.CreateDirectory(dir);
        Reset();
        Point p=new Point(535,372);
        for(int frame=0;frame<(Ready+maxSeconds+2)*20;frame++){
            double t=frame/20.0-Ready;
            Advance(t);
            if(t>=EndTime+2)break;
            if(t>=0&&t<Math.Min(EndTime,maxSeconds))p=Demo(t,p);
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
            using(var dc=visual.RenderOpen())Draw(dc,p);
            var bmp=new RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);bmp.Render(visual);
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create(Path.Combine(dir,frame.ToString("000")+".png")))png.Save(f);
        }
    }
}

sealed class GameWindow:Window {
    readonly MiniGame game;
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly Stopwatch watch=new Stopwatch();
    readonly double zoom;
    Point? pointer;
    double Time {get{return watch.Elapsed.TotalSeconds-MiniGame.Ready;}}
    public GameWindow(MiniGame game,Rect work,bool test){
        this.game=game;
        Title=game.Title;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true;Background=null;Topmost=true;ShowInTaskbar=false;
        WindowStartupLocation=WindowStartupLocation.Manual;
        zoom=Math.Min(1,Math.Min(work.Width/(MiniGame.Width+24),work.Height/(MiniGame.Height+24)));
        Width=MiniGame.Width*zoom;Height=MiniGame.Height*zoom;
        Left=test?-10000:work.X+(work.Width-Width)/2;
        Top=test?-10000:work.Y+(work.Height-Height)/2;
        ShowActivated=!test;
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        timer.Interval=TimeSpan.FromMilliseconds(16);
        timer.Tick+=delegate{Refresh();};
        Loaded+=delegate{Restart();};
        Closed+=delegate{timer.Stop();watch.Stop();Cursor=null;};
        KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape)Close();};
        MouseEnter+=delegate(object sender,MouseEventArgs e){Track(e.GetPosition(this));};
        MouseMove+=delegate(object sender,MouseEventArgs e){Track(e.GetPosition(this));};
        MouseLeave+=delegate{pointer=null;Cursor=null;InvalidateVisual();};
        MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
            Track(e.GetPosition(this));e.Handled=true;
            if(Press(pointer.Value,Time)&&e.LeftButton==MouseButtonState.Pressed)DragMove();
        };
    }
    void Restart(){game.Reset();watch.Restart();timer.Start();UpdateCursor();Refresh();}
    void Refresh(){
        double now=Time;
        game.Advance(now);
        if(now>=game.EndTime){timer.Stop();UpdateCursor();}
        InvalidateVisual();
    }
    void UpdateCursor(){
        var over=pointer.HasValue?game.At(pointer.Value,Time):MiniGame.Control.Idle;
        Cursor=over==MiniGame.Control.Field?game.FieldCursor:over==MiniGame.Control.Title?Cursors.SizeAll:
               over==MiniGame.Control.Idle?Cursors.Arrow:Cursors.Hand;
    }
    void Track(Point p){
        pointer=new Point(p.X/zoom,p.Y/zoom);
        if(game.At(pointer.Value,Time)==MiniGame.Control.Field)game.Move(pointer.Value.X);
        UpdateCursor();InvalidateVisual();
    }
    bool Press(Point p,double t){
        switch(game.At(p,t)){
            case MiniGame.Control.Title:return true;
            case MiniGame.Control.Close:Close();break;
            case MiniGame.Control.Return:if(t>=game.EndTime+.3)Close();break;
            case MiniGame.Control.Retry:if(t>=game.EndTime+.3)Restart();break;
            case MiniGame.Control.Field:game.Press(p,t);InvalidateVisual();break;
        }
        return false;
    }
    protected override void OnRender(DrawingContext dc){
        dc.PushTransform(new ScaleTransform(zoom,zoom));game.Draw(dc,pointer);dc.Pop();
    }
    public void CheckWindow(){
        Track(new Point(200*zoom,280*zoom));
        if(Cursor!=game.FieldCursor)throw new Exception("Game pointer");
        if(game is MoleGame){
            game.Advance(0);game.Advance(.3);
            foreach(double y in new[]{221.0,372.0}){
                foreach(double x in new[]{153.0,383.0,613.0}){
                    Track(new Point(x*zoom,y*zoom));
                    Press(pointer.Value,.3);
                }
            }
            if(game.Score!=1)throw new Exception("Mole window scoring");
            game.Advance(MiniGame.Duration);
            Press(new Point(313,324),MiniGame.Duration+.4);
            if(game.Score!=0||game.Best!=1||Time>=0||!timer.IsEnabled)
                throw new Exception("Mole replay");
        }else if(game is CatchGame){
            Track(new Point(540*zoom,290*zoom));
            game.Advance(-.25);
            if(Math.Abs(((CatchGame)game).BasketX-540)>1)throw new Exception("Basket pointer");
            game.Advance(MiniGame.Duration);
            Press(new Point(313,324),MiniGame.Duration+.4);
            if(game.Score!=0||Time>=0||!timer.IsEnabled)throw new Exception("Basket replay");
        }
        if(game is HideGame||game is MergeGame){
            game.Advance(0);
            Track(new Point(384*zoom,270*zoom));
            Press(pointer.Value,.05);
            game.Advance(1);
            if(game is MergeGame&&((MergeGame)game).Count!=1)throw new Exception("Drop input");
            if(game is HideGame){
                game.Advance(game.EndTime);
                Press(new Point(313,324),game.EndTime+.4);
                if(game.Score!=0||Time>=0||!timer.IsEnabled)throw new Exception("Hide replay");
            }
        }
        Track(new Point(726*zoom,40*zoom));
        if(Cursor!=Cursors.Hand)throw new Exception("Close pointer");
        Press(pointer.Value,Time);
    }
}
