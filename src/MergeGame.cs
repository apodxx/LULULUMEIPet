using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;

sealed class MergeGame:MiniGame {
    public override string Title {get{return "合成大噜噜";}}
    public override Cursor FieldCursor {get{return Cursors.Cross;}}
    public override double EndTime {get{return finish;}}
    protected override string Result {get{return won?"抱抱合成成功！":"玩具箱装满啦";}}
    public int Count {get{return balls.Count;}}
    const double Left=160,Right=608,Floor=486,Line=156,Release=116,Step=1.0/120;
    const int Last=8;
    static readonly double[] radius={17,21,25,30,36,44,53,64,78};
    static readonly string[] colors={"#ffb13e","#ff91b2","#609deb","#e564ae","#9676da","#f05c55","#56bbbc","#ed9524","#ed5271"};
    static readonly string[] names={"橘子","嫩芽","耳机","蝴蝶结","墨镜","草莓","晚安","皇冠","抱抱"};
    sealed class Ball {
        public Point p;
        public Vector v;
        public int level;
        public double born;
        public double R {get{return radius[level];}}
        public Ball(Point center,int n,double time){p=center;level=n;born=time;}
    }
    struct Burst {public Point p;public double at;public int points;}
    readonly List<Ball> balls=new List<Ball>();
    readonly List<Burst> effects=new List<Burst>();
    double aim,clock,nextDrop,danger,finish;
    int current,next;
    bool won;
    public MergeGame(Random rng):base(rng){Reset();}
    public override void Reset(){
        Score=0;shown=-Ready;clock=nextDrop=danger=0;
        balls.Clear();effects.Clear();won=false;
        finish=double.PositiveInfinity;
        aim=Width/2;current=next=0;
    }
    public override void Move(double x){
        aim=Math.Max(Left+radius[current],Math.Min(Right-radius[current],x));
    }
    bool Free(){
        Point p=new Point(aim,Release);
        foreach(var b in balls)if((b.p-p).Length<b.R+radius[current]-.05)return false;
        return true;
    }
    public override void Press(Point p,double now){
        if(now<0||shown<0||now<nextDrop||!double.IsInfinity(finish)||p.X<Left||p.X>Right||p.Y<83||p.Y>Floor)return;
        Move(p.X);
        Advance(now);
        if(!double.IsInfinity(finish)||!Free())return;
        var b=new Ball(new Point(aim,Release),current,clock);
        b.v.Y=55;balls.Add(b);
        current=next;next=random.Next(4);Move(aim);
        nextDrop=now+.36;
    }
    public override void Advance(double t){
        if(t<shown)return;
        shown=t;
        if(t<0||!double.IsInfinity(finish))return;
        // Bound work after suspend or a slow repaint. Never integrate a large
        // time step that would let two small balls tunnel through each other.
        if(t-clock>.3){double skipped=t-clock-.3;clock+=skipped;
            foreach(var b in balls)b.born+=skipped;
        }
        while(clock+Step<=t&&double.IsInfinity(finish)){
            clock+=Step;Simulate();
        }
        effects.RemoveAll(e=>t-e.at>.55);
    }
    static void Walls(Ball b){
        if(b.p.X<Left+b.R){b.p.X=Left+b.R;b.v.X=Math.Abs(b.v.X)*.22;}
        if(b.p.X>Right-b.R){b.p.X=Right-b.R;b.v.X=-Math.Abs(b.v.X)*.22;}
        if(b.p.Y>Floor-b.R){
            b.p.Y=Floor-b.R;
            b.v.Y=b.v.Y>60?-b.v.Y*.19:0;
            b.v.X*=.94;
        }
    }
    void Combine(int i,int j){
        Ball a=balls[i],b=balls[j];
        Point center=a.p+(b.p-a.p)*.5;
        var larger=new Ball(center,a.level+1,clock);
        larger.v=(a.v+b.v)*.32+new Vector(0,-52);
        Walls(larger);
        balls.RemoveAt(j);balls[i]=larger;
        int value=1<<larger.level;
        Award(value);
        effects.Add(new Burst{p=larger.p,points=value,at=clock});
        if(larger.level==Last){won=true;finish=shown+1.35;}
    }
    void Simulate(){
        foreach(var b in balls){
            b.v.Y+=1220*Step;
            b.v.X*=.995;
            b.p+=b.v*Step;
            Walls(b);
        }
        bool high=false;
        for(int k=0;k<5;k++){
            for(int i=0;i<balls.Count;i++){
                Ball a=balls[i];
                for(int j=i+1;j<balls.Count;j++){
                    Ball b=balls[j];
                    Vector axis=b.p-a.p;
                    double length=a.R+b.R;
                    if(axis.LengthSquared>length*length)continue;
                    if(a.level==b.level&&a.level<Last){
                        Combine(i,j);
                        if(won)return;
                        a=balls[i];continue;
                    }
                    double distance=axis.Length;
                    Vector normal=distance<.0001?new Vector(1,0):axis/distance;
                    // Mass is proportional to disc area. Correct overlap and
                    // exchange only the inward component of velocity.
                    double share=b.R*b.R/(a.R*a.R+b.R*b.R);
                    double inward=Vector.Multiply(a.v-b.v,normal);
                    if(inward>0){
                        Vector impulse=normal*(inward*(inward>75?1.16:1));
                        a.v-=share*impulse;b.v+=(1-share)*impulse;
                    }
                    Vector overlap=normal*(length-distance);
                    a.p-=share*overlap;b.p+=(1-share)*overlap;
                }
            }
            foreach(var b in balls)Walls(b);
        }
        foreach(var b in balls)if(clock-b.born>.65&&b.p.Y-b.R<Line){high=true;break;}
        danger=high?danger+Step:0;
        if(danger>1.25)finish=shown;
    }

