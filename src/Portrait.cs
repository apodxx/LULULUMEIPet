using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Atlas rectangles use the original art's coordinates. No installation files
// are needed alongside the EXE. The head and torso have separate pivots.
class Portrait {
    public static BitmapSource Load(string resource){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)){
            var image=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            image.Freeze();return image;
        }
    }
    static readonly BitmapSource heads=Load("heads.png"),parts=Load("parts.png");
    public static BitmapSource Sprite(BitmapSource image,int x,int y,int w,int h){
        var frame=new CroppedBitmap(image,new Int32Rect(x,y,w,h));
        frame.Freeze();return frame;
    }
    public static BitmapSource Badge(){return Sprite(heads,155,51,758,758);}
    readonly DrawingGroup face,shades;
    readonly Point bridge;
    public readonly DrawingGroup body,sleeve,puffSleeve;
    readonly Point[] eyes=new Point[2];
    public Portrait(bool girl){
        int x=girl?939:140;
        double mag=girl?.397:.414;
        double ox=300-(girl?1348:529)*mag,oy=300-791*mag;
        face=Art.Group(dc=>{
            var bmp=Sprite(heads,x,0,799,837);
            dc.DrawImage(bmp,new Rect(ox+x*mag,oy,799*mag,837*mag));
        });
        for(int i=0;i<2;i++){
            double cx=girl?(i==0?1219:1484):(i==0?390:684);
            eyes[i]=new Point(ox+cx*mag,oy+(girl?466:406)*mag);
        }
        bridge=new Point((eyes[0].X+eyes[1].X)/2,eyes[0].Y+2);
        shades=MakeShades(girl);
        var torso=Sprite(parts,girl?637:15,100,600,520);
        body=Art.Group(dc=>{
            if(girl)dc.PushClip(new RectangleGeometry(new Rect(110,195,380,170)));
            else dc.PushClip(Geometry.Parse("M236 224 H374 Q404 276 405 362 H221 Q214 303 236 224 Z"));
            dc.DrawImage(torso,girl?new Rect(145,239,317,209):new Rect(185,224,257,208));
            dc.DrawEllipse(Art.Glow("#a2743f0a"),null,new Point(300,274),126,30);
            dc.Pop();
        });
        if(girl)sleeve=Art.Group(dc=>{
            dc.PushClip(Geometry.Parse("M379 252 L463 241 L463 324 L435 323 C422 297 388 298 374 319 L368 318 L368 285 Z"));
            // Sample the plain sleeve so the embroidered duck stays on one side.
            dc.PushTransform(new MatrixTransform(-1,0,0,1,603,0));
            dc.DrawImage(torso,new Rect(145,239,317,209));
            dc.Pop();
            dc.Pop();
            // Rounded ribbing on the cuff where the paw emerges.
            for(int i=0;i<=9;i++){
                double a=.36+i*.263;
                Point p=new Point(404+32*Math.Cos(a),328-23*Math.Sin(a));
                dc.DrawEllipse(Art.Rad("#ffdfd6","#f9bfb7","#ed9b95",.43,.23,.78,.85),null,p,5.6,5.1);
            }
        });
        if(girl)puffSleeve=Art.Group(dc=>{
            // A continuous shoulder cap rotates with the upper arm. Sample the
            // plain fabric below the waist, leaving the duck on the bodice.
            var shape=Geometry.Parse("M-36 15 C-44 -18 -23 -37 0 -37 C25 -37 43 -18 36 15 Q0 4 -36 15 Z");
            dc.PushClip(shape);
            dc.DrawImage(torso,new Rect(-168,-174,413,269));
            dc.DrawGeometry(Art.Rad("#4afff3f1","#00ffeded","#6abb5e6a",.4,.25,.68,.84),null,shape);
            dc.Pop();
            for(int j=0;j<11;j++){
                double offset=(j-5)*6.9;
                dc.DrawEllipse(Art.Rad("#ffe3da","#f9bfb7","#e9918c",.43,.23,.78,.85),null,
                    new Point(offset,10+.004*offset*offset),5.5,5.9);
            }
        });
    }
    // Local origin is the nose bridge. Both lenses reflect the same window,
    // so mirror the outlines but keep the direction of the light unchanged.
    static DrawingGroup MakeShades(bool girl){
        return Art.Group(dc=>{
            string frame=girl?"#391f32":"#141821";
            string rim=girl?"#b75768":"#353c48";
            string metal=girl?"#ffe1a1":"#faf0c6";
            var glass=new LinearGradientBrush{StartPoint=new Point(.45,0),EndPoint=new Point(.55,1)};
            glass.GradientStops.Add(new GradientStop(Art.B(girl?"#211525":"#0c111c").Color,0));
            glass.GradientStops.Add(new GradientStop(Art.B(girl?"#382437":"#1c2535").Color,.62));
            glass.GradientStops.Add(new GradientStop(Art.B(girl?"#6b3e53":"#394958").Color,1));
            var shape=Geometry.Parse(girl?
                "M-10 -13 C-14 -31 -64 -36 -96 -36 Q-106 -36 -103 -25 C-98 11 -88 32 -57 33 C-24 35 -7 17 -10 -13 Z":
                "M-11 -18 C-16 -32 -68 -34 -101 -29 Q-114 -27 -110 -12 L-104 14 C-99 34 -82 36 -59 35 C-33 34 -22 31 -16 10 Q-9 -10 -11 -18 Z");
            var link=Geometry.Parse("M-17 -10 Q0 -20 17 -10");
            dc.DrawGeometry(null,Art.P(frame,12),link);
            dc.DrawGeometry(null,Art.P(rim,7),link);
            dc.DrawGeometry(null,Art.P("#84ffffff",1.5),Geometry.Parse("M-15 -14 Q0 -22 15 -14"));
            for(int side=-1;side<=1;side+=2){
                var lens=shape.Clone();
                lens.Transform=new ScaleTransform(-side,1);
                double outer=side*(girl?103:111);
                Point hinge=new Point(outer,-17);
                Point ear=new Point(outer+side*(girl?9:7),-12);
                dc.DrawLine(Art.P(frame,8),hinge,ear);
                dc.PushTransform(new TranslateTransform(0,6));
                dc.DrawGeometry(Art.B("#513d1807"),Art.P("#29381502",12),lens);
                dc.DrawGeometry(null,Art.P("#15381502",17),lens);
                dc.Pop();
                dc.DrawGeometry(null,Art.P(frame,12),lens);
                dc.DrawGeometry(glass,Art.P(rim,7),lens);
                dc.DrawGeometry(null,Art.P("#18121e",2.4),lens);
                dc.PushClip(lens);
                dc.PushTransform(new TranslateTransform(side*(girl?55:60),0));
                var shine=new LinearGradientBrush(Art.B("#70ffffff").Color,Art.B("#00ffffff").Color,90);
                dc.DrawGeometry(shine,null,Geometry.Parse("M-16 -29 L-2 -29 L-31 18 L-44 18 Z M5 -29 L10 -29 L-19 18 L-24 18 Z"));
                dc.DrawGeometry(null,Art.P("#62ffffff",2.3),Geometry.Parse("M-32 -21 Q-14 -26 10 -23"));
                dc.DrawGeometry(null,Art.P("#32fff4dc",1.6),Geometry.Parse("M-13 27 Q8 31 23 23"));
                dc.Pop();dc.Pop();
                dc.DrawEllipse(Art.B(metal),null,hinge,3.5,2.1);
            }
        });
    }
    static readonly RadialGradientBrush lidMask=Mask();
    // Sample clean fur beside the stitched mouth for the animated mouth poses.
    public void CoverMouth(DrawingContext dc){
        var brush=new DrawingBrush(face){ViewboxUnits=BrushMappingMode.Absolute,
            Viewbox=new Rect(250,219,28,54),Stretch=Stretch.Fill};
        dc.PushOpacityMask(lidMask);
        dc.DrawRectangle(brush,null,new Rect(263,219,74,54));dc.Pop();
    }
    static RadialGradientBrush Mask(){
        var g=new RadialGradientBrush();
        g.GradientStops.Add(new GradientStop(Colors.White,0));
        g.GradientStops.Add(new GradientStop(Colors.White,.71));
        g.GradientStops.Add(new GradientStop(Colors.Transparent,1));
        g.Freeze();return g;
    }
    public void Draw(DrawingContext dc,bool girl,double blink,double joy,double sleep,double lookX,double lookY,double wobble,double focus=0){
        dc.DrawDrawing(face);
        double wear=Scene.Smooth((sleep-.19)/.69);
        if(wear>=1){
            dc.PushTransform(new TranslateTransform(bridge.X,bridge.Y));
            dc.DrawDrawing(shades);dc.Pop();
            return;
        }
        double shut=Math.Max(1-blink,Scene.Smooth((Math.Max(joy,sleep)-.3)/.47));
        foreach(Point pt in eyes){
            double x=pt.X,y=pt.Y,r=girl?23:24;
            // Draw a soft lid over the eye socket. The aperture closes from the
            // top rather than stretching the eyeball flat during a blink.
            double trackX=lookX*2.25+(x>300?1:-1)*(girl?1.1:3.1),trackY=lookY*1.55;
            trackX*=1-.78*focus;trackY*=1-.78*focus;
            if(shut<.99 && Math.Abs(trackX)+Math.Abs(trackY)>.05){
                var patch=new Rect(x-40,y-38,80,76);
                var brush=new DrawingBrush(face){
                    ViewboxUnits=BrushMappingMode.Absolute,
                    Viewbox=new Rect(patch.X-trackX,patch.Y-trackY,80,76),
                    Stretch=Stretch.Fill
                };
                dc.PushOpacityMask(lidMask);
                dc.DrawRectangle(brush,null,patch);dc.Pop();
            }
            if(focus>0&&shut<.99){
                // Shift the iris within the socket as the pet watches a nearby prop.
                var center=new Point(x+trackX,y+trackY);
                var pupil=center+new Vector(lookX*3.7,lookY*3.5+2);
                dc.PushOpacity(Scene.Smooth(focus*2.2));
                dc.PushClip(new EllipseGeometry(center,r,r-1));
                dc.DrawEllipse(Art.Rad("#ffffff","#fffdfa","#c8baba",.5,.35,.58,.72),null,center,r,r);
                dc.DrawEllipse(Art.Rad("#15202c","#0e1c34","#6289a2",.54,.44,.58,.6),null,pupil,r-4,r-4);
                dc.DrawEllipse(Art.Rad("#1c1b23","#070609","#171016",.56,.17,.75,.87),null,pupil,r-7,r-7);
                dc.DrawEllipse(Brushes.White,null,pupil+new Vector(7,-9),4.4,4);
                dc.DrawEllipse(Art.B("#7dfffffa"),null,pupil+new Vector(-7,9),1.7,1.7);
                dc.Pop();dc.Pop();
            }
            if(shut<.001)continue;
            var area=new Rect(x-39,y-37,78,74);
            double edge=y-r-6+(2*r+15)*shut;
            var lid=new StreamGeometry();
            using(var path=lid.Open()){
                path.BeginFigure(new Point(area.Left,area.Top),true,true);
                path.LineTo(new Point(area.Right,area.Top),true,true);
                path.LineTo(new Point(area.Right,edge+4),true,true);
                path.QuadraticBezierTo(new Point(x,edge-6),new Point(area.Left,edge+4),true,true);
            }
            dc.PushClip(lid);
            dc.PushOpacityMask(lidMask);
            var cover=new LinearGradientBrush(Art.B(girl?"#ffcf40":"#ffe066").Color,Art.B(girl?"#ffc342":"#ffcb41").Color,90);
            dc.DrawRectangle(cover,null,area);
            dc.Pop();dc.Pop();
            if(shut>.74){
                dc.PushOpacity(Scene.Smooth((shut-.74)/.26));
                double bend=joy>sleep?-17:12;
                var seg=new QuadraticBezierSegment(new Point(x,y+bend+3),new Point(x+15,y+3),true);
                var crease=new PathGeometry(new[]{new PathFigure(new Point(x-15,y+3),new PathSegment[]{seg},false)});
                dc.DrawGeometry(null,Art.P("#56763c11",6),crease);
                dc.DrawGeometry(null,Art.P("#81431b",3.6),crease);dc.Pop();
            }
        }
        if(wear>0){
            // Lift clear of the eyes on waking and settle softly on the nose.
            double y=bridge.Y-46*(1-wear)+4*Math.Sin(Math.PI*wear);
            dc.PushOpacity(Scene.Smooth(wear/.68));
            Art.Place(dc,shades,bridge.X,y,-5*(1-wear),.96+.04*wear);
            dc.Pop();
        }
    }
}
