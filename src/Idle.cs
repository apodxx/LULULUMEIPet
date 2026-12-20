using System;
using System.Windows;
using System.Windows.Media;

// A shuffled rotation per character keeps consecutive breaks varied.
// An automatic nap has a deadline. A nap selected in the menu does not.
sealed class IdleSchedule {
    readonly Random rng;
    readonly string[][] bags={
        new[]{"stretch","whistle","mischief","tilt","sip","wave"},
        new[]{"stretch","makeup","tilt","sip","wave"}
    };
    readonly int[] left=new int[2];
    readonly string[] previous=new string[2];
    double napAt,next,wake;
    public bool Automatic { get; private set; }
    public IdleSchedule(Random random){rng=random;Reset(0);}
    public void Reset(double now){
        Automatic=false;napAt=now+120;next=now+rng.Next(26,45);
        wake=double.PositiveInfinity;
    }
    string Pick(int who){
        string[] bag=bags[who];
        int count=left[who];
        if(count==0)count=bag.Length;
        int i=rng.Next(count);
        if(count==bag.Length && bag[i]==previous[who])i=1+rng.Next(count-1);
        string move=bag[i];bag[i]=bag[count-1];bag[count-1]=move;
        previous[who]=move;left[who]=count-1;
        return move;
    }
    // null = leave the scene alone, empty string = wake up.
    public string Tick(double now,string action,int who){
        if(action=="sleep"&&now>=wake){Reset(now);return "";}
        if(action!="")return null;
        if(now>=napAt){
            Automatic=true;wake=now+rng.Next(45,76);return "sleep";
        }
        if(now<next)return null;
        Automatic=true;next=now+rng.Next(26,45);
        return Pick(who);
    }
    public static void Check(){
        for(int id=0;id<2;id++){
            var plan=new IdleSchedule(new Random(13));
            int n=plan.bags[id].Length;
            var seen=new System.Collections.Generic.HashSet<string>();
            for(int j=0;j<n;j++)seen.Add(plan.Pick(id));
            string last=plan.previous[id];
            for(int j=0;j<n*8;j++){
                string move=plan.Pick(id);
                if(move==last||!seen.Contains(move))throw new Exception("Repeated idle action");
                last=move;
            }
            if(seen.Count!=n||!seen.Contains("stretch")||seen.Contains("makeup")!=(id==1)||
               seen.Contains("whistle")!=(id==0)||seen.Contains("mischief")!=(id==0))
                throw new Exception("Idle rotation");
            if(plan.Tick(25,"",id)!=null||plan.Tick(45,"",id)==null||
               plan.Tick(120,"",id)!="sleep"||plan.Tick(160,"sleep",id)!=null||
               plan.Tick(196,"sleep",id)!=""||plan.Tick(241,"",id)==null)
                throw new Exception("Idle cycle");
            plan.Reset(242);
            if(plan.Automatic||plan.Tick(1000,"sleep",id)!=null)throw new Exception("Manual nap");
        }
    }
}

