using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Full-body frames are anchored at the floor between the feet. Every pose
// has its own outline. Scale is uniform, even during takeoff and landing.
sealed class Relay {
    public const double Meet=1.4, Goodbye=4.7, Duration=6.4;
    const double Floor=459;
    enum Pose { Stand, Step, Stride, Invite, Center, Pivot, Turn, Bye, Enter, Pass, Opposite, Gather, Left, Right, Ready, Count }
    readonly DrawingGroup[,] poses=new DrawingGroup[2,(int)Pose.Count];
    readonly DrawingGroup hug;
    public DrawingGroup Hug {get{return hug;}}
    public void Partners(DrawingContext dc,double gap,double lift,bool close,bool returning){
        for(int i=0;i<2;i++)Doll(dc,i,returning?Pose.Center:Pose.Invite,gap,lift,(i==0?1:-1)*(close?2:0));
    }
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
        var mei=Portrait.Load("relay-mei.png");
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
        poses[0,(int)Pose.Bye]=Frame(a,1495,8,1983,753,1725,734,.539);
        poses[1,(int)Pose.Left]=Frame(mei,73,6,616,835,342,811,.495);
        poses[1,(int)Pose.Right]=Frame(mei,1205,6,1736,835,1471,811,.495);
        poses[1,(int)Pose.Ready]=Frame(mei,640,6,1170,835,905,811,.495);
        poses[1,(int)Pose.Stand]=poses[1,(int)Pose.Ready];
        poses[1,(int)Pose.Step]=Frame(h,14,679,303,1193,160,1174,.782);
        poses[1,(int)Pose.Stride]=Frame(h,317,677,616,1194,469,1177,.782);
        poses[1,(int)Pose.Bye]=Frame(h,633,678,949,1193,788,1178,.782);
        // Register facing, front and quarter turns on the same foot line.
        var pivot=Portrait.Load("relay-pivot.png");
        poses[0,(int)Pose.Invite]=Frame(pivot,52,0,379,490,193,474,.841);
        poses[0,(int)Pose.Center]=Frame(pivot,433,0,723,490,580,474,.841);
        poses[0,(int)Pose.Pivot]=Frame(pivot,790,0,1092,490,944,474,.841);
        poses[0,(int)Pose.Turn]=Frame(pivot,1123,0,1490,490,1320,474,.841);
        poses[1,(int)Pose.Invite]=Frame(pivot,10,497,338,1017,200,998,.790);
        poses[1,(int)Pose.Center]=Frame(pivot,423,497,734,1017,579,998,.790);
        poses[1,(int)Pose.Pivot]=Frame(pivot,806,497,1117,1017,951,998,.790);
        poses[1,(int)Pose.Turn]=Frame(pivot,1150,497,1514,1017,1303,998,.790);
        hug=Frame(pair,97,39,826,811,461,790,.536);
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
    // Hold a single silhouette, changing poses during weight transfer.
    // Adjust the ankle pivot when the head leans outward on a quarter turn.
    void Step(DrawingContext dc,int id,Pose a,Pose b,double mix,double gap,double lift,
              double angle,double size=1,bool mirror=false,double near=0){
        Pose pose=mix<.5?a:b;
        if(a!=b&&b==Pose.Turn){
            double offset=(id==0?23:29)*(mix-(pose==b?1:0));
            gap+=offset;
        }
        Doll(dc,id,pose,gap,lift,angle,size,mirror,near);
    }
    // Same two-step path in either direction; the girl no longer switches
    // from a front-facing desk pose straight to a mid-air leap.
    void Worker(DrawingContext dc,int id,double edge,bool leaving){
        double side=id==0?-1:1;
        double u=Scene.Clamp((edge-.41)/.84);
        double gap=128*Scene.Smooth(u);
        double near=1-S(edge,.4,1.22);
        double beat=2*Math.PI*u;
        double lift=9*Math.Sin(beat)*Math.Sin(beat);
        double tilt=side*1.65*Math.Sin(beat);
        Pose front=Pose.Ready;
        Pose first=id==0?Pose.Right:Pose.Left;
        Pose last=id==0?Pose.Left:Pose.Right;
        Pose end=leaving?Pose.Center:Pose.Invite;
        Pose a,b;double blend;
        if(u<.28){a=front;b=first;blend=S(u,.05,.18);}
        else if(u<.54){a=first;b=Pose.Stand;blend=S(u,.33,.48);}
        else if(u<.79){a=Pose.Stand;b=last;blend=S(u,.55,.69);}
        else{a=last;b=end;blend=S(u,.81,.98);}
        Step(dc,id,a,b,blend,gap,lift,tilt,1+.225*near,false,near);
    }
    static readonly Pose[] strideCycle={Pose.Enter,Pose.Pass,Pose.Opposite,Pose.Pass,Pose.Enter,Pose.Gather};
    void Visitor(DrawingContext dc,int id,double edge,bool leaving){
        double u=Scene.Clamp((edge-.37)/.99);
        if(u<=0)return;
        double scale=.65+.35*S(u,.04,.94);
        double gap=128+83*(1-Scene.Smooth(u));
        double beat=3*Math.PI*u;
        double lift=Math.Sin(beat)*Math.Sin(beat)*(12-5*u);
        double tilt=(id==0?1:-1)*1.7*Math.Sin(beat);
        dc.PushOpacity(S(u,0,.26));
        Pose end=leaving?Pose.Bye:Pose.Invite;
        if(leaving&&u>.81){
            // Turn to wave before the visitor heads off the edge.
            double wave=S(edge,1.37,1.61);
            Step(dc,id,Pose.Bye,Pose.Center,wave,gap,lift,tilt+2*Math.Sin(wave*Math.PI),scale);
        }else if(id==0&&!leaving){
            double n=u*6;
            int i=Math.Min(5,(int)n);
            Step(dc,id,strideCycle[i],i==5?end:strideCycle[i+1],S(n-i,.49,1),
                 gap,lift,tilt,scale);
        }else{
            Pose step=u<.47?Pose.Step:Pose.Stride;
            double blend=u<.47?S(u,.24,.37):S(u,.56,.69);
            if(u<.7)Step(dc,id,step,step==Pose.Step?Pose.Stride:Pose.Step,blend,gap,lift,tilt,scale,leaving&&id==1);
            else if(leaving&&id==1){
                Doll(dc,id,Pose.Step,gap,lift,tilt,scale,true);
            }else Step(dc,id,Pose.Step,end,S(u,.71,leaving?.81:.96),gap,lift,tilt,scale);
        }
        dc.Pop();
    }
    void Pivot(DrawingContext dc,int id,double turn,double gap,double lift,double lean){
        double phase=3*Scene.Clamp(turn);
        int index=Math.Min(2,(int)phase);
        Pose a=index==0?Pose.Invite:index==1?Pose.Center:Pose.Pivot;
        Pose b=index==0?Pose.Center:index==1?Pose.Pivot:Pose.Turn;
        Step(dc,id,a,b,S(phase-index,.27,.76),gap,lift,lean);
    }
    void Together(DrawingContext dc,double t,Pet[] pets){
        const double embrace=1.78,release=2.64,impact=3.83,apart=4.06;
        if(t>=embrace&&t<release){
            double beat=(t-embrace)/(release-embrace);
            Shadow(dc,220,1,0);Shadow(dc,380,1,0);
            Art.Place(dc,hug,300,Floor,1.45*Math.Sin(beat*2*Math.PI)*Arc(beat,0,1),
                      1+.013*Arc(beat,0,.38));
            double size=(S(beat,0,.19)-S(beat,.76,1))*(.86+.18*Arc(beat,.10,.34));
            Art.Place(dc,pets[0].love,299+6*Math.Sin(beat*6),108-72*beat,-10+17*beat,size);
        }else if(t>=impact&&t<apart){
            double bounce=Arc(t,impact,apart);
            for(int i=0;i<2;i++)Doll(dc,i,Pose.Turn,98-4*bounce,0,(i==0?-1:1)*bounce*.8);
        }else for(int id=0;id<2;id++){
            double side=id==0?-1:1;
            if(t<3.02){
                double f=t<embrace?S(t,Meet,embrace):1-S(t,release,3.02);
                double lift=6*4*f*(1-f);
                Doll(dc,id,Pose.Invite,128-34*f,lift,-side*1.7*f);
            }else if(t<impact){
                // One partner starts turning a fraction ahead of the other.
                double f=Scene.Clamp((t-3.02-id*.064)/.55);
                double plant=S(t,3.60,impact);
                double hop=Arc(f,0,1);
                Pivot(dc,id,f,128-6*hop-30*plant,16*hop,side*hop*(f-.5)*6);
            }else{
                double f=Scene.Clamp((t-apart-(1-id)*.055)/.55);
                double hop=Arc(f,0,1);
                Pivot(dc,id,1-2*f/3,98+30*S(t,apart,4.53)-5*hop,12*hop,side*hop*1.2);
            }
        }
        if(t>impact-.02&&t<apart+.26){
            double f=(t-impact+.02)/.51;
            for(int i=-1;i<=1;i++)
                Art.Place(dc,spark,300+i*(12+48*f),314-(i==0?115:69)*f,30*i*f,Arc(f,0,1)*(i==0?1:.55));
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
        if(t<Meet||t>=Goodbye){
            bool leaving=t>=Goodbye;
            double remaining=Duration-t;
            int worker=leaving?1-from:from;
            double edge=leaving?remaining:t;
            double live=1-S(edge,.265,.375);
            if(live<1){
                if(live>0)dc.PushOpacityMask(SeatMask(worker,live<.5,1-S(live,.5,1)));
                Worker(dc,worker,edge,leaving);
                if(live>0)dc.Pop();
            }
            Visitor(dc,1-worker,edge,leaving);
            double drop=S(edge,.42,.83);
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
