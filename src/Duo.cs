using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// All input coordinates refer to the last painted 600-unit scene.
sealed class Duo {
    public static readonly string[] Actions={"butterfly","tv","hug","kiss","sofa"};
    public static readonly string[] Labels={"一起捉蝴蝶","一起看电视 · 爆米花","抱抱","亲亲","一起看电视 · 沙发夜场"};
    public static bool IsPair(string id){return Array.IndexOf(Actions,id)>=0;}
    public static Duo Create(string id){return IsPair(id)?new Duo(id):null;}
    const double Arrival=Relay.Meet,Departure=Relay.Duration-Relay.Goodbye,Floor=421;
    bool Television {get{return mode=="tv"||mode=="sofa";}}
    bool dozing;
    readonly string mode;
    double finish,tapped=-10,caught=-10,changed=-10,snack=-10;
    int side,score,channel;
    bool leaving,visible;
    Point butterfly,prize;
    public double Duration {get{return finish+Departure;}}
    static readonly Rect close=new Rect(481,435,70,66),tv=new Rect(363,217,226,209);
    static readonly Rect couple=new Rect(106,50,388,378),sofa=new Rect(18,100,345,326);
    static readonly Brush shadow=Art.Glow("#86462413"),hit=Art.B("#01000000");
    static double Ease(double n){return Scene.Smooth(n);}
    static double Hop(double n){n=Scene.Clamp(n);return 4*n*(1-n);}
    Duo(string id){
        mode=id;finish=Arrival+(id=="butterfly"?22:Television?28:10);
        if(mode=="sofa")channel=3;
        var art=Frames.Ready; // Decode only when a pair is requested.
        if(art==null)throw new InvalidDataException("Missing duo art");
    }
    static class Frames {
        internal static readonly DrawingGroup Ready,KissL,KissR,Watching,Laughing,RunL,RunR;
        internal static DrawingGroup Cut(BitmapSource img,int l,int t,int r,int b,int x,int y){
            var cut=Portrait.Sprite(img,l,t,r-l,b-t);
            var frame=new DrawingGroup();
            RenderOptions.SetBitmapScalingMode(frame,BitmapScalingMode.HighQuality);
            using(var dc=frame.Open())dc.DrawImage(cut,new Rect(l-x,t-y,r-l,b-t));
            frame.Freeze();return frame;
        }
        static Frames(){
            var img=Portrait.Load("duo.png");
            Ready=Cut(img,40,28,503,490,272,471);
            KissL=Cut(img,535,24,992,490,766,471);
            KissR=Cut(img,1030,29,1490,490,1257,473);
            Watching=Cut(img,21,550,509,990,267,963);
            Laughing=Cut(img,521,550,991,990,762,962);
            RunL=Cut(img,1000,556,1257,985,1126,951);
            RunR=Cut(img,1257,556,1510,985,1394,951);
        }
    }