// Targets and props share the same 600 x 500 coordinate space as Scene.
// The paws are rendered by PlushArm, with props sandwiched between palm and face.
sealed class IdlePose {
    public struct Paw {
        public Point center;
        public bool stretch,grip;
        public double weight,angle,point;
        public Paw(double x,double y,double u,double theta,double finger=0){
            center=new Point(x,y);weight=u;angle=theta;point=finger*S((u-.54)/.46);stretch=grip=false;
        }
    }
    public Paw[] paws=new Paw[2];
    public double amount,dx,dy,tilt,joy,lookX,lookY,blink=1;
    readonly double t;
    readonly string move;
    readonly bool girl;
    double mirror,powder,rouge,tap,check,lick,flourish;
    double tubeAngle,stroke;
    double strength=1;
    static double S(double n){return Scene.Smooth(n);}
    double Hold(double start,double end,double up=.4,double down=.4){
        return S((t-start)/up)*S((end-t)/down);
    }
    public static IdlePose At(string move,double age,bool girl){
        if(move!="stretch"&&!(girl?move=="makeup":move=="whistle"||move=="mischief"))return null;
        return new IdlePose(move,age,girl);
    }
    IdlePose(string action,double age,bool isGirl){
        move=action;t=age;girl=isGirl;
        amount=Hold(0,Playtime.Duration(move),.42,.46);
        switch(move){
            case "stretch":
                double reach=Hold(.16,3.18,.84,.87);
                double sway=Hold(.75,2.57,.61,.72);
                tilt=(girl?8:-3)*reach+(girl?4:-2)*sway;
                dx=(girl?9:-3)*reach;
                dy=7*Hold(0,.61,.21,.36)-8*reach-3*sway+3*Hold(2.7,3.35,.26,.36);
                joy=Hold(.06,3.24,.54,.52);
                paws[0]=new Paw(girl?151:141,girl?228-7*sway:213-4*sway,reach,girl?-1.35:-.92);
                paws[1]=new Paw(girl?473:459,girl?250+2*sway:212-10*sway,Hold(.24,3.25,.89,.82),girl?-1.15:-.98);
                paws[0].stretch=paws[1].stretch=true;
                break;
            case "whistle":
                lookX=2.5;lookY=-2.4;
                tilt=(-5+3*Math.Sin(4*t))*amount;
                dx=(9+5*Math.Cos(4*t))*amount;
                dy=(-4+2*Math.Sin(8*t))*amount;
                break;
            case "makeup":
                mirror=Hold(.02,6.77,.54,.57);
                powder=Hold(1.38,3.58,.48,.44);
                rouge=Hold(3.58,5.72,.62,.61);
                tap=.5+.5*Math.Cos((t-1.97)*Math.PI*4.4);
                check=Hold(.45,1.57,.42,.39)+Hold(5.43,6.68,.36,.56);
                double dab=powder*tap;
                lookX=-2.75;lookY=1.45;
                dx=-5*mirror+3*dab;dy=2*dab;
                tilt=mirror*(3+7*check+3*dab+1.5*Math.Sin(4*t));
                joy=Hold(1.74,3.53,.31,.35);
                paws[0]=new Paw(176+3*Math.Sin(t*3),314+4*Math.Sin(t*4),mirror,-1.55);
                paws[0].grip=true;
                double chin=Hold(.41,1.42,.37,.38)+Hold(5.72,6.64,.32,.44);
                if(chin>Math.Max(powder,rouge))paws[1]=new Paw(362,288,chin,-2.2);
                else if(powder>rouge)paws[1]=new Paw(402-18*tap,279-15*tap,powder,-2.22);
                else if(rouge>0){
                    stroke=S((t-4.22)/.77);
                    tubeAngle=-25-11*rouge-12*(1-stroke);
                    paws[1]=new Paw(352,310,rouge,-2.65);
                    paws[1].grip=true;
                }
                break;
            case "mischief":
                double nose=Hold(.1,4.65,.55,.54);
                check=Hold(1.45,3.23,.53,.48);
                lick=Hold(2.78,4.66,.48,.59);
                double dig=Hold(.62,1.55,.19,.26);
                blink=1-.52*Hold(0,1.93,.48,.28);
                lookX=2.6;lookY=2*check;
                tilt=-3*nose+7*check+2*lick;
                joy=Hold(3.03,4.62,.32,.38);
                dx=2*Math.Sin(t*17)*dig;dy=4*check+2*Math.Sin(11*t)*lick;
                paws[1]=new Paw(363+45*check-20*lick+3*Math.Sin(16*t)*dig,
                    261+14*check+42*lick+3*Math.Cos(16*t)*dig,nose,-2.15+.49*check-.08*lick,1);
                flourish=Hold(1.59,3.26,.28,.11);
                break;
        }
    }
    public IdlePose Relax(double u){
        var p=new IdlePose(move,t,girl);
        p.strength=u;p.amount*=u;p.dx*=u;p.dy*=u;p.tilt*=u;p.joy*=u;p.blink=1-(1-p.blink)*u;
        for(int i=0;i<2;i++){p.paws[i].weight*=u;p.paws[i].point*=u;}
        return p;
    }
    // Follow the actual head transform, including breathing. Keep the back of
    // the hand below the smile while the lipstick tip traces its shallow arc.
    public void AimLipstick(double x,double y,double headAngle){
        if(rouge<=0)return;
        double u=stroke*2-1;
        double a=headAngle*Math.PI/180,theta=tubeAngle*Math.PI/180;
        double px=2+14*u,py=-2-6*u*u;
        Point lip=new Point(300+x+px*Math.Cos(a)-py*Math.Sin(a),
                            254+y+px*Math.Sin(a)+py*Math.Cos(a));
        paws[1].center=lip+new Vector(5*Math.Cos(theta)-87*Math.Sin(theta),
                                      5*Math.Sin(theta)+87*Math.Cos(theta));
    }
    static void Oval(DrawingContext dc,Brush b,double x,double y,double rx,double ry){
        dc.DrawEllipse(b,null,new Point(x,y),rx,ry);
    }
    static void Glint(DrawingContext dc,double x,double y,double k){
        if(k<=.01)return;
        Art.Place(dc,spark,x,y,0,k);
    }
    static readonly DrawingGroup spark=Art.Group(d=>d.DrawGeometry(Art.B("#ffcc4e"),Art.P("#fffdf0",2.6),
        Geometry.Parse("M0 -18 Q3 -2 14 0 Q3 2 0 18 Q-3 2 -14 0 Q-3 -2 0 -18Z")));
    static readonly DrawingGroup smile=Art.Group(d=>{
        var g=Geometry.Parse("M-19 -4 Q-3 13 18 -5");
        d.DrawGeometry(null,Art.P("#70441909",6),g);
        d.DrawGeometry(null,Art.P("#8f3916",3.8),g);
        var tongue=Geometry.Parse("M-8 2 Q4 4 12 -2 C22 21 -6 24 -8 2Z");
        d.DrawGeometry(Art.Rad("#ffb498","#fa8576","#d04d49",.4,.3,.72,.8),Art.P("#bf4d31",1.6),tongue);
    });
    public void Expression(DrawingContext dc,Portrait portrait){
        double mouth=move=="stretch"&&!girl?Hold(.31,2.89,.53,.57):
                     move=="whistle"?amount:move=="mischief"?lick:0;
        if(mouth>0){
            dc.PushOpacity(S(mouth*3)*strength);portrait.CoverMouth(dc);dc.Pop();
            double k=mouth*strength;
            if(move=="stretch"){
                dc.PushTransform(new TranslateTransform(300,244));
                dc.PushTransform(new ScaleTransform(.5+.5*k,k));
                Oval(dc,Art.Glow("#9c944008"),0,0,22,26);
                Oval(dc,Art.Rad("#47160d","#742609","#ae4915",.41,.25,.73,.77),0,0,13,19);
                Oval(dc,Art.Rad("#ffb098","#ff806c","#c2422d",.42,.25,.8,.85),0,9,9.5,8.8);
                dc.Pop();dc.Pop();
            }else if(move=="whistle"){
                double x=300+24*k,y=243+2*Math.Sin(t*8);
                double r=k*(11+1.9*Math.Sin(t*10));
                Oval(dc,Art.Glow("#94512109"),x,y+3,r*1.7,r*1.5);
                Oval(dc,Art.Rad("#ffc038","#f99c12","#df7106",.42,.33,.69,.76),x,y,r,r);
                Oval(dc,Art.B("#87330b"),x+3*k,y,r*.43,r*.51);
                Oval(dc,Art.B("#ffa219"),x+6*k,y,r*.30,r*.28);
            }else Art.Place(dc,smile,300,247,0,k);
        }
        if(move=="makeup"){
            dc.PushOpacity(Hold(1.9,6.67,.85,.6)*strength);
            foreach(int side in new[]{-1,1})Oval(dc,Art.Glow("#bdf96d60"),300+side*86,222,49,25);
            dc.Pop();
            dc.PushOpacity(Hold(4.21,6.65,.15,.48)*strength);
            dc.PushClip(new RectangleGeometry(new Rect(274,230,15+35*stroke,40)));
            dc.DrawGeometry(null,Art.P("#d94157",5.5),Geometry.Parse("M283 245 Q300 262 319 244"));
            dc.Pop();dc.Pop();
        }
        if(move=="mischief"){
            dc.PushOpacity(Hold(.52,1.73,.21,.19)*strength);
            Oval(dc,Art.Glow("#c4592404"),334,222,21,18);dc.Pop();
        }
    }

