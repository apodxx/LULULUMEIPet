using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Each crop has transparent margins around a single plush face.
static class PlushFaces {
    public static readonly BitmapSource[] Art=new BitmapSource[9];
    static PlushFaces(){
        var sheet=Portrait.Load("faces.png");
        int[] columns={0,416,821,1254, 0,422,814,1254, 0,426,798,1254};
        int[] rows={0,419,835,1254};
        for(int i=0;i<9;i++){
            int row=i/3,k=i+row;
            var face=Portrait.Sprite(sheet,columns[k],rows[row],columns[k+1]-columns[k],rows[row+1]-rows[row]);
            // Downsample once for the small game pieces.
            var icon=new TransformedBitmap(face,new ScaleTransform(.40,.40));
            icon.Freeze();Art[i]=icon;
        }
    }
}

sealed class HideGame:MiniGame {
    public override string Title {get{return "捉迷藏";}}
    public override Cursor FieldCursor {get{return Cursors.None;}}
    static readonly BitmapSource room=Portrait.Load("bedroom.png");
    // Each lip follows the edge of a piece of furniture in the 768 x 512 room.
    sealed class Spot {
        public readonly Point lip;
        public readonly double size;
        public readonly Geometry clip;
        public Spot(double x,double y,double width,string shape){
            lip=new Point(x,y);size=width;
            clip=Geometry.Parse(shape);clip.Freeze();
        }
    }
    static readonly Spot[] spots={
        new Spot(82,168,54,"M55 117 Q80 103 109 105 V168 H55Z"),
        new Spot(82,234,54,"M55 178 H109 V234 H55Z"),
        new Spot(82,302,54,"M55 244 H109 V303 H55Z"),
        new Spot(294,259,72,"M249 178 H340 V258 Q289 257 249 264Z"),
        new Spot(387,259,72,"M342 178 H432 V260 Q398 257 342 258Z"),
        new Spot(342,198,70,"M285 104 H401 V208 Q345 188 285 209Z"),
        new Spot(519,203,65,"M476 110 H565 V202 L476 204Z"),
        new Spot(704,194,76,"M643 100 H765 V217 Q717 173 643 214Z"),
        new Spot(100,429,80,"M38 354 H157 V418 L50 437Z"),
        new Spot(690,413,84,"M628 307 H745 V409 Q698 418 628 408Z"),
        new Spot(266,453,69,"M219 373 H315 V455 H271 V458 L249 444 L219 449Z"),
        new Spot(472,457,74,"M421 365 H528 V464 L470 451 L435 462 L421 467Z")
    };
    readonly int[] where={-1,-1};
    readonly double[] found={-1,-1};
    double start,change,miss;
    Point missAt;
    public HideGame(Random rng):base(rng){Reset();}
    public override void Reset(){
        Score=0;shown=-Ready;miss=-10;NewRound(0);
    }
    void NewRound(double t){
        start=t;change=double.PositiveInfinity;
        int a=where[0],b=where[1];
        for(int i=0;i<2;i++){
            int n;
            do{n=random.Next(spots.Length);}
            while(n==a||n==b||i==1&&(spots[n].lip-spots[where[0]].lip).Length<135);
            where[i]=n;found[i]=-1;
        }
    }
    public override void Advance(double t){
        shown=t;
        if(t>=change&&t<Duration)NewRound(t);
    }
    Rect Face(int i){
        Spot s=spots[where[i]];
        double age=shown-start;
        double peek=.31+.09*Math.Sin(age*3+i*2)+.30*Scene.Smooth((age-2.1)/2.5);
        if(found[i]>=0)peek+= (.96-peek)*Scene.Smooth((shown-found[i])/.20);
        else peek*=Scene.Smooth(age/.25);
        return new Rect(s.lip.X-s.size/2,s.lip.Y-s.size*peek,s.size,s.size);
    }
    Point Target(int i){
        Point p=spots[where[i]].lip;
        return new Point(p.X,(Face(i).Y+p.Y)/2);
    }
    public override void Press(Point p,double now){
        if(shown<0||now<start+.18||now>=Duration||shown>=Duration||!double.IsInfinity(change))return;
        for(int i=0;i<2;i++){
            if(found[i]>=0)continue;
            Spot s=spots[where[i]];
            var r=Face(i);r.Inflate(3,4);
            if(!r.Contains(p)||!s.clip.FillContains(p))continue;
            found[i]=now;Award(1);
            if(found[1-i]>=0)change=now+.86;
            return;
        }
        missAt=p;miss=now;
    }
    protected override void DrawReady(DrawingContext dc){
        Panel(dc,new Rect(185,178,398,151),32);
        Label(dc,"找出藏起来的噜噜和噜妹",384,213,24);
        Label(dc,"点一点露出的耳朵、小橘子或嫩芽",384,248,18);
        Label(dc,Math.Ceiling(-shown).ToString(),384,289,40,"#dc7026");
    }
    protected override void DrawBoard(DrawingContext dc){
        dc.DrawImage(room,new Rect(0,0,Width,Height));
        if(shown<0||shown>=Duration)return;
        for(int i=0;i<2;i++){
            Spot s=spots[where[i]];
            Rect r=Face(i);
            dc.PushClip(s.clip);
            dc.DrawEllipse(Art.Glow("#a353301a"),null,s.lip,s.size*.58,14);
            dc.DrawImage(PlushFaces.Art[i],r);
            dc.Pop();
            if(found[i]>=0){
                double u=Scene.Clamp((shown-found[i])/.62);
                double x=s.lip.X+s.size*.38,y=Math.Max(97,r.Top+7);
                Oval(dc,"#ffffff",x,y,13,13);Oval(dc,"#37a886",x,y,11,11);
                var pen=Art.P("#fffdf2",3);
                dc.DrawLine(pen,new Point(x-6,y),new Point(x-1,y+4));
                dc.DrawLine(pen,new Point(x-1,y+4),new Point(x+6,y-5));
                if(u<1)for(int k=-2;k<=2;k++){
                    double a=k*.65;
                    Art.Place(dc,star,s.lip.X+Math.Sin(a)*(26+28*u),r.Y+18-Math.Cos(a)*36*u,k*23,(1-u)*.81);
                }
            }else if(shown-start>5){
                double pulse=.5+.5*Math.Sin((shown-start)*6);
                Art.Place(dc,star,s.lip.X,r.Y-5-5*pulse,0,.36+.22*pulse);
            }
        }
        if(shown-miss<.28){
            double u=Scene.Clamp((shown-miss)/.28);
            dc.DrawEllipse(null,Art.P("#fffdeb",2*(1-u)+.1),missAt,9+18*u,9+18*u);
        }
        Panel(dc,new Rect(326,456,116,43),21);
        for(int i=0;i<2;i++){
            double x=354+60*i;
            dc.DrawImage(PlushFaces.Art[i],new Rect(x-17,460,35,35));
            if(found[i]>=0)Art.Place(dc,star,x+14,484,12,.60);
        }
    }
    protected override void DrawPointer(DrawingContext dc,Point p){
        var tail=p+new Vector(21,21);
        dc.DrawLine(Art.P("#8f5336",8),p+new Vector(11,11),tail);
        dc.DrawLine(Art.P("#ffc471",4),p+new Vector(11,11),tail);
        dc.DrawEllipse(Art.B("#26dfffff"),Art.P("#655343",5),p,15,15);
        dc.DrawEllipse(null,Art.P("#fff5cf",2.6),p,15,15);
        Oval(dc,"#ffffff",p.X-7,p.Y-7,2,2);
    }
    protected override Point Demo(double t,Point p){
        if(found[1]>=0)return p;
        int i=found[0]<0?0:1;
        p+=(Target(i)-p)*.29;
        if(t-start>1.4+i*1.25)Press(p,t);
        return p;
    }
    public static void Check(){
        var game=new HideGame(new Random(105));
        int seen=0;
        for(int n=0;n<36;n++){
            game.Reset();game.Advance(.8);
            game.Press(new Point(400,382),.8);
            if(game.Score!=0)throw new Exception("Empty room click");
            for(int i=0;i<2;i++){
                seen|=1<<game.where[i];
                Point p=game.Target(i);
                game.Press(p,.8);game.Press(p,.81);
                if(game.Score!=i+1)throw new Exception("Hide spot "+game.where[i]);
            }
            int a=game.where[0],b=game.where[1];
            game.Advance(2);game.Advance(2.8);
            foreach(int index in game.where)if(index==a||index==b)throw new Exception("Reused hiding spot");
            game.Press(game.Target(0),Duration);
            if(game.Score!=2)throw new Exception("Late find");
        }
        if(seen!=(1<<spots.Length)-1)throw new Exception("Hide coverage");
    }
}