    static class Sofa {
        static readonly BitmapSource sheet=Portrait.Load("sofa.png");
        internal static readonly DrawingGroup Awake=Frames.Cut(sheet,8,0,979,792,494,767);
        internal static readonly DrawingGroup Asleep=Frames.Cut(sheet,1008,0,1974,792,1487,767);
    }
    bool Active(double age){return !leaving&&age>=Arrival+.32&&age<finish-.32;}
    bool OnButterfly(Point p,double age){return visible&&age-caught>.84&&(p-butterfly).Length<=54;}
    public bool Hit(Point p,double age){
        if(!Active(age))return false;
        if(close.Contains(p))return true;
        if(mode=="butterfly")return OnButterfly(p,age);
        if(Television)return tv.Contains(p)||sofa.Contains(p);
        return couple.Contains(p);
    }
    public void Tap(Point p,double age){
        if(!Hit(p,age))return;
        if(close.Contains(p)){finish=age+.33;leaving=true;return;}
        if(age-tapped<.14)return;
        if(mode=="butterfly"){
            score++;prize=butterfly;caught=age;visible=false;
        }else if(Television){
            if(tv.Contains(p)){
                channel=(channel+1)%(mode=="sofa"?4:3);changed=age;dozing=false;
            }else if(mode=="sofa")dozing=!dozing;
            else snack=age;
        }else side=p.X<300?0:1;
        tapped=age;finish=Math.Max(finish,age+6);
    }
    public void Draw(DrawingContext dc,Scene scene,Relay relay,Action<DrawingContext,int,double> seat){
        double age=scene.age,t=age-Arrival,remain=finish-age;
        // Preserve the active worker. Use the walk-out for the opposite shift
        // so it is the original worker who sits back down at the keyboard.
        if(t<0||remain<=0){
            bool end=remain<=0;
            double clock=end?Math.Min(Relay.Duration,Relay.Goodbye-remain):age;
            double progress=Ease(((end?Duration-age:age)-.34)/(Arrival-.34));
            dc.PushTransform(new TranslateTransform(0,-38*progress));
            dc.PushTransform(new ScaleTransform(1-.14*progress,1-.14*progress,300,459));
            relay.Draw(dc,end?1-scene.who:scene.who,clock,scene.pets,seat);
            dc.Pop();dc.Pop();return;
        }
        double mix=Ease(t/.36)*Ease(remain/.33);
        if(mix<=.64){
            dc.PushTransform(new TranslateTransform(0,-38));
            dc.PushTransform(new ScaleTransform(.86,.86,300,459));
            relay.Partners(dc,128-30*mix,12*Hop(mix),mix>.42,remain<.33);
            dc.Pop();dc.Pop();
        }
        else{
            if(mode=="butterfly")Chase(dc,t,age);
            else if(Television)Watch(dc,t,age,Ease((t-.205)/.365)*Ease((remain-.19)/.35));
            else Cuddle(dc,scene.pets[0].love,relay.Hug,t,age);
        }
        string message=mode=="butterfly"?"点蝴蝶一起捉   × "+score:
            mode=="tv"?"点电视换台 · 点它们吃爆米花":
            mode=="sofa"?(dozing?"点沙发叫醒它们 · 点电视换台":"点沙发打个盹 · 点电视换台"):
            mode=="hug"?"点一点，抱得更紧":"点谁，谁就主动亲亲";
        dc.PushOpacity(mix);
        Art.Box(dc,"#FFF9EE",Art.P("#EAC693",2),65,442,400,52,26);
        Art.Text(dc,message,"#794120",Television?25:27,265,466);
        dc.DrawEllipse(Art.B("#FFF9EE"),Art.P("#EAC693",2),new Point(516,468),26,26);
        var pen=Art.P("#98593C",4);
        dc.DrawLine(pen,new Point(507,459),new Point(525,477));
        dc.DrawLine(pen,new Point(507,477),new Point(525,459));
        dc.DrawRectangle(hit,null,close);
        dc.Pop();
    }
    void Cuddle(DrawingContext dc,Drawing heart,Drawing embrace,double t,double age){
        dc.DrawRectangle(hit,null,couple);
        double dt=age-tapped;
        bool hugging=mode=="hug",manual=dt<2.2;
        double period=hugging?3.35:2.72;
        double beat=manual?dt+.43:t%period;
        double hold=hugging?2.63:1.57;
        int who=manual?side:(int)(t/period)%2;
        double contact=Ease((beat-.33)/.28)*Ease((hold+.27-beat)/.27);
        double sway=Math.Sin(beat*4.8);
        double bounce=Hop((beat-.38)/.43);
        for(int k=-1;k<=1;k+=2)
            dc.DrawEllipse(shadow,null,new Point(300+79*k,Floor),102,12);
        if(contact<.5){
            Art.Place(dc,Frames.Ready,300,Floor-5*bounce,1.4*sway,.811+.008*sway);
        }else{
            double lift=manual?14*bounce:6*bounce;
            double tilt=hugging?2.8*sway:(who==0?1:-1)*(1+2*bounce);
            Art.Place(dc,hugging?embrace:who==0?Frames.KissL:Frames.KissR,
                300,Floor-lift,tilt,(hugging?.879:.81)*(1+.024*bounce+.008*sway));
        }
        for(int i=0;i<(manual?5:3);i++){
            double u=(beat-.49-i*.145)/1.48;
            if(u<0||u>=1)continue;
            double x=300+(i==0?0:(i%2==0?1:-1)*((i<3?110:167)+44*u));
            double y=(i==0?117:128)-93*u;
            Art.Place(dc,heart,x,y,12*Math.Sin(5*u+i),(.36+(i==0?.46:0))*Ease(u*6)*Ease((1-u)*4));
        }
    }

