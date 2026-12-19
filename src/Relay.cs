using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Full-body frames are anchored at the floor between the feet. Every pose
// has its own outline. Scale is uniform, even during takeoff and landing.
sealed class Relay {
    public const double Duration=5.6;
    const double Floor=459;
    enum Pose { Stand, Step, Stride, Invite, Close, Hop, Turn, Bye, Enter, Pass, Opposite, Gather, Left, Right, Ready, Count }
    readonly DrawingGroup[,] poses=new DrawingGroup[2,(int)Pose.Count];
    readonly DrawingGroup hug,bump;
    static DrawingGroup Frame(BitmapSource sheet,int x,int y,int right,int bottom,
                              int pivot,int sole,double scale){
        var cut=Portrait.Sprite(sheet,x,y,right-x,bottom-y);
        var frame=new DrawingGroup();
        RenderOptions.SetBitmapScalingMode(frame,BitmapScalingMode.HighQuality);
        using(var d=frame.Open()){
            d.DrawImage(cut,new Rect((x-pivot)*scale,(y-sole)*scale,
                                     cut.PixelWidth*scale,cut.PixelHeight*scale));
        }
        frame.Freeze();
        return frame;
    }
    public Relay(){
        var a=Portrait.Load("relay-lulu.png");
        var b=Portrait.Load("relay-lulu-more.png");
        var right=Portrait.Load("relay-right.png");
        var stride=Portrait.Load("relay-stride.png");
        var toward=Portrait.Load("relay-toward.png");
        var g=Portrait.Load("relay-turn.png");
        var h=Portrait.Load("relay-steps.png");
        var pair=Portrait.Load("relay-pair.png");
        poses[0,(int)Pose.Stand]=Frame(a,12,5,480,759,250,736,.539);
        poses[0,(int)Pose.Step]=Frame(a,490,6,980,764,740,745,.539);
        poses[0,(int)Pose.Stride]=Frame(b,34,27,507,762,267,741,.55);
        poses[0,(int)Pose.Enter]=Frame(right,21,6,563,876,295,860,.457);
        // Register each contact and passing frame on the same head axis.
        poses[0,(int)Pose.Pass]=Frame(stride,88,5,548,878,296,862,.456);
        poses[0,(int)Pose.Opposite]=Frame(stride,615,6,1126,879,875,861,.456);
        poses[0,(int)Pose.Gather]=Frame(stride,1230,5,1688,877,1437,862,.456);
        poses[0,(int)Pose.Left]=Frame(toward,79,0,584,878,320,855,.459);
        poses[0,(int)Pose.Right]=Frame(toward,626,0,1124,878,886,855,.459);
        poses[0,(int)Pose.Ready]=Frame(toward,1225,0,1682,878,1451,855,.459);
        poses[0,(int)Pose.Invite]=Frame(right,1236,6,1755,875,1435,860,.457);
        poses[0,(int)Pose.Close]=Frame(b,561,33,1026,758,768,742,.55);
        poses[0,(int)Pose.Hop]=Frame(b,1032,7,1517,684,1274,671,.54);
        poses[0,(int)Pose.Turn]=Frame(b,1519,42,1984,761,1797,742,.556);
        poses[0,(int)Pose.Bye]=Frame(a,1495,8,1983,753,1725,734,.539);
        poses[1,(int)Pose.Stand]=Frame(g,315,80,620,588,468,572,.797);
        poses[1,(int)Pose.Step]=Frame(h,14,679,303,1193,160,1174,.782);
        poses[1,(int)Pose.Stride]=Frame(h,317,677,616,1194,469,1177,.782);
        poses[1,(int)Pose.Invite]=Frame(g,936,80,1237,590,1096,572,.797);
        poses[1,(int)Pose.Close]=Frame(h,961,676,1246,1193,1113,1179,.783);
        poses[1,(int)Pose.Hop]=Frame(g,316,683,616,1169,468,1150,.785);
        poses[1,(int)Pose.Turn]=Frame(g,927,705,1249,1207,1044,1188,.796);
        poses[1,(int)Pose.Bye]=Frame(h,633,678,949,1193,788,1178,.782);
        // Use the joint poses at contact to preserve the overlapping arms,
        // the two cheeks touching and the small tail between the shorts.
        hug=Frame(pair,97,39,826,811,461,790,.536);
        bump=Frame(pair,883,70,1804,805,1346,782,.548);
    }
    static double S(double t,double a,double b){return Scene.Smooth((t-a)/(b-a));}
    static double Arc(double t,double a,double b){
        double u=Scene.Clamp((t-a)/(b-a));
        return 4*u*(1-u);
    }
    static readonly Brush shade=Art.Glow("#734a2813");
    static void Shadow(DrawingContext dc,double x,double scale,double lift){
        dc.DrawEllipse(shade,null,new Point(x,Floor+1),110*scale*(1-lift/145),15*scale);
    }
    void Doll(DrawingContext dc,int id,Pose pose,double gap,double lift,
              double angle,double size=1,bool mirror=false,double near=0){
        if(size<.01)return;
        double x=300+(id==0?-gap:gap);
        Shadow(dc,x,size*(1-near),lift);
        dc.PushTransform(new TranslateTransform(x,Floor-lift+near*21));
        dc.PushTransform(new RotateTransform(angle));
        dc.PushTransform(new ScaleTransform(mirror?-size:size,size));
        dc.DrawDrawing(poses[id,(int)pose]);
        dc.Pop();dc.Pop();dc.Pop();
    }
    // Never reset the gaze to the camera between two rightward strides.
    // Alternate planted feet and passing poses, easing out on the last step.
    void Approach(DrawingContext dc,double t){
        double u=Scene.Clamp((t-.32)/.81);
        if(u<=0)return;
        double scale=.69+.31*S(u,0,.70);
        double gap=128+66*(1-u)*(1-u);
        double beat=u*3;
        double bob=Math.Sin(beat*Math.PI);
        double lift=bob*bob*(11-7*u);
        Pose step=u<.16?Pose.Enter:u<.31?Pose.Pass:u<.47?Pose.Opposite:
                  u<.62?Pose.Pass:u<.75?Pose.Enter:u<.82?Pose.Pass:
                  u<.94?Pose.Gather:Pose.Invite;
        dc.PushOpacity(S(u,0,.22));
        Doll(dc,0,step,gap,lift,1.8*bob*(1-u),scale);
        dc.Pop();
    }
    // The worker advances towards the camera in two small steps. Keep the
    // paws raised for the handoff to the live desk rig.
    void TakeSeat(DrawingContext dc,double remaining){
        double stride=Scene.Clamp((1.36-remaining)/.79);
        double gap=128*(1-Scene.Smooth(stride));
        double rock=Math.Sin(stride*2*Math.PI);
        double near=1-S(remaining,.30,1.22);
        Pose pose=remaining>1.58?Pose.Stand:remaining>1.39?Pose.Bye:
                  stride<.09?Pose.Stand:stride<.41?Pose.Left:
                  stride<.54?Pose.Stand:stride<.85?Pose.Right:Pose.Ready;
        double tilt=pose==Pose.Bye?2.4*Math.Sin((1.58-remaining)*Math.PI/.19):2.6*rock;
        Doll(dc,0,pose,gap,8*rock*rock,tilt,1+.225*near,false,near);
    }
    void Walk(DrawingContext dc,int id,bool visitor,double t,bool leaving){
        double side=id==0?-1:1;
        if(visitor){
            if(!leaving&&id==0){Approach(dc,t);return;}
            double u=Scene.Clamp((t-.37)/.76);
            if(u<=0)return;
            double scale=.58+.42*S(u,0,.56);
            dc.PushOpacity(S(u,0,.23));
            double gap=222-94*S(u,0,1);
            gap=Math.Min(gap,290-133*scale);
            double phase=u*3;
            double lift=Math.Abs(Math.Sin(phase*Math.PI))*(19-10*u);
            Pose step=((int)phase%2==0)?Pose.Step:Pose.Stride;
            if(leaving&&u>.84)step=Pose.Bye;
            if(!leaving&&u>.94)step=Pose.Invite;
            bool flip=leaving&&id==1&&step!=Pose.Bye;
            double wave=step==Pose.Bye?3.4*Math.Sin((t-1.13)*19):0;
            Doll(dc,id,step,gap,lift,side*(3*Math.Sin(phase*Math.PI)+wave),scale,flip);
            dc.Pop();
        }else{
            double near=1-S(t,.365,.84);
            double progress=S(t,.365,.92);
            double lift=Arc(t,.36,.69)*17+Arc(t,.69,.92)*8;
            Pose pose=t<.9?Pose.Stand:Pose.Invite;
            if(leaving&&t>.82)pose=Pose.Bye;
            if(t>.48&&t<.69)pose=Pose.Hop;
            if(id==0&&t<.48)pose=Pose.Ready;
            Doll(dc,id,pose,128*progress,lift,side*3.4*(Arc(t,.37,.66)-Arc(t,.66,.91)),
                 1+.225*near,false,near);
        }
    }
    void Together(DrawingContext dc,double t,Pet[] pets){
        if(t>=1.39&&t<2.33){
            double rock=Math.Sin((t-1.39)*7)*Arc(t,1.39,2.33);
            Shadow(dc,220,1,0);Shadow(dc,380,1,0);
            Art.Place(dc,hug,300,Floor,1.65*rock,1+.022*Arc(t,1.39,1.72));
        }else if(t>=3.25&&t<3.5){
            double bounce=Arc(t,3.25,3.5);
            Shadow(dc,216,1,0);Shadow(dc,384,1,0);
            Art.Place(dc,bump,300,Floor,0,1-.018*bounce);
        }else for(int id=0;id<2;id++){
            double side=id==0?-1:1;
            if(t<1.39||t>=2.33&&t<2.62){
                double f=t<1.39?S(t,1.13,1.39):1-S(t,2.33,2.62);
                Pose pose=f<.53?Pose.Invite:Pose.Close;
                Doll(dc,id,pose,128-42*f,6*4*f*(1-f),-side*3*f);
            }else if(t<3.02){
                double f=S(t,2.62,3.02);
                double jump=Arc(t,2.62,3.02);
                Pose pose=f<.06?Pose.Invite:f<.20?Pose.Stand:f<.86?Pose.Hop:Pose.Turn;
                Doll(dc,id,pose,128-4*f,43*jump,side*(f-.5)*jump*8);
            }else if(t<3.25){
                double f=S(t,3.05,3.25);
                Doll(dc,id,Pose.Turn,124-33*f,0,side*.6*(1-f));
            }else{
                double f=S(t,3.5,3.89);
                double jump=Arc(t,3.5,3.9);
                Pose pose=f<.55?Pose.Turn:f<.86?Pose.Hop:Pose.Stand;
                Doll(dc,id,pose,91+37*f+9*jump,29*jump,side*1.5*jump);
            }
        }
        if(t>1.39&&t<2.33){
            double f=(t-1.39)/.94;
            double size=(S(f,0,.19)-S(f,.76,1))*(.86+.18*Arc(f,.10,.34));
            Art.Place(dc,pets[0].love,299+6*Math.Sin(f*6),108-72*f,-10+17*f,size);
        }
        if(t>3.23&&t<3.73){
            double f=(t-3.23)/.5;
            double size=Arc(f,0,1);
            for(int i=-1;i<=1;i++){
                double x=300+i*(12+48*f),y=314-(i==0?115:69)*f;
                Art.Place(dc,spark,x,y,30*i*f,size*(i==0?1:.55));
            }
        }
    }
    static readonly DrawingGroup spark=Art.Group(dc=>{
        dc.DrawGeometry(Art.Rad("#ffffed","#ffea58","#ffae2b",.4,.35,.8,.8),Art.P("#fff6d7",2),
            Geometry.Parse("M0 -25 Q3 -3 18 0 Q3 3 0 25 Q-3 3 -18 0 Q-3 -3 0 -25 Z"));
    });
    // Keep the two outlines of the hat, face and ears mutually exclusive.
    // Under the chin the arms and torso can continue to change independently.
    static Brush SeatMask(int worker,bool showHead,double torso){
        double chin=worker==0?261:288;
        return new LinearGradientBrush(showHead?Colors.White:Colors.Transparent,
                   Color.FromArgb((byte)(255*torso),255,255,255),
                   new Point(300,chin-8),new Point(300,chin+13)){
                   MappingMode=BrushMappingMode.Absolute};
    }
    public void Draw(DrawingContext dc,int from,double t,Pet[] pets,Action<DrawingContext,int,double> seat){
        if(t<1.13||t>=3.9){
            bool leaving=t>=3.9;
            double remaining=Duration-t;
            double clock=leaving?remaining*1.30/(Duration-3.9):t;
            int worker=leaving?1-from:from;
            bool luluSits=leaving&&worker==0;
            double edge=luluSits?remaining:clock;
            double live=1-S(edge,.235,.365);
            if(live<1){
                if(live>0)dc.PushOpacityMask(SeatMask(worker,live<.5,1-S(live,.5,1)));
                if(luluSits)TakeSeat(dc,remaining);
                else Walk(dc,worker,false,clock,leaving);
                if(live>0)dc.Pop();
            }
            Walk(dc,1-worker,true,clock,leaving);
            double drop=S(edge,.37,.72);
            if(drop<1&&live<1){
                Pet pet=pets[worker];
                dc.PushOpacity(1-S(drop,.08,.98));
                dc.PushTransform(new ScaleTransform(1-.26*drop,1-.26*drop,300,491));
                dc.DrawDrawing(pet.desk);
                Art.Place(dc,pet.mouse,Pet.Board.Right+40,362,189,.92);
                dc.Pop();dc.Pop();
            }
            if(live>0){
                if(live<1)dc.PushOpacityMask(SeatMask(worker,live>=.5,live));
                seat(dc,worker,S(edge,.025,.26));
                if(live<1)dc.Pop();
            }
        }else Together(dc,t,pets);
    }
}
