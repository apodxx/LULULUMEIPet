using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Scene units are independent of the user's desktop scale. Bubble hit testing
// uses the same centres and radii as the last painted frame.
sealed class Playtime {
    public static readonly string[] Actions={"pet","shy","fiveL","fiveR","cookie","dance","bubbles"};
    public static readonly string[] Labels={"摸摸头","害羞捧脸","左边击掌","右边击掌","喂小饼干","戴耳机跳舞","戳泡泡"};
    public static double Duration(string id){
        switch(id){
            case "listen":case "sleep":return double.PositiveInfinity;
            case "stretch":return 3.35;
            case "whistle":return 4.1;
            case "makeup":return 6.8;
            case "mischief":return 4.75;
            case "wave":return 2;
            case "love":return 1.55;
            case "sip":return 3.2;
            case "pet":return 2.3;
            case "shy":return 2.25;
            case "fiveL":case "fiveR":return 1.25;
            case "cookie":return 3.4;
            case "dance":return 4.6;
            case "bubbles":return 8.8;
            default:return 2.5;
        }
    }
    public static string Tap(Point p,bool twice){
        if(p.Y>=292&&p.Y<351&&Math.Abs(Math.Abs(p.X-300)-98)<43)
            return p.X<300?"fiveL":"fiveR";
        if(twice&&p.Y>=100&&p.Y<277)return "shy";
        return p.Y<277?"love":"wave";
    }
    const int Count=8;
    readonly double[] popped=new double[Count];
    readonly Point[] points=new Point[Count];
    readonly double[] radii=new double[Count];
    int score,last;
    public void Reset(){
        score=0;last=-1;
        for(int i=0;i<Count;i++){popped[i]=-10;radii[i]=0;}
    }
    public int Score {get{return score;}}
    public bool Pop(Point p,double age){
        for(int i=Count-1;i>=0;i--){
            if(radii[i]<9||popped[i]>=0||(points[i]-p).Length>radii[i]+3)continue;
            popped[i]=age;score++;last=i;return true;
        }
        return false;
    }
    enum Pose { Nuzzle, Shy, Five, Nibble, Music, Reach, Gift, Sip, Cheer, Whole, Bite, Piece, Last, Done, Beat, Hear, Sing, Bounce }
    // Frames share a desk-level pivot so the keyboard never follows the head.
    static class Frames {
        internal static readonly DrawingGroup[,] All=new DrawingGroup[2,18];
        internal static readonly DrawingGroup LeftFive;
        internal static readonly DrawingGroup[] Orbs=new DrawingGroup[2];
        static Frames(){
            Sheet("affection",Pose.Nuzzle,495,new[]{262,747,1245,278,752,1258});
            Sheet("activities",Pose.Nibble,503,new[]{249,760,1258,261,759,1296});
            Sheet("joy",Pose.Gift,496,new[]{261,740,1219,286,750,1240});
            Sheet("cookie",Pose.Whole,503,new[]{240,728,1240,266,749,1260});
            Sheet("beats",Pose.Last,503,new[]{242,736,1245,268,752,1248});
            Sheet("listen",Pose.Hear,501,new[]{249,751,1266,267,762,1261});
            var bites=Load("bites");
            var eating=new[]{Pose.Whole,Pose.Bite,Pose.Nibble,Pose.Piece,Pose.Last,Pose.Done};
            for(int i=0;i<6;i++)
                Snack(bites,eating[i],82+i%3*448,i/3*512,448,512,223,.845,.737);
            Snack(Load("snacks"),Pose.Sip,887,0,887,887,367,.462,.428);
            // Keep the shoulder strap on the same side. The cheering pose
            // supplies the raised left paw, the nuzzle pose the resting right paw.
            LeftFive=Art.Group(dc=>{
                dc.PushClip(Geometry.Parse("M-180 -360 H180 V-145 H80 L56 -77 L30 -28 V24 H-180 Z"));
                dc.DrawDrawing(All[0,(int)Pose.Cheer]);
                dc.Pop();
                dc.PushClip(Geometry.Parse("M60 -167 H180 V24 H16 V-30 L48 -79 Z"));
                dc.PushOpacityMask(new LinearGradientBrush(Colors.Transparent,Colors.White,
                    new Point(0,-154),new Point(0,-146)){MappingMode=BrushMappingMode.Absolute});
                dc.PushOpacityMask(new LinearGradientBrush(Colors.Transparent,Colors.White,
                    new Point(16,0),new Point(23,0)){MappingMode=BrushMappingMode.Absolute});
                dc.PushTransform(new MatrixTransform(1,-.137,.055,1,0,-1));
                dc.DrawDrawing(All[0,(int)Pose.Nuzzle]);
                dc.Pop();dc.Pop();dc.Pop();dc.Pop();
            });
        }
        static void Snack(BitmapSource sheet,Pose pose,int x,int y,int w,int h,int pivot,double sx,double sy){
            var art=Seated(0,pose,Portrait.Sprite(sheet,x,y,w,h),pivot,sy);
            var group=new DrawingGroup();
            RenderOptions.SetBitmapScalingMode(group,BitmapScalingMode.HighQuality);
            using(var dc=group.Open())dc.DrawImage(art,new Rect(-pivot*sx,pose==Pose.Sip?-346:-340,w*sx,h*sy));
            group.Freeze();All[0,(int)pose]=group;
        }
        static BitmapSource Load(string sheet){
            var image=Portrait.Load("play-"+sheet+".png");
            var rgba=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
            int stride=image.PixelWidth*4;
            var data=new byte[stride*image.PixelHeight];
            rgba.CopyPixels(data,stride,0);
            // Alpha test the transparent padding so it cannot catch clicks.
            int floor=sheet=="beats"?72:4;
            for(int i=3;i<data.Length;i+=4){
                int a=data[i];
                data[i]=(byte)(a<=floor?0:(a-floor)*255/(255-floor));
            }
            var source=BitmapSource.Create(image.PixelWidth,image.PixelHeight,96,96,PixelFormats.Bgra32,null,data,stride);
            source.Freeze();return source;
        }
        // Use the width of the shy pose at desk height as a guide only. Each
        // gesture owns its whole outline, including the space under its arms.
        // Fit the lower part once at load time, leaving faces and props intact.
        static BitmapSource Seated(int id,Pose pose,BitmapSource cut,double pivot,double s){
            bool girl=id==1;
            double width;
            switch(pose){
                case Pose.Whole:case Pose.Bite:case Pose.Piece:case Pose.Last:case Pose.Done:case Pose.Nibble:
                    width=girl?1:.916;break;
                case Pose.Sip:width=girl?1.03:.993;break;
                case Pose.Cheer:
                    width=girl?1.03:1.07;break;
                case Pose.Music:width=1.045;break;
                case Pose.Beat:width=girl?1.03:1.11;break;
                case Pose.Hear:case Pose.Sing:case Pose.Bounce:
                    width=girl?1:.9;break;
                default:return cut;
            }
            if(width==1)return cut;
            int w=cut.PixelWidth,h=cut.PixelHeight,stride=w*4;
            var pixels=new byte[h*stride];
            var source=new FormatConvertedBitmap(cut,PixelFormats.Pbgra32,null,0);
            source.CopyPixels(pixels,stride,0);
            var row=new byte[stride];
            for(int y=0;y<h;y++){
                double blend=Scene.Smooth((y*s-259)/78);
                if(blend==0)continue;
                double waist=1+(width-1)*blend;
                if(!girl&&(pose==Pose.Sip||pose==Pose.Nibble||(pose>=Pose.Whole&&pose<=Pose.Done)))
                    waist+=.06*Math.Sin(Math.PI*blend);
                double step=1/waist;
                Buffer.BlockCopy(pixels,y*stride,row,0,stride);
                for(int x=0;x<w;x++){
                    double pos=pivot+(x-pivot)*step;
                    int dest=y*stride+x*4;
                    if(pos<0||pos>=w-1){Array.Clear(pixels,dest,4);continue;}
                    int j=(int)pos;
                    double mix=pos-j;
                    for(int k=0;k<4;k++){
                        int a=j*4+k;
                        pixels[dest+k]=(byte)(row[a]*(1-mix)+row[a+4]*mix+.5);
                    }
                }
            }
            var fitted=BitmapSource.Create(w,h,96,96,PixelFormats.Pbgra32,null,pixels,stride);
            fitted.Freeze();return fitted;
        }
        static void Sheet(string name,Pose first,int split,int[] axis){
            BitmapSource sheet=Load(name);
            for(int i=0;i<6;i++){
                int r=i/3,c=i%3,x=c*512,y=r*split,h=r==0?split:1024-y;
                Pose pose=first+c;
                if(r==0&&(pose==Pose.Nibble||pose==Pose.Sip||(pose>=Pose.Whole&&pose<=Pose.Done)))continue;
                double s=r==1?.722:split<500?.757:.746;
                var cut=Seated(r,pose,Portrait.Sprite(sheet,x,y,512,h),axis[i]-x,s);
                Rect bounds=new Rect((x-axis[i])*s,2-351,512*s,h*s);
                var group=new DrawingGroup();
                RenderOptions.SetBitmapScalingMode(group,BitmapScalingMode.HighQuality);
                using(var dc=group.Open()){
                    if(pose==Pose.Reach){
                        // Separate the illustrated bubble from the character.
                        int bx=r==0?1447:1076,by=r==0?134:617;
                        var center=new Point((bx-axis[i])*s,(by-y)*s-349);
                        dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude,
                            new RectangleGeometry(bounds),new EllipseGeometry(center,52*s,52*s)));
                        var orb=Portrait.Sprite(sheet,bx-50,by-50,100,100);
                        Orbs[r]=Art.Group(d=>{
                            d.PushClip(new EllipseGeometry(new Point(),43,43));
                            d.DrawImage(orb,new Rect(-43,-43,86,86));d.Pop();
                        });
                    }
                    dc.DrawImage(cut,bounds);
                    if(pose==Pose.Reach)dc.Pop();
                }
                group.Freeze();All[r,(int)pose]=group;
            }
        }
    }

    static double S(double t){return Scene.Smooth(t);}
    static double Pulse(double t,double length,double rise,double fall){
        return S(t/rise)*S((length-t)/fall);
    }
    static double Hop(double u){u=Scene.Clamp(u);return 4*u*(1-u);}
    static readonly DrawingGroup star=Art.Group(dc=>{
        dc.DrawGeometry(Art.Rad("#fffce8","#ffe269","#ff9c16",.42,.25,.74,.79),Art.P("#fff4c3",1.7),
          Geometry.Parse("M0 -20 Q3 -3 15 0 Q3 3 0 20 Q-3 3 -15 0 Q-3 -3 0 -20Z"));
    });
    static readonly DrawingGroup note=Art.Group(dc=>{
        dc.DrawEllipse(Art.B("#fff1e5"),null,new Point(-3,9),12,9);
        dc.DrawEllipse(Art.Rad("#ffe6ec","#fa87a4","#dd467c",.32,.22,.8,.8),null,new Point(-3,9),10,7);
        dc.DrawGeometry(Art.B("#ea6092"),null,Geometry.Parse("M2 8 V-20 Q21 -15 16 -3 Q14 -9 8 -9 V9Z"));
    });
    static readonly double[] bites={.82,1.74,2.62};
    static Pose Eating(double t,bool girl,out double lift){
        int n=t<1.26?0:t<2.19?1:2;
        double delta=t-bites[n];
        lift=Hop((delta+.24)/.45);
        if(!girl){
            if(n==0)return delta<-.13?Pose.Whole:delta<.1?Pose.Bite:Pose.Nibble;
            if(n==1)return delta<-.13?Pose.Nibble:delta<.12?Pose.Piece:Pose.Last;
            return delta<.08?Pose.Last:Pose.Done;
        }
        if(delta<-.13)return n==0?Pose.Whole:n==1?Pose.Nibble:Pose.Piece;
        if(delta<.10)return n==0?Pose.Bite:Pose.Last;
        return n==0?Pose.Nibble:n==1?Pose.Piece:Pose.Done;
    }
    static void Crumbs(DrawingContext dc,double t,bool girl){
        foreach(double moment in bites){
            double u=(t-moment)/.49;
            if(u<=0||u>=1)continue;
            dc.PushOpacity(1-u*u);
            for(int i=-2;i<=2;i++){
                double x=(girl?311:300)+i*(4+34*u),y=(girl?235:212)+109*u*u-(24+i*6)*u;
                dc.DrawEllipse(Art.B(i%2==0?"#ffc263":"#a75926"),null,new Point(x,y),3.4,3);
            }
            dc.Pop();
        }
    }
    static void Accents(DrawingContext dc,Pet pet,double t,double opacity,bool dance,bool party){
        if(opacity<.01)return;
        for(int i=0;i<6;i++){
            double u=(t*.83+i/3.0)%1;
            double x=300+(i%2==0?-1:1)*(202+29*u+11*Math.Sin(6*u+i));
            double k=Math.Sin(u*Math.PI)*opacity;
            if(dance)Art.Place(dc,note,x,296-245*u,17*Math.Sin(u*7+i),k*1.22);
            else if(i%3==0||party)Art.Place(dc,star,x,248-205*u,i*13+t*25,k);
            else Art.Place(dc,pet.love,x,236-193*u,12*Math.Sin(7*u+i),.53*k);
        }
    }
    public bool Draw(DrawingContext dc,Scene scene,int id){
        string action=scene.action;
        double t=scene.age,remaining=Duration(action)-t;
        if(remaining<.075)return false;
        Pet pet=scene.pets[id];
        double env=Pulse(t,Duration(action),.27,.29);
        double x=0,y=0,angle=0,scale=1,cheer=0,pop=0;
        bool flip=false;
        Pose pose;
        switch(action){
            case "pet":
                pose=Pose.Nuzzle;
                double phase=scene.time*4.2;
                x=5*Math.Sin(phase)+6*scene.rubX;
                y=3+4*Math.Cos(phase*2)+4*scene.rubY;
                angle=3.5*Math.Sin(phase)+4*scene.rubX;
                break;
            case "shy":
                pose=Pose.Shy;
                angle=3*Math.Sin(4.2*t);
                y=7*Hop((t-.24)/.61)+4*Hop((t-1.06)/.52);
                break;
            case "fiveL":case "fiveR":
                flip=action=="fiveL";pose=Pose.Five;
                int side=flip?-1:1;
                pop=Pulse(t-.29,.54,.11,.36);
                double reach=Pulse(t-.12,.88,.26,.49);
                x=side*8*reach;y=6-7*reach;
                angle=side*(3.5*reach-2*pop);
                scale=1+.023*reach;
                break;
            case "love":
                pose=t<.94?Pose.Gift:Pose.Five;
                y=5*Math.Sin(5.2*t);
                angle=-2*Hop(t/.74)+3*Hop((t-.7)/.7);
                break;
            case "sip":
                pose=Pose.Sip;
                double sip=Pulse(t-.15,2.79,.54,.48);
                angle=(id==0?1:-1)*(3*sip+1.1*Math.Sin(t*7));
                y=6-6*sip+2*Math.Cos(11*t)*sip;
                break;
            case "cookie":
                double lift;pose=Eating(t,id==1,out lift);
                y=(id==0?1:5)-8*lift+1.5*Math.Sin(16*t);
                angle=(id==0?1:-1)*(1.8*lift-1);
                break;
            case "listen":
                var motion=scene.motion;
                pose=motion.Pose==MusicMotion.Gesture.Hear?Pose.Hear:
                    motion.Pose==MusicMotion.Gesture.Sing?Pose.Sing:Pose.Bounce;
                double swing=motion.Sway*(2.2+3.4*motion.Energy);
                double nod=motion.Nod;
                // The listening and raised paw illustrations already lean.
                double tilt=pose==Pose.Sing?0:pose==Pose.Hear&&id==1?-5:5;
                angle=swing-tilt;
                x=1.35*swing+tilt*2;
                y=2+2*Math.Cos(t*4)+nod*(pose==Pose.Bounce?10:7);
                scale=1+.013*nod;
                break;
            case "dance":
                double rhythm=Math.Sin((t-.14)*Math.PI*2);
                pose=rhythm>0?Pose.Music:Pose.Beat;
                // Compensate for the tilt and centre already drawn in each beat.
                angle=id==0?7*rhythm-(rhythm>0?10:0):-7*rhythm+(rhythm>0?6:0);
                x=11*rhythm+(id==0?(rhythm>0?20:0):(rhythm>0?-10:4));
                y=2+4*Math.Cos(t*4*Math.PI);
                break;
            case "bubbles":
                double since=last<0?20:t-popped[last];
                pop=Pulse(since,.44,.09,.24);
                if(score==Count)cheer=Pulse(since,1.35,.16,.38);
                pose=cheer>.08?Pose.Cheer:pop>.24?Pose.Five:Pose.Reach;
                flip=pose==Pose.Five&&last%2==0;
                x=(id==0?1:-1)*6*Math.Sin(t*3);
                angle=(id==0?1:-1)*2.1*Math.Sin(t*4);
                y=-4*pop-4*cheer*Math.Sin(t*14);
                break;
            default:return false;
        }
        // A short dip at either end carries the change of expression. Keep
        // the seated character anchored behind the live keyboard throughout.
        double dip=10*(1-env);
        dc.PushClip(new RectangleGeometry(new Rect(0,-12,600,368)));
        dc.PushTransform(new TranslateTransform(300+x,351+y+dip));
        dc.PushTransform(new RotateTransform(angle));
        dc.PushTransform(new ScaleTransform(flip&&id==1?-scale:scale,scale));
        dc.DrawDrawing(flip&&id==0?Frames.LeftFive:Frames.All[id,(int)pose]);
        dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        dc.DrawDrawing(pet.desk);
        scene.lights.DrawCaps(dc,scene.time);
        Art.Place(dc,pet.mouse,Pet.Board.Right+40,362,189,.92);
        if(action=="love"){
            double release=S((t-.57)/.91),size=Pulse(t-.09,1.45,.29,.29);
            Art.Place(dc,pet.love,301+185*Math.Sin(release*1.49),
                (id==0?282:301)+y-204*release,12*Math.Sin(release*5),size*(.7+.38*release));
        }else if(action=="bubbles"){
            Bubbles(dc,id,t);
            if(cheer>0)Accents(dc,pet,t,cheer,false,true);
        }else if(action=="cookie")Crumbs(dc,t,id==1);
        else if(action=="listen")Accents(dc,pet,scene.motion.Notes,env*(.72+.28*scene.motion.Nod),true,false);
        else if(action=="dance"||action=="shy"||action=="pet")
            Accents(dc,pet,action=="pet"?scene.time:t,env,action=="dance",false);
        else if(pop>0){
            for(int i=-2;i<=2;i++){
                double a=i*.69,r=50+25*(1-pop);
                Art.Place(dc,star,300+(flip?-1:1)*(118+r*Math.Sin(a)),244-r*Math.Cos(a),i*15,pop*(i==0?1:.64));
            }
        }
        scene.lights.DrawBadge(dc,scene.time,id==1);
        return true;
    }
    public void Bubbles(DrawingContext dc,int id,double t){
        for(int i=0;i<Count;i++){
            if(popped[i]>=0){
                double burst=(t-popped[i])/.35;
                if(burst>=0&&burst<1){
                    Point p=points[i];
                    dc.DrawEllipse(null,Art.P("#aaf5e4ff",4*(1-burst)),p,41+24*burst,41+24*burst);
                    for(int j=0;j<7;j++){
                        double a=j*2*Math.PI/7,r=38+34*burst;
                        Art.Place(dc,star,p.X+r*Math.Cos(a),p.Y+r*Math.Sin(a),j*23,.48*(1-burst));
                    }
                }
                continue;
            }
            double u=(t-.12-.69*i)/3.08;
            double grow=Pulse(u,1,.115,.108);
            radii[i]=grow*(i%3==0?45:39);
            if(grow<.01)continue;
            points[i]=new Point(300+(i%2==0?-1:1)*(210+17*Math.Sin(u*6+i)),325-273*u);
            Art.Place(dc,Frames.Orbs[id],points[i].X,points[i].Y,15*Math.Sin(i+3*u),radii[i]/41);
        }
        if(t>.12){
            double visible=Pulse(t-.12,8.68,.2,.28);
            dc.PushOpacity(visible);
            Art.Box(dc,"#e6483d61",Art.P("#fff3dc",2),464,433,101,45,22);
            Art.Place(dc,star,484,455,0,.68);
            Art.Text(dc,score+"/"+Count,"#fffdf4",24,525,454);
            dc.Pop();
        }
    }
}