    static readonly DrawingGroup wing=Art.Group(dc=>{
        var rim=Art.P("#365C98",2.7);
        dc.DrawGeometry(Art.Rad("#DDFFFF","#6AD7FF","#4983DD",.48,.57,.65,.8),rim,
            Geometry.Parse("M 0,0 C 10,-37 53,-47 46,-17 Q 42,0 16,3 C 48,0 34,36 16,25 Q 5,21 0,0 Z"));
        dc.DrawEllipse(Art.B("#EAFFFC"),null,new Point(33,-23),6,5);
        dc.DrawEllipse(Art.B("#FFF8D2"),null,new Point(22,14),4,4);
    });
    static void Butterfly(DrawingContext dc,Point pos,double t){
        dc.PushTransform(new TranslateTransform(pos.X,pos.Y));
        dc.PushTransform(new RotateTransform(17*Math.Cos(t*2)));
        for(int i=-1;i<=1;i+=2){
            dc.PushTransform(new ScaleTransform(i*(.69+.31*Math.Cos(24*t)),1));
            dc.DrawDrawing(wing);dc.Pop();
            dc.DrawLine(Art.P("#563E63",2.4),new Point(0,-9),new Point(i*8,-23));
        }
        dc.DrawEllipse(Art.B("#503358"),null,new Point(0,0),5,16);
        dc.Pop();dc.Pop();
    }
    static Point Flight(double t){
        return new Point(300+165*Math.Sin(1.51*t)+35*Math.Sin(3.02*t),
                         97+39*Math.Sin(t*3.02+.1)+19*Math.Sin(5.1*t));
    }
    void Chase(DrawingContext dc,double t,double age){
        butterfly=Flight(t);
        double dt=age-caught;
        visible=dt>.84;
        double jump=Hop(dt/.65);
        double target=Flight(t-.24).X;
        double shift=(target-300)*.32;
        for(int i=0;i<2;i++){
            int sign=i==0?-1:1;
            double phase=t*8+i*1.9;
            double x=300+shift+sign*(116-15*jump+5*Math.Sin(phase));
            double stride=Math.Abs(Math.Sin(phase));
            double lift=14*stride+(dt<.75?Hop((dt-.065*i)/.63)*62:0);
            dc.DrawEllipse(shadow,null,new Point(x,Floor),85-26*jump,11);
            Art.Place(dc,i==0?Frames.RunL:Frames.RunR,x,Floor-lift,
                3*Math.Sin(phase)+shift*.045-sign*4*jump,.743);
        }
        if(visible){
            dc.DrawEllipse(hit,null,butterfly,54,54);
            for(int i=1;i<=5;i++)dc.DrawEllipse(Art.B("#A1B9E8FF"),null,Flight(t-i*.053),7-i,7-i);
            Butterfly(dc,butterfly,t);
        }
        if(dt<.43){
            // The first pair of paws meets at the top of the leap.
            double land=Ease(dt/.31);
            Point hands=new Point(300+shift,Floor-169-62*jump);
            dc.PushOpacity(1-Ease((dt-.30)/.13));
            Butterfly(dc,prize+(hands-prize)*land,t);dc.Pop();
        }
        if(dt>=.3&&dt<.84){
            double u=(dt-.3)/.54;
            var origin=new Point(300+(Flight(t-dt+.06).X-300)*.32,190);
            for(int i=0;i<9;i++){
                double a=i*Math.PI*2/9;
                dc.DrawEllipse(Art.B(i%2==0?"#FFB834":"#77D1FF"),null,
                    origin+new Vector(Math.Cos(a),Math.Sin(a))*(18+62*u),9*(1-u),9*(1-u));
            }
            Art.Text(dc,"+1","#AB5224",34,origin.X,origin.Y-72-48*u);
        }
    }
    static readonly DrawingGroup set=Art.Group(dc=>{
        var edge=Art.P("#824531",3);
        for(int i=-1;i<=1;i+=2){
            double x=475+41*i;
            dc.DrawLine(Art.P("#734F39",5),new Point(475,254),new Point(x,207));
            dc.DrawEllipse(Art.B("#FDB049"),edge,new Point(x,207),7,7);
            dc.DrawLine(Art.P("#7A432B",14),new Point(x,395),new Point(x+12*i,414));
        }
        Art.Box(dc,"#AD4931",edge,370,248,210,153,27);
        dc.DrawRoundedRectangle(Art.Rad("#FFDB91","#FFAB59","#EB703E",.33,.18,.78,.95),
            edge,new Rect(368,240,210,153),27,27);
        Art.Box(dc,"#67362B",null,379,252,153,127,21);
        for(int i=0;i<2;i++){
            dc.DrawEllipse(Art.B("#BB583F"),null,new Point(553,280+39*i),16,16);
            dc.DrawEllipse(Art.B("#FFF4CB"),edge,new Point(552,277+39*i),14,14);
        }
        for(int i=0;i<4;i++)Art.Box(dc,"#9B492E",null,541,341+i*8,24,4,2);
    });
    static void Dot(DrawingContext dc,string c,double x,double y,double r){
        dc.DrawEllipse(Art.B(c),null,new Point(x,y),r,r);
    }
    void Broadcast(DrawingContext dc,double t){
        // Tiny silent channels: a fish, an orbiting planet and a bunny.
        dc.PushTransform(new TranslateTransform(386,259));
        dc.PushClip(new RectangleGeometry(new Rect(0,0,139,113),15,15));
        Art.Box(dc,channel==0?"#62C9DC":channel==1?"#463D83":channel==3?"#2B396A":"#FFD78D",null,0,0,139,113,0);
        if(channel==3){
            // A moonlit sky with twinkling stars, shooting stars and distant hills.
            for(int i=0;i<17;i++){
                double r=1.55+Math.Cos(t*2.7+i);
                Dot(dc,"#FFF5D1",(i*57+14)%139,(i*31+7)%80,r);
            }
            double u=(t%3.8)/1.35;
            if(u<1){
                Point star=new Point(136-146*u,6+53*u);
                dc.DrawLine(Art.P("#AFD6FF",2.7),star,star+new Vector(25,-9));
                Dot(dc,"#FFF6BB",star.X,star.Y,4);
            }
            Dot(dc,"#FFE09F",44,40,23);
            Dot(dc,"#2B396A",53,33,21);
            Dot(dc,"#647DB1",118,158,89);Dot(dc,"#405586",6,167,93);
            Dot(dc,"#919EDD",64,209,118);
        }else if(channel==0){
            for(int i=0;i<9;i++)dc.DrawEllipse(null,Art.P("#B8F3F6",2),
                new Point(10+((i*47)%127),122-(i*17+t*30)%134),4+i%4,4+i%4);
            for(int i=0;i<6;i++)Dot(dc,"#2996BA",i*31,126+5*Math.Sin(i+t*3),31);
            double x=73+20*Math.Sin(t*2),y=56+15*Math.Cos(t*3);
            dc.DrawEllipse(Art.B("#FF895D"),null,new Point(x-27,y),12,18-4*Math.Cos(t*9));
            dc.DrawEllipse(Art.B("#FFB82D"),null,new Point(x,y),29,22);
            Dot(dc,"#FFF9EF",x+11,y-6,9);Dot(dc,"#703526",x+14,y-6,5);
            dc.DrawEllipse(Art.B("#F27238"),null,new Point(x-10,y+6),10,6);
        }else if(channel==1){
            for(int i=0;i<18;i++)Dot(dc,"#FFF6B6",(i*41+160-12*t%160)%160,i*37%111,2+Math.Sin(t*5+i));
            dc.PushTransform(new RotateTransform(-19,69,56));
            Dot(dc,"#FFB998",69,56,31);
            dc.DrawEllipse(null,Art.P("#FFDF81",7),new Point(69,56),51,10);
            Dot(dc,"#CBF4FA",69+51*Math.Cos(t*3),56+10*Math.Sin(t*3),8);
            dc.Pop();
        }else{
            Dot(dc,"#99C678",16,175,105);Dot(dc,"#81B669",132,162,92);
            double y=77-23*Math.Abs(Math.Sin(3.9*t));
            for(int i=-1;i<=1;i+=2){
                dc.DrawEllipse(Art.B("#FFF7E9"),null,new Point(70+12*i,y-27),9,23);
                dc.DrawEllipse(Art.B("#FFB9A5"),null,new Point(70+12*i,y-27),4,17);
            }
            Dot(dc,"#FFF7E9",70,y,26);
            for(int i=-1;i<=1;i+=2)Dot(dc,"#5B3326",70+10*i,y-2,4);
            Dot(dc,"#F28E88",70,y+5,4);
        }
        dc.Pop();dc.Pop();
    }
    void Watch(DrawingContext dc,double t,double age,double settle){
        dc.DrawRectangle(hit,null,sofa);dc.DrawRectangle(hit,null,tv);
        double dt=age-snack;
        bool laugh=dt<1.06||age-changed<.9||t%4.9>3.86;
        double bob=laugh?Math.Abs(Math.Sin(t*11))*9:1.2*Math.Sin(t*3);
        double seat=300-110*settle;
        dc.DrawEllipse(shadow,null,new Point(seat,Floor),185,16);
        if(mode=="sofa"){
            double x=seat-2;
            double y=Floor-12*Hop(settle);
            bool blink=!dozing&&t%4.85>4.68;
            if(dozing){
                for(int i=0;i<3;i++){
                    double u=(t*.47+i/3.0)%1;
                    dc.PushOpacity(Math.Sin(u*Math.PI));
                    Art.Text(dc,"z","#6984B8",22+14*u,x+89+31*u,y-265-103*u);dc.Pop();
                }
            }
            // Only blink above the blanket. The remote stays in the raised paw.
            Art.Place(dc,dozing?Sofa.Asleep:Sofa.Awake,x,y,0,.369);
            if(blink){
                dc.PushClip(new RectangleGeometry(new Rect(x-129,y-239,253,116)));
                Art.Place(dc,Sofa.Asleep,x,y,0,.369);dc.Pop();
            }
            if(age-changed<.44){
                double u=(age-changed)/.44;
                dc.PushOpacity(1-u);
                dc.DrawEllipse(null,Art.P("#FFA760",4),new Point(x-12,y-139),9+22*u,9+22*u);dc.Pop();
            }
        }else Art.Place(dc,laugh?Frames.Laughing:Frames.Watching,seat,Floor-bob-14*Hop(settle),.65*Math.Sin(t*4),.751);
        if(dt<1){
            for(int i=-2;i<=2;i++){
                double u=Scene.Clamp((dt-.055*(i+2))/.74);
                if(u<=0||u>=1)continue;
                double x=205+42*i*u,y=330-Hop(u)*(65+13*(i%3));
                Dot(dc,"#F6A72D",x,y,10);Dot(dc,"#FFECBA",x+2,y-4,9);Dot(dc,"#FFFAE6",x-6,y,6);
            }
        }
        dc.PushTransform(new TranslateTransform(242*(1-settle),0));
        dc.DrawEllipse(shadow,null,new Point(477,Floor),116,13);
        dc.DrawDrawing(set);
        for(int i=0;i<2;i++){
            dc.PushTransform(new RotateTransform(-36+channel*52+i*38,552,277+39*i));
            dc.DrawLine(Art.P("#97523A",4),new Point(552,268+39*i),new Point(552,286+39*i));dc.Pop();
        }
        Broadcast(dc,t);
        if(dozing)Art.Box(dc,"#8C1E2147",null,386,259,139,113,15);
        if(age-changed<.21){
            dc.PushOpacity(1-Ease((age-changed)/.21));
            Art.Box(dc,"#FFF7CE",null,386,259,139,113,15);dc.Pop();
        }
        dc.Pop();
    }
    // Replay the same hit targets used by the desktop window for preview & smoke tests.
    public static void Export(){
        Directory.CreateDirectory("test/duo");
        var scene=new Scene();
        int n=0;
        for(int i=0;i<Actions.Length;i++){
            scene.who=i%2;scene.StartAction(Actions[i],0);
            var pair=scene.duo;
            for(int f=0;f<222;f++){
                scene.age=f/30.0;scene.time=1+scene.age;
                Point? tap=null;
                if(f==65||f==106||f==145){
                    if(i==0)tap=pair.butterfly;
                    else if(i==4)tap=f==145?new Point(471,299):new Point(188,284);
                    else if(i==1)tap=f==106?new Point(188,284):new Point(471,299);
                    else tap=new Point(f==106?384:210,236);
                }
                if(tap.HasValue){
                    if(!pair.Hit(tap.Value,scene.age))throw new Exception("Missed duo tap");
                    pair.Tap(tap.Value,scene.age);
                    if(i==4&&(pair.dozing!=(f==65)))throw new Exception("Sofa toggle");
                }
                if(f==158)pair.Tap(new Point(516,468),scene.age);
                var visual=new DrawingVisual();
                using(var dc=visual.RenderOpen()){
                    dc.DrawRectangle(Art.B("#FAF5ED"),null,new Rect(0,0,600,514));
                    dc.PushTransform(new TranslateTransform(0,12));
                    scene.Paint(dc);
                    if(tap.HasValue)dc.DrawEllipse(null,Art.P("#FF7564",4),tap.Value,31,31);
                    dc.Pop();
                }
                var bmp=new RenderTargetBitmap(600,514,96,96,PixelFormats.Pbgra32);
                bmp.Render(visual);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
                using(var stream=File.Create("test/duo/"+(n++).ToString("000")+".png"))png.Save(stream);
            }
            if(!pair.leaving||scene.age<pair.Duration||scene.who!=i%2||
               (i==4&&pair.channel!=0)||(i==0&&pair.score!=3)||(i==1&&(pair.channel!=2||pair.snack<0)))
                throw new Exception("Pair playback failed");
        }
    }
}
