using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed class CatchGame:MiniGame {
    enum Kind { Cookie, Pepper, Star }
    struct Drop {
        public Kind kind;
        public double x,land,flight;
        public double Progress(double now){return 1+(now-land)/flight;}
    }
    const double Rim=432,HalfBasket=45,Speed=1150;
    readonly List<Drop> drops=new List<Drop>();
    readonly static BitmapSource shop=Portrait.Load("bakery.png");
    static readonly BitmapSource[] lulu=new BitmapSource[3];
    static readonly DrawingGroup[] food=new DrawingGroup[3];
    static CatchGame(){
        var atlas=Portrait.Load("catch.png");
        for(int i=0;i<3;i++){
            lulu[i]=Portrait.Sprite(atlas,512*i+87,0,338,510);
            var item=Portrait.Sprite(atlas,512*i+40,550,432,432);
            food[i]=Art.Group(dc=>dc.DrawImage(item,new Rect(-26,-26,52,52)));
        }
    }
    public override string Title {get{return "接住小饼干";}}
    public double BasketX {get;private set;}
    double target,step,running,caughtAt,landingX;
    int next,delta;
    Kind last;
    public CatchGame(Random rng):base(rng){Reset();}
    public override void Reset(){
        shown=-Ready;Score=next=0;
        BasketX=target=Width/2;running=step=0;caughtAt=-10;
        drops.Clear();
        double x=Width/2,land=1.78;
        while(land<Duration){
            int n=drops.Count;
            // Ease into play with an ordinary cookie, then introduce the
            // bonus and pepper. Never schedule consecutive hazards.
            Kind kind=n==2?Kind.Star:n==4?Kind.Pepper:n<4?Kind.Cookie:
                random.Next(5)==0&&drops[n-1].kind!=Kind.Pepper?Kind.Pepper:
                random.Next(6)==0?Kind.Star:Kind.Cookie;
            if(n>0){
                double dx=120+random.Next(169);
                int sign=random.Next(2)==0?1:-1;
                if(x+dx*sign>Width-80||x+dx*sign<80)sign=-sign;
                x+=sign*dx;
            }
            drops.Add(new Drop{kind=kind,x=x,land=land,flight=1.95-.68*land/Duration});
            land+=.82-.40*land/Duration+.075*random.NextDouble();
        }
    }
    public override void Move(double x){
        target=Math.Max(66,Math.Min(Width-66,x));
    }
    double PositionAfter(double seconds){
        double distance=Math.Max(0,seconds)*Speed;
        return BasketX+Math.Max(-distance,Math.Min(distance,target-BasketX));
    }
    public override void Advance(double t){
        if(t<shown||shown>=Duration)return;
        t=Math.Min(Duration,t);
        // Sample the basket at the exact crossing, including when one slow
        // render skips over a whole cookie. Each drop is consumed only once.
        while(next<drops.Count&&drops[next].land<=t){
            Drop d=drops[next++];
            double x=PositionAfter(d.land-shown);
            if(Math.Abs(d.x-x)>HalfBasket)continue;
            last=d.kind;caughtAt=d.land;landingX=d.x-x;
            int before=Score;
            Award(last==Kind.Star?3:last==Kind.Pepper?-1:1);
            delta=Score-before;
        }
        double travel=PositionAfter(t-shown)-BasketX;
        BasketX+=travel;
        double dt=t-shown;
        if(dt>0){
            double stride=Math.Min(1,Math.Abs(travel)/dt/360);
            running+=(stride-running)*(1-Math.Exp(-dt*23));
            step+=dt*30*running;
        }
        shown=t;
    }
    protected override void DrawReady(DrawingContext dc){
        Panel(dc,new Rect(179,103,410,172),32);
        Label(dc,"左右移动鼠标，用篮子接饼干",384,136,23);
        for(int i=0;i<3;i++){
            int n=i==0?0:i==1?2:1;
            double x=235+121*i;
            Art.Place(dc,food[n],x,187);
            Label(dc,i==0?"+1":i==1?"+3":"−1",x+49,187,23,i==2?"#c03d32":"#754125");
        }
        Label(dc,Math.Ceiling(-shown).ToString(),384,237,39,"#ed7427");
    }
    protected override void DrawBoard(DrawingContext dc){
        dc.DrawImage(shop,new Rect(0,0,Width,Height));
        if(shown>=Duration){
            dc.DrawEllipse(Art.Glow("#8758250b"),null,new Point(128,484),77,12);
            dc.DrawImage(lulu[Score>0?1:0],new Rect(64,292,128,194));
            return;
        }
        DrawLulu(dc);
        if(shown<0)return;
        dc.PushClip(new RectangleGeometry(new Rect(0,49,Width,Height)));
        for(int i=Math.Max(0,next-2);i<drops.Count;i++){
            Drop d=drops[i];
            double u=d.Progress(shown);
            if(u<0)break;
            if(d.land==caughtAt||u>1.2)continue;
            double y=23+(Rim-23)*(.54*u+.46*u*u);
            double a=(i%2==0?1:-1)*u*(d.kind==Kind.Cookie?150:48);
            if(d.kind==Kind.Star){
                dc.DrawEllipse(Art.Glow("#fcfff486"),null,new Point(d.x,y),44,44);
                for(int j=0;j<3;j++){
                    double phase=j*2*Math.PI/3+shown*3;
                    Art.Place(dc,star,d.x+31*Math.Cos(phase),y+28*Math.Sin(phase),phase*46,.31);
                }
            }
            Art.Place(dc,food[(int)d.kind],d.x,y,a,d.kind==Kind.Cookie?.93:1);
        }
        dc.Pop();
    }
    void DrawLulu(DrawingContext dc){
        double age=shown-caughtAt;
        bool hot=last==Kind.Pepper&&age<.55;
        double reaction=Math.Sin(Math.PI*Scene.Clamp(age/.34));
        double stride=running*Math.Sin(step);
        double bob=-3*Math.Abs(stride)-(hot?9:4)*reaction+1.2*Math.Cos(5*shown);
        int pose=hot?2:age<.36?1:0;
        BitmapSource sprite=lulu[pose];
        dc.DrawEllipse(Art.Glow("#8758250b"),null,new Point(BasketX,492),77,12);
        dc.PushTransform(new TranslateTransform(BasketX,Rim+bob));
        // Atlas y=346 is the centre of the basket. The two feet below
        // the orange shorts take turns lifting as the basket travels.
        const double scale=.38;
        Rect r=new Rect(-169*scale,-346*scale,338*scale,510*scale);
        for(int side=-1;side<=1;side+=2){
            dc.PushClip(new RectangleGeometry(new Rect(side<0?-47:0,47,47,19)));
            dc.DrawImage(sprite,new Rect(r.X+side*stride*2,r.Y-5*Math.Max(0,stride*side),r.Width,r.Height));
            dc.Pop();
        }
        dc.PushClip(new RectangleGeometry(new Rect(-65,-133,130,181)));
        dc.DrawImage(sprite,r);dc.Pop();
        if(age<.15){
            double u=age/.15;
            dc.PushClip(Geometry.Parse("M-46 -50 H46 V-1 Q0 14 -46 -1 Z"));
            Art.Place(dc,food[(int)last],landingX*(1-u),24*u,80*u,.9*(1-u));
            dc.Pop();
        }
        if(hot)Fire(dc,age,BasketX>Width-170?-1:1);
        if(age<.53){
            double fade=1-Scene.Smooth((age-.30)/.23);
            double x=BasketX<110?79:-79;
            if(hot&&BasketX>Width-170)x=52;
            double y=-91-50*age;
            dc.PushOpacity(fade);
            if(!hot)for(int i=0;i<4;i++){
                double side=i%2==0?-1:1;
                Art.Place(dc,star,side*(52+49*age+i*3),-5-i*8-85*age,age*145+i*40,.42);
            }
            string value=delta>0?"+"+delta:delta.ToString();
            dc.DrawRoundedRectangle(Art.B(hot?"#d94229":"#a66025"),Art.P("#fff7db",2),
                new Rect(x-25,y-17,50,34),17,17);
            Label(dc,value,x,y-1,22,"#ffffff");
            dc.Pop();
        }
        dc.Pop();
    }
    static readonly Geometry flame=Geometry.Parse("M0 0 Q24 -42 61 -30 L53 -39 Q79 -38 105 -63 Q104 -37 87 -19 L106 -24 Q71 17 40 5 Q23 -2 0 0 Z");
    static void Fire(DrawingContext dc,double age,double side){
        double k=Scene.Smooth(age/.1)*(1-Scene.Smooth((age-.30)/.25));
        dc.PushTransform(new TranslateTransform(0,-28));
        dc.PushTransform(new ScaleTransform(side*k,k));
        dc.PushTransform(new RotateTransform(5*Math.Sin(age*41)));
        dc.DrawGeometry(Gradient("#ff5231","#ff9c1f"),Art.P("#f25c24",2),flame);
        dc.PushTransform(new ScaleTransform(.74,.68));
        dc.DrawGeometry(Gradient("#ffd02c","#fff9a1"),null,flame);
        dc.Pop();
        for(int i=0;i<6;i++){
            double u=(age*2.7+i*.17)%1;
            Oval(dc,i%2==0?"#ffa41a":"#ff6932",70+69*u,-21-50*u+13*Math.Sin(5*i),5-4*u,3-2*u);
        }
        dc.Pop();dc.Pop();dc.Pop();
    }
    protected override Point Demo(double t,Point previous){
        if(next<drops.Count){
            Drop d=drops[next];
            // Show one hot pepper reaction before demonstrating how to dodge.
            double aim=d.x;
            if(d.kind==Kind.Pepper&&next!=4)aim+=d.x<Width/2?125:-125;
            // Leave time for the basket reaction, then run to the next drop.
            if(next==0||t-drops[next-1].land>.14)Move(aim);
        }
        return new Point(BasketX,470);
    }
    public static void Check(){
        var game=new CatchGame(new Random(59));
        game.Move(-1);game.Advance(-1);
        if(game.BasketX!=66)throw new Exception("Left boundary");
        game.Move(Width+1);game.Advance(0);
        if(game.BasketX!=Width-66)throw new Exception("Right boundary");
        game.drops.Clear();
        game.drops.Add(new Drop{kind=Kind.Pepper,x=384,land=.6});
        game.drops.Add(new Drop{kind=Kind.Cookie,x=384+HalfBasket,land=1.1});
        game.drops.Add(new Drop{kind=Kind.Star,x=384,land=1.6});
        game.drops.Add(new Drop{kind=Kind.Pepper,x=384,land=2.1});
        game.drops.Add(new Drop{kind=Kind.Cookie,x=384-HalfBasket-1,land=2.6});
        game.Move(384);
        game.Advance(.7);
        if(game.Score!=0||game.caughtAt!=.6)throw new Exception("Pepper floor");
        game.Advance(1.9);game.Advance(1.9);
        if(game.Score!=4)throw new Exception("Dropped frame scoring");
        game.Advance(Duration+1);
        if(game.Score!=3||game.Best!=4)throw new Exception("Basket miss or penalty");
        game.Reset();
        if(game.Score!=0||game.Best!=4||game.next!=0||game.BasketX!=384)throw new Exception("Cookie restart");
        for(int i=0;i<game.drops.Count;i++){
            var d=game.drops[i];
            if(d.x<66||d.x>Width-66||d.land>=Duration)throw new Exception("Drop outside field");
            if(i>0&&Math.Abs(d.x-game.drops[i-1].x)>Speed*(d.land-game.drops[i-1].land))
                throw new Exception("Unreachable catch");
        }
    }
}
