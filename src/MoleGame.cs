using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed class MoleGame:MiniGame {
    public override string Title {get{return "噜噜打地鼠";}}
    public override Cursor FieldCursor {get{return Cursors.None;}}
    static readonly Point[] holes={
        new Point(153,289),new Point(383,289),new Point(613,289),
        new Point(152,440),new Point(383,440),new Point(614,440)
    };
    // Lower half of the grass lip. The top remains open for the ears and fruit.
    static readonly Geometry opening=Geometry.Parse("M-80 -190 H80 V-27 A80 27 0 0 1 -80 -27 Z");
    // Use the open-eyed cookie smile, stopping just above the cookie.
    static readonly BitmapSource face=Portrait.Sprite(Portrait.Load("play-cookie.png"),61,0,350,315);
    static readonly BitmapSource smile=Portrait.Sprite(Portrait.Load("play-affection.png"),87,0,390,370);
    static readonly BitmapSource meadow=Portrait.Load("meadow.png");
    static readonly byte[] mask=ReadMask();
    static byte[] ReadMask(){
        var bmp=new FormatConvertedBitmap(face,PixelFormats.Bgra32,null,0);
        var data=new byte[bmp.PixelWidth*bmp.PixelHeight*4];
        bmp.CopyPixels(data,bmp.PixelWidth*4,0);
        return data;
    }
    int hole=-1;
    double start,life,hit,swing;
    public MoleGame(Random rng):base(rng){Reset();}
    public override void Reset(){
        Score=0;hole=-1;start=0;life=0;hit=swing=-10;shown=-Ready;
    }
    // Never move a target during the click. Use the last displayed pose,
    // with the real stopwatch as a hard cutoff even if rendering falls behind.
    public override void Advance(double t){
        shown=t;
        if(t<0||t>=Duration)return;
        if(hole<0||t>=start+life){
            int next=random.Next(holes.Length-(hole<0?0:1));
            if(hole>=0&&next>=hole)next++;
            hole=next;start=t;
            life=1.46-.60*t/Duration+random.NextDouble()*.12;
            hit=-10;
        }
    }
    double Rise {
        get {
            double age=shown-start;
            return Scene.Smooth(age/.20)*Scene.Smooth((life-age-.055)/.19)*
                (1-Scene.Smooth((shown-hit-.09)/.18)*(hit>=0?1:0));
        }
    }
    Rect Head {
        get {
            double age=shown-start;
            double bob=1.5*Math.Sin(age*6.0);
            double x=4*Math.Sin(age*4.4)*(hole%2==0?1:-1);
            return new Rect(x-78,2-(139+bob)*Rise,156,140.4);
        }
    }
    public bool Strike(Point p,double now){
        if(now<0||now>=Duration||shown<0||hole<0)return false;
        swing=now;
        if(hit>=0||Rise<=0)return false;
        Point q=new Point(p.X-holes[hole].X,p.Y-holes[hole].Y);
        Rect r=Head;
        if(!opening.FillContains(q)||!r.Contains(q))return false;
        int x=(int)((q.X-r.X)*face.PixelWidth/r.Width);
        int y=(int)((q.Y-r.Y)*face.PixelHeight/r.Height);
        if(x>=face.PixelWidth||y>=face.PixelHeight||mask[4*(y*face.PixelWidth+x)+3]<50)return false;
        Award(1);
        hit=now;life=now-start+.48;
        return true;
    }

    // The toy mallet rotates around the end of the grip as it lands.
    static readonly DrawingGroup hammer=Art.Group(dc=>{
        dc.DrawRoundedRectangle(Gradient("#fdd58d","#c57937"),Art.P("#8d4b21",2),new Rect(-7,0,14,75),7,7);
        dc.DrawLine(Art.P("#ffe3a3",3),new Point(-3,19),new Point(-3,58));
        dc.DrawRoundedRectangle(Gradient("#74ddc8","#228d89"),Art.P("#176b68",2),new Rect(-9,47,18,31),7,7);
        for(int j=0;j<3;j++)dc.DrawLine(Art.P("#b2f7db",2),new Point(-6,55+6*j),new Point(6,52+6*j));
        dc.DrawRoundedRectangle(Gradient("#ff9581","#d5363a"),Art.P("#96372a",2),new Rect(-30,-17,60,34),9,9);
        for(int i=-1;i<=1;i+=2){
            double x=i*28;
            dc.DrawRoundedRectangle(Gradient("#ff9d91","#d33642"),Art.P("#a13428",2),new Rect(x-7,-21,14,42),6,6);
            dc.DrawLine(Art.P("#ffcdc0",3),new Point(x-2,-15),new Point(x-2,-6));
            dc.DrawLine(Art.P("#ffda71",4),new Point(i*17,-15),new Point(i*17,15));
        }
        Art.Place(dc,star,0,0,0,.78);
    });
    static void Mallet(DrawingContext dc,Point p,double age){
        double down=Scene.Smooth(age/.06)*(1-Scene.Smooth((age-.085)/.16));
        double side=p.X>Width-85?-1:1;
        dc.PushTransform(new TranslateTransform(p.X,p.Y));
        dc.PushTransform(new ScaleTransform(side,1));
        dc.DrawEllipse(Art.B("#5895391a"),Art.P("#fffdf6",2),new Point(),6,6);
        Oval(dc,"#fffcef",0,0,2,2);
        // Contact point is the centre of the leading red cap.
        double a=(-26-37*down)*Math.PI/180;
        double x=63+28*Math.Cos(a)+71*Math.Sin(a),y=32+28*Math.Sin(a)-71*Math.Cos(a);
        Art.Place(dc,hammer,x,y,a*180/Math.PI);
        dc.Pop();dc.Pop();
    }
    void DrawTarget(DrawingContext dc){
        Point h=holes[hole];
        dc.PushTransform(new TranslateTransform(h.X,h.Y));
        if(Rise>0){
            Rect r=Head;
            dc.PushClip(opening);
            dc.DrawEllipse(Art.Glow("#bd341a0a"),null,new Point(0,-17),80,24);
            if(hit>=0){
                dc.DrawImage(smile,new Rect(r.X-3,r.Y-5,162,154));
            }else dc.DrawImage(face,r);
            dc.DrawRectangle(Gradient("#005e2807","#82572907"),null,new Rect(-80,-14,160,15));
            dc.Pop();
        }
        if(hit>=0){
            double u=Scene.Clamp((shown-hit)/.48);
            dc.PushOpacity(1-Scene.Smooth((u-.61)/.39));
            for(int j=0;j<6;j++){
                double a=Math.PI*(j+.5)/6;
                double radius=59+44*Scene.Smooth(u*2);
                Art.Place(dc,star,radius*Math.Cos(a),-59-radius*Math.Sin(a),30*j+100*u,.72*(1-u)+.22);
            }
            double y=-105-44*u;
            Label(dc,"+1",-65,y+3,40,"#a64f11");Label(dc,"+1",-65,y,40,"#fffae6");
            dc.Pop();
        }
        dc.Pop();
    }
    public override void Press(Point p,double now){Strike(p,now);}
    protected override void DrawBoard(DrawingContext dc){
        dc.DrawImage(meadow,new Rect(0,0,Width,Height));
        if(shown>=0&&shown<Duration&&hole>=0)DrawTarget(dc);
    }
    protected override void DrawReady(DrawingContext dc){
        Panel(dc,new Rect(208,190,352,132),35);
        Label(dc,"敲中噜噜得 1 分",384,224,26);
        Label(dc,Math.Ceiling(-shown).ToString(),384,277,51,"#ec7633");
    }
    protected override void DrawPointer(DrawingContext dc,Point p){Mallet(dc,p,shown-swing);}
    protected override Point Demo(double t,Point p){
        Point aim=holes[hole]-new Vector(0,67);
        if(t-start>.18)p+=(aim-p)*.32;
        if(hit<0&&t-start>.66&&!Strike(p,t))throw new Exception("Demo hammer missed");
        return p;
    }
    public static void Check(){
        var game=new MoleGame(new Random(18));
        Point empty=new Point(382,105);
        for(int round=0;round<2;round++){
            game.Reset();game.Advance(-1);
            if(game.Strike(empty,-1)||game.Score!=0)throw new Exception("Mole reset");
            int last=-1,seen=0;
            for(int i=0;i<24;i++){
                double t=i*.9;
                game.Advance(t);
                if(game.hole==last)throw new Exception("Mole repeated a hole");
                last=game.hole;seen|=1<<last;
                Point target=holes[last]-new Vector(0,68);
                if(game.Strike(target,t))throw new Exception("Hidden mole scored");
                game.Advance(t+.24);
                if(game.Strike(empty,t+.24)||game.Strike(holes[(last+1)%6]-new Vector(0,68),t+.24)||
                   game.Strike(holes[last]+new Vector(0,3),t+.24)||
                   !game.Strike(target,t+.24)||game.Strike(target,t+.25)||game.Score!=i+1)
                    throw new Exception("Mole hit test");
            }
            if(seen!=63||game.Best!=24)throw new Exception("Mole coverage");
            game.Advance(25);last=game.hole;game.Advance(28);
            if(last==game.hole)throw new Exception("Mole timeout");
            game.Advance(28.35);
            if(game.Strike(holes[game.hole]-new Vector(0,68),Duration))throw new Exception("Score after time");
        }
    }
}
