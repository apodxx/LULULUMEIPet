using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// A small orthographic depth buffer for the plush arms. All positions are in the
// 600x500 pet scene, +Z towards the viewer. Model the right side, mirror the left.
sealed class PlushArm {
    const int S=2, OriginX=252, OriginY=132, W=332*S,H=350*S;
    readonly float[] depth=new float[W*H], soft=new float[W*H];
    readonly int[] colors=new int[W*H];
    readonly WriteableBitmap sprite=new WriteableBitmap(W,H,96,96,PixelFormats.Pbgra32,null);
    readonly bool left;
    int x0,y0,x1,y1;
    Int32Rect oldRegion;
    Point center,elbow,wrist;
    double direction, contact, open,pointing,lift,grasp;
    public Point Grip { get {return left?new Point(600-center.X,center.Y):center;} }
    bool ready,lastGirl;
    public PlushArm(bool mirrored){left=mirrored;}
    static double Mix(double a,double b,double u){return a+(b-a)*u;}
    static Point Mix(Point a,Point b,double u){return a+(b-a)*u;}
    static double Limit(double a,double min,double max){return Math.Min(max,Math.Max(min,a));}
    static double Ease(double t){return Scene.Smooth(t);}
    static Point Turn(Point a,Point origin,double angle){
        double c=Math.Cos(angle),s=Math.Sin(angle);Vector d=a-origin;
        return origin+new Vector(c*d.X-s*d.Y,s*d.X+c*d.Y);
    }
    // A swept, tapered ellipsoid. Only its projected bounding box is sampled.
    // Adjacent volumes join with a smooth maximum rather than hard seams.
    void Sweep(Point a,Point b,double za,double zb,double r0,double r1,double blend,double round=1){
        double ax=(a.X-OriginX)*S,ay=(a.Y-OriginY)*S,bx=(b.X-OriginX)*S,by=(b.Y-OriginY)*S;
        double u=bx-ax,v=by-ay,inv=1/(.0001+u*u+v*v);
        double r=S*Math.Max(r0,r1);
        int l=Math.Max(3,(int)(Math.Min(ax,bx)-r)),h=Math.Min(W-4,(int)(Math.Max(ax,bx)+r+1));
        int top=Math.Max(3,(int)(Math.Min(ay,by)-r)),bottom=Math.Min(H-4,(int)(Math.Max(ay,by)+r+1));
        x0=Math.Min(x0,l);x1=Math.Max(x1,h);y0=Math.Min(y0,top);y1=Math.Max(y1,bottom);
        for(int j=top;j<=bottom;j++){
            double dy=j+.5-ay,dot=(l+.5-ax)*u+dy*v;
            for(int i=l,k=j*W+l;i<=h;i++,k++,dot+=u){
                double t=dot*inv;t=t<0?0:t>1?1:t;
                double px=i+.5-ax-u*t,py=dy-v*t,rad=S*(r0+(r1-r0)*t);
                double m=rad*rad-px*px-py*py;
                if(m<=0)continue;
                double z=48+za+(zb-za)*t+Math.Sqrt(m)*round/S;
                double old=depth[k],overlap=blend-Math.Abs(z-old);
                double join=overlap>0?overlap*overlap/(4*blend):0;
                depth[k]=(float)((z>old?z:old)+join);
            }
        }
    }
    // Short, foreshortened plush limbs. The three soft lobes only emerge
    // near the lower edge of the palm, leaving a continuous rounded back.
    void Sculpt(bool girl,double greet,double press,double reach){
        Point shoulder=girl?new Point(399,305):new Point(392,289);
        shoulder+=new Vector((girl?1:-5)*lift,(girl?-11:-12)*lift+9*grasp);
        // The shoulder comes forward when reaching beyond the home row.
        double extension=Ease((center.Y-339)/84);
        shoulder+=new Vector((center.X-398)*.16*extension,extension*21);
        double upper=girl?22:27-3*lift;
        double radius=(girl?33:30)+.9*press-6*grasp-(girl?4:1)*lift;
        double cuff=radius-3-3*lift;
        Point control=elbow+(elbow-Mix(shoulder,wrist,.5))*.48;
        Point prev=shoulder;
        double prevRadius=upper;
        for(int step=1;step<=6;step++){
            double t=step/6.0;
            Point p=Mix(Mix(shoulder,control,t),Mix(control,wrist,t),t);
            double r=Mix(upper,cuff,t)+1.1*Math.Sin(t*Math.PI);
            Sweep(prev,p,-9+16*(t-1.0/6),-9+16*t,prevRadius,r,5);
            prev=p;prevRadius=r;
        }
        Sweep(wrist,center,7,12,cuff,radius-2,9,.94);
        Sweep(center,center,17,17,radius,radius,10,.91);
        Vector f=new Vector(Math.Cos(direction),Math.Sin(direction));
        Vector sideways=new Vector(-f.Y,f.X);
        double size=radius/30;
        double spread=Ease((greet-.35)/.57);
        // Curl the short digits into the palm. A grip also brings the thumb
        // around the side of the object, leaving space for the barrel.
        double curl=Math.Max(grasp,lift);
        if(grasp>0){
            Sweep(center+sideways*11+f*6,center+sideways*16+f*13,
                21,16+10*grasp,12,10,8);
        }
        if(pointing>0){
            Sweep(center+f*12,center+f*(18+24*pointing),22,19,15,11,9);
        }
        double roll=Math.Sin(direction+Math.PI*.5)*spread;
        for(int i=-1;i<=1;i++){
            double side=i*17.7*size*(1+.12*spread-.14*roll*roll-.15*curl);
            double length=(i==0?20.5:17.2)*size+spread*(i==0?7:5)-i*(1.6*spread+2.1*roll)-press*2;
            if(i==1)length+=press*reach*4;
            length*=1-.53*pointing-.14*curl;
            Point root=center+sideways*(side*.8)+f*6;
            Point end=center+sideways*side+f*length;
            Sweep(root,end,25,23+(i==0?1:0)+3*i*roll+7*curl,13.8*size,(11.8-1.5*spread)*size,7.2-2.5*spread-3*curl,1.05);
        }
        // As the paw turns towards the viewer, the little thumb comes into view.
        if(spread>0){
            Point basePoint=center-sideways*(16*size);
            Point tip=center-sideways*((18+12*spread)*size)+f*(3+6*spread);
            Sweep(basePoint,tip,19,16+5*spread,12*size,9.6*size,7);
        }
    }
    // Smooth the normal field across the elbow. Never average empty background
    // depth into the paw: this preserves the silhouette and the finger gaps.
    void Soften(){
        for(int j=y0;j<=y1;j++)for(int k=j*W+x0;k<=j*W+x1;k++){
            float z=depth[k];
            if(z>0 && depth[k-3]>0 && depth[k+3]>0)
                soft[k]=(4*z+3*(depth[k-1]+depth[k+1])+2*(depth[k-2]+depth[k+2])+depth[k-3]+depth[k+3])*.0625f;
            else soft[k]=z;
        }
        for(int j=y0;j<=y1;j++)for(int k=j*W+x0;k<=j*W+x1;k++){
            float z=soft[k];
            if(z>0 && soft[k-3*W]>0 && soft[k+3*W]>0)
                depth[k]=(4*z+3*(soft[k-W]+soft[k+W])+2*(soft[k-2*W]+soft[k+2*W])+soft[k-3*W]+soft[k+3*W])*.0625f;
            else depth[k]=z;
        }
    }
    static int Byte(double c){return c>255?255:c<0?0:(int)c;}
    // Shade the continuous surface using a broad studio key and a soft rim.
    // A small stable grain follows the paw instead of sparkling each frame.
    void Light(bool girl){
        int ox=(int)(center.X*S),oy=(int)(center.Y*S);
        double sunX=left?.33:-.33;
        double fx=Math.Cos(direction),fy=Math.Sin(direction);
        double size=((girl?33:30)+.9*contact)/30;
        for(int j=y0;j<=y1;j++){
            for(int i=x0,k=j*W+x0;i<=x1;i++,k++){
                double z=depth[k];
                if(z<=0)continue;
                double a=depth[k-1],b=depth[k+1],c=depth[k-W],d=depth[k+W];
                double dx=(depth[k-3]-depth[k+3])*S/6,dy=(depth[k-W*3]-depth[k+W*3])*S/6;
                if(a==0||b==0||c==0||d==0){ dx=(a-b)*(.5*S);dy=(c-d)*(.5*S); }
                double iz=1/Math.Sqrt(1+dx*dx+dy*dy);
                double nx=dx*iz,ny=dy*iz;
                double key=nx*sunX-ny*.61+iz*.69;
                double lit=Limit(.37+.63*key,0,1);
                double rim=(1-iz)*(1-iz);
                double fingerGroove=Math.Max(0,Math.Min(a,b)-z)+Math.Max(0,Math.Min(c,d)-z);
                double ao=Math.Min(1,1.6*fingerGroove);
                double cavity=Math.Max(0,Math.Min(depth[k-3],depth[k+3])-z)+Math.Max(0,Math.Min(depth[k-W*3],depth[k+W*3])-z);
                ao=Math.Min(1,ao+.7*cavity);
                double y=OriginY+(double)j/S;
                double localX=OriginX+(double)i/S;
                double shade=Limit((90-z)/25,0,1)*Limit((girl?342:335)-y,0,34)/34*Limit((girl?450:427)-localX,0,42)/42;
                // Finger roots and the lower edge receive less reflected light.
                double palmEdge=Limit((y-center.Y+5)*.05,0,1)*Limit((z-55)*.05,0,1);
                shade+=.15*palmEdge;
                // Soft finger creases follow the rotating palm in local coordinates.
                double u=(localX-center.X)/size,v=(y-center.Y)/size;
                double tip=u*fx+v*fy,across=Math.Abs(v*fx-u*fy);
                double groove=0;
                if(tip>8 && tip<31){
                    double gap=across-(8.3+.055*tip+.5*open);
                    groove=Ease((tip-8)/14)*Limit(1-gap*gap*.36,0,1)*Ease((31-tip)/5);
                }
                double falloff=ao*51+shade*40+groove*38*(1-pointing)*(1-.72*Math.Max(grasp,lift));
                int hash=unchecked((i-ox)*374761393+(j-oy)*668265263);
                hash=unchecked((hash^(hash>>13))*1274126177);
                double noise=((hash&255)-127)*.059;
                double r=223+41*lit+18*rim-.72*falloff+noise;
                double g=119+100*lit+33*rim-1.15*falloff+noise;
                double blue=9+71*lit*lit+24*rim-.59*falloff+noise;
                colors[k]=unchecked((int)0xff000000)|(Byte(r)<<16)|(Byte(g)<<8)|Byte(blue);
            }
        }
        var region=new Int32Rect(x0,y0,x1-x0+1,y1-y0+1);
        int leftX=ready?Math.Min(x0,oldRegion.X):x0,top=ready?Math.Min(y0,oldRegion.Y):y0;
        int right=ready?Math.Max(x1+1,oldRegion.X+oldRegion.Width):x1+1;
        int bottom=ready?Math.Max(y1+1,oldRegion.Y+oldRegion.Height):y1+1;
        int w=right-leftX,h=bottom-top;
        sprite.WritePixels(new Int32Rect(leftX,top,w,h),colors,W*4,top*W+leftX);
        oldRegion=region;ready=true;
    }
    public void Draw(DrawingContext dc,bool girl,double x,double y,double press,double reach,Point mouse,double greet,double sway,double wristWave,double breath,double nap,IdlePose.Paw target){
        // All coordinate calculations precede camera mirroring. Pin the elbow
        // near the rib cage while a relaxed paw tracks the key under its tips.
        double side=Limit(x/90,-1,1);
        Point palm=new Point(398+x,335+y);
        Point joint=new Point(401+x*.35,311+y*.43+breath);
        double theta=1.60-.43*side;
        Point carpus=new Point(400+x*.74,317+y*.78);
        if(reach>0){
            palm=Mix(palm,new Point(mouse.X-9,mouse.Y-17),reach);
            palm.Y-=9*Math.Sin(reach*Math.PI);
            joint=Mix(joint,new Point(412,323),reach);
            carpus=Mix(carpus,new Point(mouse.X-22,mouse.Y-31),reach);
            theta=Mix(theta,1.28,reach);
        }
        if(nap>0){
            palm=Mix(palm,new Point(372,343),nap);
            joint=Mix(joint,new Point(404,319),nap);
            carpus=Mix(carpus,new Point(390,335),nap);
            theta=Mix(theta,2.33,nap);
        }
        if(greet>0){
            // The elbow leads the wrist. Finger direction trails the forearm.
            Point pivot=new Point(416+3*sway,303-3*sway+breath);
            double arc=Math.Sin(Math.PI*greet);
            double a=.235*sway;
            Point raisedWrist=Turn(new Point(435,284),pivot,a);
            double heading=-1.40+.45*wristWave+.09*sway;
            Point raisedPalm=raisedWrist+new Vector(21*Math.Cos(heading),21*Math.Sin(heading));
            joint=Mix(joint,pivot,Ease(greet*1.34))+new Vector(5*arc,5*arc);
            carpus=Mix(carpus,raisedWrist,greet)+new Vector(11*arc,12*arc);
            palm=Mix(palm,raisedPalm,greet)+new Vector(19*arc,18*arc);
            theta=Mix(theta,heading,Ease((greet-.13)/.76));
        }
        double raised=target.stretch?target.weight:0;
        double hold=target.grip?Ease(target.weight/.58):0;
        if(target.weight>0){
            double u=target.weight;
            Point goal=target.center;
            if(left)goal.X=600-goal.X;
            double arc=Math.Sin(Math.PI*u);
            if(target.stretch){
                // Open the elbows first, then bring the fists up beside the cheeks.
                palm=Mix(palm,goal,u)+new Vector(21*arc,arc);
                joint=Mix(joint,new Point(425,girl?278:250),u)+new Vector(14*arc,2*arc);
                carpus=Mix(carpus,Mix(joint,palm,.60),u)+new Vector(13*arc,0);
                theta=Mix(theta,target.angle,Ease((u-.04)/.86));
            }else if(target.grip){
                // Tuck the elbow down while the forearm pivots towards the mouth.
                palm=Mix(palm,goal,u)+new Vector(left?4*arc:-13*arc,-7*arc);
                joint=Mix(joint,new Point(left?407:397,327),u);
                carpus=Mix(carpus,Mix(joint,palm,.59),u);
                theta=Mix(theta,target.angle+(left?0:2*Math.PI),Ease((u-.08)/.78));
            }else{
                Vector bend=new Vector(14*arc,0);
                palm=Mix(palm,goal,u)+bend;
                joint=Mix(joint,new Point(410+(goal.X-398)*.27,306+(goal.Y-296)*.28),u);
                joint.Y+=12*target.point;
                carpus=Mix(carpus,Mix(joint,goal,.67),u)+bend*.65;
                theta=Mix(theta,target.angle+2*Math.PI,u);
            }
        }
        // Cache the neutral hand at rest, including when only eyes are moving.
        bool redraw=!ready||girl!=lastGirl||(palm-center).Length>.37||(joint-elbow).Length>.48||
            (carpus-wrist).Length>.4||Math.Abs(theta-direction)>.013||
            Math.Abs(press-contact)>.035||Math.Abs(greet-open)>.02||Math.Abs(pointing-target.point)>.01||
            Math.Abs(lift-raised)>.01||Math.Abs(grasp-hold)>.01;
        if(redraw){
            lastGirl=girl;pointing=target.point;lift=raised;grasp=hold;
            center=palm;elbow=joint;wrist=carpus;direction=theta;contact=press;open=greet;
            if(ready)for(int row=y0;row<=y1;row++){
                Array.Clear(depth,row*W+x0,x1+1-x0);Array.Clear(soft,row*W+x0,x1+1-x0);Array.Clear(colors,row*W+x0,x1+1-x0);
            }
            x0=W;y0=H;x1=y1=0;
            Sculpt(girl,greet,press,reach);
            Soften();Light(girl);
        }
        if(left)dc.PushTransform(new MatrixTransform(-1,0,0,1,600,0));

        double grounded=1-greet;
        if(grounded>.02){
            dc.PushOpacity(grounded*Limit((palm.Y-305)/30,0,1));
            dc.DrawEllipse(Art.Glow("#96643a18"),null,new Point(palm.X,palm.Y+32),43,12);
            dc.Pop();
        }
        dc.DrawImage(sprite,new Rect(OriginX,OriginY,W/S,H/S));

        if(left)dc.Pop();
    }
    // Bring only the raised paw forward over the cheek and cuff.
    public void DrawGreeting(DrawingContext dc,double lean,double wave,double radius=47){
        dc.PushTransform(new TranslateTransform(lean,0));
        dc.PushOpacity(grasp>0?1:Ease((wave-.08)/.44));
        if(left)dc.PushTransform(new MatrixTransform(-1,0,0,1,600,0));
        Geometry clip=new EllipseGeometry(center,radius,radius);
        if(grasp>0){
            // A bent forearm comes in front of the sleeve until it meets the
            // elbow. Clip along its axis instead of slicing the wrist in half.
            Point end=Mix(center,elbow,grasp);
            var forearm=new LineGeometry(center,end).GetWidenedPathGeometry(Art.P("#ffffff",43));
            clip=new CombinedGeometry(GeometryCombineMode.Union,clip,forearm);
        }
        dc.PushClip(clip);
        dc.DrawImage(sprite,new Rect(OriginX,OriginY,W/S,H/S));
        dc.Pop();
        if(left)dc.Pop();
        dc.Pop();dc.Pop();
    }
}
