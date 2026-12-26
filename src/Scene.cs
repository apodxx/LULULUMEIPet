using System;
using System.Windows;
using System.Windows.Media;

class Scene {
    public Pet[] pets={new Pet(false),new Pet(true)};
    readonly PlushArm[] arms={new PlushArm(true),new PlushArm(false)};
    public int who,key,hand;
    public readonly KeyLights lights=new KeyLights();
    public void ClearKeys(){
        lights.Reset();
        for(int i=0;i<2;i++){started[i]=-5;strikes[i]=32;previousPose[i]=new Vector();}
    }
    public readonly Playtime play=new Playtime();
    public Duo duo;
    public MusicMotion motion=new MusicMotion();
    public string action="";
    double wakeStart=-1,restAtWake;
    IdlePose release;
    double releasedAt;
    public void StartAction(string next,double now){
        duo=Duo.Create(next);
        if(duo!=null)PrepareRelay();
        release=next==""?IdlePose.At(action,age,who==1):null;
        releasedAt=now;
        if(action=="sleep"&&next!="sleep"){
            wakeStart=now;
            restAtWake=Smooth(age/.6);
        }
        if(next=="listen")motion=new MusicMotion();
        if(next=="bubbles")play.Reset();
        action=next;
        age=0;
    }
    public bool Waking {get{return time-wakeStart<.28;}}
    public double age,time,mouseX,mouseY,lookX,lookY,rubX,rubY,squeeze,enter=1,followMouse;
    public bool click;
    public static double Clamp(double n){return Math.Max(0,Math.Min(1,n));}
    public static double Smooth(double t){t=Clamp(t);return t*t*(3-2*t);}
    static double Arc(double t,double a,double b){return Smooth(t/a)*Smooth((1-t)/b);}
    // Uneven beats: a little anticipation, two sweeps, then a soft settle.
    static double Sweep(double t){
        return .64*Smooth((t-.22)/.25)-1.54*Smooth((t-.47)/.27)
            +1.70*Smooth((t-.74)/.31)-1.39*Smooth((t-1.05)/.28)
            +.98*Smooth((t-1.33)/.24)-.39*Smooth((t-1.57)/.25);
    }
    public readonly int[] strikes={32,32};
    public readonly double[] started={-5,-5};
    readonly Vector[] previousPose=new Vector[2];
    Vector KeyPose(int i,double now,out double press){
        double t=Clamp((now-started[i])/.327);
        double reach=Arc(t,.37,.55);
        double lift=Arc(t/.45,.5,.56)+.66*Arc((t-.52)/.48,.39,.6);
        press=Arc((t-.22)/.46,.37,.5);
        Point pt=KeyLayout.at[strikes[i]].center;
        double direction=i==0?-1:1;
        // Offset the palm so the curved fingertips land on the key.
        double target=strikes[i]==32?(i==0?64:14):(pt.X-300)*direction;
        double inward=1-Smooth((target-5)/140);
        double x=Math.Max(-8,Math.Min(183,target+14*inward))-98;
        double y=pt.Y-374;
        return previousPose[i]*(1-Smooth(t/.37))+new Vector(x*reach,y*reach-lift*15+press*4);
    }
    public void Strike(int index,double now,bool flash=true){
        if(flash)lights.Flash(index,now);
        key=index;hand=KeyLayout.at[key].center.X<283?0:1;
        if(key==32)hand=started[0]<started[1]?0:1;
        // A fast repeat begins at the current position, even mid-return.
        double pressure;
        previousPose[hand]=KeyPose(hand,now,out pressure);
        started[hand]=now;strikes[hand]=key;
    }
    Relay stage;
    public void PrepareRelay(){if(stage==null)stage=new Relay();}
    public double exchange=-1;
    public void Paint(DrawingContext dc){
        if(duo!=null&&exchange<0){
            dc.PushClip(new RectangleGeometry(new Rect(0,-12,600,514)));
            duo.Draw(dc,this,stage,PaintSingle);
            dc.Pop();return;
        }
        if(exchange<0){PaintSingle(dc,who);return;}
        PrepareRelay();
        dc.PushClip(new RectangleGeometry(new Rect(0,-12,600,514)));
        stage.Draw(dc,who,exchange,pets,PaintSingle);
        dc.Pop();
    }
    void PaintSingle(DrawingContext dc,int current,double rise=0){
        Pet pet=pets[current];bool girl=current==1;
        if(exchange<0&&duo==null&&play.Draw(dc,this,current))return;
        double breath=Math.Sin(time*2.54),bounce=1-Smooth(enter);
        bool sleeping=action=="sleep";
        double wave=action=="wave"?Arc(age/2,.235,.235):0;
        double sway=wave*Sweep(age);
        double wristWave=wave*Sweep(age-.065);
        double nodWave=wave*Sweep(age-.14);
        double rest=sleeping?Smooth(age/.6):restAtWake*(1-Smooth((time-wakeStart)/.28));
        double nod=action=="tilt"?Math.Sin(age*2.5)*Arc(age/2.5,.16,.2):0;
        double[] press={0,0},tx={0,0},ty={0,0};
        double hit=0;
        for(int i=0;i<2;i++){
            Vector pose=KeyPose(i,time,out press[i]);
            hit=Math.Max(hit,press[i]);
            tx[i]=pose.X;
            ty[i]=pose.Y;
            // Meet the standing paws before lowering them onto the keycaps.
            if(rise>0){
                double reach=Smooth(rise+(i==0?.08:-.08)*Math.Sin(rise*Math.PI));
                tx[i]+=(girl?-45:-21)*reach;
                ty[i]-=(girl?21:38)*reach+7*Math.Sin(reach*Math.PI);
            }
        }
        double reachMouse=Smooth(followMouse)*(1-Math.Max(wave,rest))*(1-Arc((time-started[1])/.36,.28,.3));
        // Shift the torso and both shoulders together. The mouse stays in desk
        // coordinates, so the paw only needs to travel the remaining distance.
        double lean=31*reachMouse;
        double forward=Clamp(Math.Max(ty[0],ty[1])/85);
        double dx=8*rubX-10*wave+2.4*nodWave+lean;
        double dy=breath*2.3+rubY*6+hit*2+forward*10+rest*32+bounce*55-3*wave+2*nodWave;
        double tilt=3*reachMouse-3.6*wave+2*nodWave+rubX*12+nod*8+rest*6;
        var idle=IdlePose.At(action,age,girl);
        if(release!=null){
            if(exchange>=0||time-releasedAt>=.20||action!="")release=null;
            else idle=release.Relax(1-Smooth((time-releasedAt)/.20));
        }
        double gazeX=lookX,gazeY=lookY;
        if(idle!=null){
            dx+=idle.dx;dy+=idle.dy;tilt+=idle.tilt;
            gazeX+=(idle.lookX-gazeX)*idle.amount;gazeY+=(idle.lookY-gazeY)*idle.amount;
            idle.AimLipstick(dx,dy,tilt+2*squeeze+.75*gazeX);
        }

        bool stretching=idle!=null&&idle.paws[0].stretch;
        dc.PushClip(new RectangleGeometry(new Rect(0,0,600,360)));
        dc.PushTransform(new TranslateTransform(lean,bounce*40+forward*10));
        if(girl&&stretching){
            // Mask the sewn-in sleeves as the separate cuffs rotate up.
            double a=Smooth(idle.paws[0].weight/.6),b=Smooth(idle.paws[1].weight/.6);
            double l=148+49*a,r=452-49*b;
            var outline=new StreamGeometry();
            using(var path=outline.Open()){
                path.BeginFigure(new Point(l,235),true,true);
                path.PolyLineTo(new[]{new Point(r,235),new Point(r,324),new Point(r+21,360),
                    new Point(l-21,360),new Point(l,324)},false,false);
            }
            dc.PushClip(outline);
        }
        dc.DrawDrawing(pet.body);
        if(girl&&stretching)dc.Pop();
        dc.Pop();dc.Pop();
        dc.DrawDrawing(pet.desk);
        lights.DrawCaps(dc,time);
        Point mouse=new Point(Pet.Board.Right+40+mouseX*4,362+mouseY*4);
        Art.Place(dc,pet.mouse,mouse.X,mouse.Y,189,click?.88:.92);

        double left=0,right=wave;
        dc.PushTransform(new TranslateTransform(lean,0));
        for(int i=0;i<2;i++){
            arms[i].Draw(dc,girl,tx[i]+(i==0?lean*.22:0),ty[i],press[i]+(click&&i==1?reachMouse:0),i==0?0:reachMouse,
                new Point(mouse.X-lean,mouse.Y+(click?3:0)),
                i==0?left:right,sway,wristWave,breath*.65,rest,idle==null?new IdlePose.Paw():idle.paws[i]);
        }
        if(girl){
            // The raised forearm passes in front of the right cuff.
            dc.PushTransform(new TranslateTransform(0,forward*10));
            for(int i=0;i<2;i++){
                if(i==0)dc.PushTransform(new MatrixTransform(-1,0,0,1,600,0));
                double u=stretching?idle.paws[i].weight:0;
                dc.PushOpacity(i==1?1-Smooth((right-.13)/.35):1);
                double cuff=Smooth(u/.22);
                dc.PushOpacity(1-cuff);
                dc.DrawDrawing(pet.portrait.sleeve);
                dc.Pop();
                if(cuff>0){
                    dc.PushOpacity(cuff);
                    Art.Place(dc,pet.portrait.puffSleeve,401+4*u,298-6*u,-125*u,1-.14*u);
                    dc.Pop();
                }
                dc.Pop();
                if(i==0)dc.Pop();
            }
            dc.Pop();
        }
        dc.Pop();
        dc.DrawEllipse(Art.Glow("#788e4b07"),null,new Point(300+dx,284+dy),103,28);
        dc.PushTransform(new TranslateTransform(dx,dy));
        dc.PushTransform(new RotateTransform(tilt,300,254));
        dc.PushTransform(new RotateTransform(2*squeeze+.75*gazeX,300,220));
        double head=1-(girl?.038:.17)*rise;
        dc.PushTransform(new ScaleTransform(head,head,300,girl?58:78));
        double blink=Smooth(Math.Abs((time%(girl?3.77:4.35))-.18)/.113);
        if(exchange>=0)blink*=1-Arc((Math.Min(exchange,Relay.Duration-exchange)-.035)/.19,.46,.47);
        double joy=Math.Max(squeeze,.28*wave);
        if(idle!=null){joy=Math.Max(joy,idle.joy);blink=Math.Min(blink,idle.blink);}
        pet.portrait.Draw(dc,girl,blink,joy,rest,gazeX,gazeY,3*hit+4*sway+2*breath+4*rubX,idle==null?0:idle.amount);
        if(idle!=null)idle.Expression(dc,pet.portrait);
        dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        if(right>0)arms[1].DrawGreeting(dc,lean,right);
        if(idle!=null)idle.Foreground(dc,arms,lean);
        lights.DrawBadge(dc,time,girl);
        if(sleeping)for(int i=0;i<3;i++){
            double u=((age*.5+i/3.0)%1);
            dc.PushOpacity(rest*Math.Sin(u*Math.PI));Art.Text(dc,"z",pet.dark,30+23*u,456+u*62,202-u*141);dc.Pop();
        }
    }
}