    // The back of the mirror faces the viewer. Its handle is centred on the grip.
    static readonly DrawingGroup mirrorArt=Art.Group(d=>{
        d.DrawRoundedRectangle(Art.Rad("#ffcdd2","#f6a0aa","#d3697d",.32,.22,.72,.81),null,new Rect(-10,-57,20,78),9,9);
        Oval(d,Art.Rad("#ffcfce","#f8a1b3","#cc627a",.27,.23,.8,.83),0,-87,48,55);
        Oval(d,Art.Rad("#ffd5d7","#f7abba","#e7899c",.33,.2,.7,.84),-4,-88,42,51);
        for(int j=0;j<6;j++){
            double a=j*Math.PI/3;
            Oval(d,Art.Rad("#fffff6","#fff0da","#edae9c",.34,.3,.72,.78),-6+14*Math.Sin(a),-89+15*Math.Cos(a),9,10);
        }
        Oval(d,Art.Rad("#ffe879","#ffbc30","#df7315",.31,.24,.68,.82),-6,-89,10,10);
    });
    static readonly DrawingGroup puffArt=Art.Group(d=>{
        Oval(d,Art.Glow("#7b823510"),0,5,50,48);
        Oval(d,Art.Rad("#fffdef","#ffeccc","#e5ac89",.38,.24,.66,.8),0,0,39,37);
        var bow=Geometry.Parse("M0 0 Q-20 -20 -18 -7 L-18 7 Q-17 14 0 3 Q20 15 18 6 L18 -8 Q17 -18 0 0");
        d.DrawGeometry(Art.Rad("#ffcbca","#fc99ac","#e26b8e",.34,.31,.78,.72),Art.P("#d87b86",1.5),bow);
        Oval(d,Art.Rad("#ffdae0","#ff9caf","#d05a76",.34,.22,.8,.75),0,0,6,7);
    });
    static readonly DrawingGroup lipstick=Art.Group(d=>{
        var gold=Art.Rad("#fff5be","#ffc352","#c67229",.3,.45,.68,.98);
        d.DrawGeometry(Art.Rad("#ff8388","#f94962","#b51542",.31,.35,.7,.81),null,
            Geometry.Parse("M-10 -50 L-10 -79 Q-9 -91 3 -81 L10 -74 V-50Z"));
        d.DrawRoundedRectangle(gold,null,new Rect(-13,-61,26,26),3,3);
        d.DrawRoundedRectangle(Art.Rad("#ffced4","#f893aa","#cf5671",.26,.37,.8,.86),null,new Rect(-16,-38,32,55),5,5);
        d.DrawRoundedRectangle(gold,null,new Rect(-16,-39,32,6),2,2);
        Art.Box(d,"#bafffff2",null,-9,-59,4,18,2);
    });
    static readonly DrawingGroup note=Art.Group(d=>{
        var mint=Art.Rad("#65e1bc","#22b199","#107773",.33,.32,.76,.85);
        var g=Geometry.Parse("M-1 6 V-21 Q21 -18 17 -5 Q13 -10 6 -10 V9 C6 19 -14 21 -14 12 Q-14 4 -1 6Z");
        d.DrawGeometry(mint,Art.P("#fffaf0",2),g);
    });
    static void Rays(DrawingContext dc,double x,double y,double u,bool pink){
        if(u<=.01)return;
        for(int j=0;j<3;j++){
            double a=(j-1)*.6;
            Point p=new Point(x,y);Vector v=new Vector(Math.Cos(a),Math.Sin(a));
            dc.DrawLine(Art.P("#fffbf1",10*u),p+v*8,p+v*(9+14*u));
            dc.DrawLine(Art.P(pink?"#fb899b":"#ffa323",6*u),p+v*8,p+v*(9+14*u));
        }
    }
    public void Foreground(DrawingContext dc,PlushArm[] arms,double lean){
        dc.PushOpacity(strength);
        Point l=paws[0].center,r=paws[1].center;
        if(move=="makeup"){
            double k=S(mirror/.52);
            Point hand=arms[0].Grip;
            Art.Place(dc,mirrorArt,hand.X+lean,hand.Y,-8+4*Math.Sin(t*3),k);
            if(powder>.24){
                Art.Place(dc,puffArt,r.X-26*powder,r.Y-34*powder+54*(1-powder),-16+5*tap,S((powder-.24)/.76));
                Rays(dc,r.X+37,r.Y-33,S((tap-.4)/.55)*powder,true);
            }
            if(rouge>0){
                Point grip=arms[1].Grip;
                double theta=tubeAngle*Math.PI/180;
                Art.Place(dc,lipstick,grip.X+lean+7*Math.Sin(theta),grip.Y-7*Math.Cos(theta),tubeAngle,S(rouge/.5));
            }
            Glint(dc,116,149,check*(.83+.23*Math.Sin(t*7)));
            Glint(dc,454,170,check*.76);
        }
        dc.Pop();
        for(int i=0;i<2;i++){
            if(paws[i].weight>0&&!paws[i].stretch)
                arms[i].DrawGreeting(dc,lean,paws[i].weight,paws[i].grip?30:move=="mischief"?73:52);
        }
        dc.PushOpacity(strength);
        if(move=="mischief"){
            if(flourish>0){
                double a=paws[1].angle;
                Oval(dc,Art.Rad("#ddec77","#94b837","#5d7910",.32,.21,.76,.82),
                    r.X+54*Math.Cos(a),r.Y+54*Math.Sin(a),8*flourish,7.7*flourish);
                Rays(dc,431,209,Hold(1.96,2.7,.15,.31),false);
            }
        }else if(move=="stretch"){
            double u=Hold(.83,2.48,.31,.43)*(.82+.18*Math.Sin(12*t));
            Rays(dc,r.X+44,r.Y-21,u,girl);
            dc.PushTransform(new MatrixTransform(-1,0,0,1,600,0));
            Rays(dc,600-l.X+46,l.Y-20,u,girl);dc.Pop();
        }else if(move=="whistle"){
            for(int j=0;j<6;j++){
                double u=(t-.38-.45*j)/1.33;
                if(u<=.035||u>=.965)continue;
                Art.Place(dc,note,366+178*u,238-132*u+10*Math.Sin(9*u+j),14+13*Math.Sin(u*5+j),
                    Math.Sin(u*Math.PI)*1.27);
            }
        }
        dc.Pop();
    }
}