    static readonly DrawingGroup[] pieces=MakePieces();
    static DrawingGroup[] MakePieces(){
        var list=new DrawingGroup[Last+1];
        for(int i=0;i<=Last;i++){
            int n=i;
            list[n]=Art.Group(dc=>{
                Oval(dc,"#60372343",0,2,50,50);
                dc.DrawEllipse(Art.Rad("#ffffff","#fff9f0",colors[n],.37,.29,.75,.80),
                    Art.P(colors[n],3),new Point(),48.5,48.5);
                dc.DrawEllipse(null,Art.P("#ddffffff",1.8),new Point(),45.8,45.8);
                dc.DrawImage(PlushFaces.Art[n],n==Last?new Rect(-48,-42,96,84):new Rect(-44,-44,88,88));
            });
        }
        return list;
    }
    static void Piece(DrawingContext dc,int n,double x,double y,double r){
        Art.Place(dc,pieces[n],x,y,0,r/50);
    }
    static readonly DrawingGroup board=Art.Group(dc=>{
        dc.DrawRectangle(Gradient("#9b9ce4","#f6c4dc"),null,new Rect(0,0,Width,Height));
        for(int j=0;j<12;j++)for(int i=0;i<17;i++){
            double x=48*i+24*(j%2),y=47*j;
            Oval(dc,"#44ffffff",x,y,3.5,3.5);
        }
        Panel(dc,new Rect(150,84,468,412),24,"#fff2d9","#ffd493","#b26753");
        dc.DrawRoundedRectangle(Gradient("#ebf6fe","#fbe7ee"),Art.P("#d99d6a",2),
            new Rect(Left,93,Right-Left,Floor-93),17,17);
        dc.PushClip(new RectangleGeometry(new Rect(Left,93,Right-Left,Floor-93),17,17));
        for(int i=0;i<6;i++){
            double x=194+i*77;
            Oval(dc,"#adffffff",x,463,38,23);
            Oval(dc,"#adffffff",x+28,469,26,16);
        }
        dc.Pop();
        Panel(dc,new Rect(16,93,120,131),23);
        Label(dc,"下一颗",76,117,19);
        Panel(dc,new Rect(16,245,120,157),23,"#fffaf6","#ffd9e7","#c6808a");
        Label(dc,"合成目标",76,270,18,"#ac496b");
        Piece(dc,Last,76,328,43);
        Label(dc,"抱抱",76,382,17,"#ac496b");
        Panel(dc,new Rect(632,93,120,399),23);
        Label(dc,"合成顺序",692,118,18);
        for(int i=0;i<=Last;i++){
            double y=153+i*39.5;
            Piece(dc,i,660,y,17);
            Label(dc,names[i],713,y,16);
        }
        Label(dc,"左右瞄准",76,435,17,"#673a60");
        Label(dc,"点击投放",76,463,17,"#673a60");
    });
    protected override void DrawTrophy(DrawingContext dc){
        if(!won){base.DrawTrophy(dc);return;}
        Art.Place(dc,star,296,126,-18,1.22);
        Art.Place(dc,star,472,126,18,1.22);
        dc.DrawImage(PlushFaces.Art[Last],new Rect(314,48,140,122));
    }
    protected override void DrawStatus(DrawingContext dc){
        Panel(dc,new Rect(552,17,135,46),23);
        Label(dc,"最高 "+Best,619,39,18,"#805184");
    }
    protected override void DrawReady(DrawingContext dc){
        Panel(dc,new Rect(190,191,388,154),30);
        Label(dc,"相同表情碰在一起就能合成",384,226,23);
        Label(dc,"别让玩具堆过红线",384,265,18,"#bd4458");
        Label(dc,Math.Ceiling(-shown).ToString(),384,304,37,"#e87527");
    }
    protected override void DrawBoard(DrawingContext dc){
        dc.DrawDrawing(board);Piece(dc,next,76,171,32);
        Pen line=Art.P(danger>0?"#d62832":"#db7487",danger>0?3:1.8).Clone();
        line.DashStyle=new DashStyle(new[]{3.2,3.2},0);
        dc.DrawLine(line,new Point(Left,Line),new Point(Right,Line));
        if(double.IsInfinity(finish)){
            double r=radius[current],end=Floor-r;
            foreach(var b in balls){
                double dx=b.p.X-aim,sum=r+b.R;
                if(Math.Abs(dx)<sum)end=Math.Min(end,b.p.Y-Math.Sqrt(sum*sum-dx*dx));
            }
            bool free=Free();
            if(free){
                for(double y=Release+r+9;y<end;y+=11)Oval(dc,"#a48a71a1",aim,y,2.2,2.2);
                dc.DrawEllipse(Art.B("#3affffff"),Art.P(colors[current],1.6),new Point(aim,end),r,r);
            }
            dc.PushOpacity(!free?.3:shown<nextDrop?.5:1);
            Piece(dc,current,aim,Release,r);dc.Pop();
        }
        foreach(var b in balls){
            double pop=Math.Sin(Scene.Clamp((shown-b.born)/.20)*Math.PI);
            Piece(dc,b.level,b.p.X,b.p.Y,b.R*(1+.065*pop));
        }
        foreach(var e in effects){
            double u=Scene.Clamp((shown-e.at)/.55);
            if(u>=1)continue;
            dc.PushOpacity(1-u*u);
            for(int j=0;j<7;j++){
                double a=j*Math.PI*2/7;
                double d=25+u*60;
                Art.Place(dc,star,e.p.X+Math.Cos(a)*d,e.p.Y+Math.Sin(a)*d,j*33+u*60,.53*(1-u));
            }
            double y=e.p.Y-30-45*u;
            Label(dc,"+"+e.points,e.p.X,y+2,23,"#904420");
            Label(dc,"+"+e.points,e.p.X,y,23,"#fff8cf");dc.Pop();
        }
        if(danger>0&&!won){
            Panel(dc,new Rect(299,168,170,33),16,"#ffaf88","#dc4756","#b73944");
            Label(dc,"快合成，要满啦",384,184,17,"#ffffff");
        }
    }
    protected override Point Demo(double t,Point p){
        if(!double.IsInfinity(finish))return p;
        double x=aim;
        double top=0;
        foreach(var b in balls){
            if(b.level!=current||b.p.Y<Line||b.p.Y>Floor-b.R+1)continue;
            if(top==0||b.p.Y<top){top=b.p.Y;x=b.p.X;}
        }
        if(top==0){
            // Pick the emptiest landing column for a new face.
            double best=-1;
            for(double col=Left+55;col<Right;col+=108){
                double y=Floor;
                foreach(var b in balls)if(Math.Abs(b.p.X-col)<b.R+radius[current])y=Math.Min(y,b.p.Y-b.R);
                if(y>best){best=y;x=col;}
            }
        }
        p+= (new Point(x,235)-p)*.43;Move(p.X);
        if(t>nextDrop+.43&&Math.Abs(p.X-x)<6)Press(p,t);
        return p;
    }
    public static void Check(){
        var g=new MergeGame(new Random(28));
        Point center=new Point(384,200);
        g.Press(center,-1);
        if(g.Count!=0)throw new Exception("Drop before countdown");
        g.Advance(0);g.Press(center,0);g.Press(center,.01);
        if(g.Count!=1)throw new Exception("Drop cooldown");
        for(int i=1;i<=120;i++){
            if(i==45)g.Press(center,i/60.0);
            g.Advance(i/60.0);
        }
        if(g.Score!=2||g.Count!=1||g.balls[0].level!=1)throw new Exception("Merge pair");
        g.Reset();g.Advance(0);
        g.balls.Add(new Ball(new Point(290,350),0,0));
        g.balls.Add(new Ball(new Point(322,350),0,0));
        g.balls.Add(new Ball(new Point(346,350),1,0));
        g.Advance(.15);
        if(g.Count!=1||g.Score!=6)throw new Exception("Merge chain");
        g.Reset();g.Advance(0);
        g.balls.Add(new Ball(new Point(314,390),Last-1,0));
        g.balls.Add(new Ball(new Point(440,390),Last-1,0));
        g.Advance(.05);
        if(!g.won||g.Count!=1||g.balls[0].level!=Last||g.Score!=256)throw new Exception("Final hug");
        g.Reset();g.Advance(0);
        if(g.Count!=0||g.Score!=0||g.Best!=256||!double.IsInfinity(g.EndTime))throw new Exception("Merge reset");
        // A vertical stack of alternating levels cannot merge and must time out.
        double levelY=Floor;
        for(int i=0;i<10;i++){
            int n=i%2;levelY-=radius[n];
            g.balls.Add(new Ball(new Point(384,levelY),n,0));levelY-=radius[n];
        }
        for(int i=1;i<160;i++)g.Advance(i/60.0);
        if(double.IsInfinity(g.EndTime)||g.won||g.Score!=0)throw new Exception("Stack limit");
    }
}
