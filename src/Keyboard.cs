using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Globalization;

// All key IDs are Windows virtual buttons, never translated into input text.
// The board, the two paw targets and hit testing share a single layout.
static class KeyLayout {
    public sealed class Cap {
        public int id;
        public string label;
        public Point center;
        public double width;
        public bool special;
    }
    public static readonly List<Cap> caps=new List<Cap>();
    public static readonly Cap[] at=new Cap[256];
    public static readonly string[] names=new string[256];
    public static readonly Rect Board=new Rect(91,351,344,135);
    public static readonly int[] mods={162,163,160,161,164,165,91,92};
    public static readonly List<int> buttons=new List<int>();
    static void Row(int row,int[] ids,string[] legends,double left,double right){
        double unit=320/(left+ids.Length-2+right),x=423;
        for(int j=0;j<ids.Length;j++){
            double w=unit*(j==0?left:j==ids.Length-1?right:1);
            int id=ids[j];
            var cap=new Cap{id=id,label=legends[j],center=new Point(x-w*.5,459-row*22),
                            width=w-2.3,special=j==0||j==ids.Length-1||row==4};
            x-=w;caps.Add(cap);at[id]=cap;names[id]=cap.label;
        }
    }
    static void Share(int id,int target,string name){at[id]=at[target];names[id]=name;}
    static KeyLayout(){
        Row(0,new[]{27,49,50,51,52,53,54,55,56,57,48,189,187,8},
            "Esc 1 2 3 4 5 6 7 8 9 0 - = ←".Split(' '),1.3,1.6);
        Row(1,new[]{9,81,87,69,82,84,89,85,73,79,80,219,221,220},
            "Tab Q W E R T Y U I O P [ ] \\".Split(' '),1.6,1.3);
        Row(2,new[]{20,65,83,68,70,71,72,74,75,76,186,222,13},
            "Caps A S D F G H J K L ; ' ↵".Split(' '),1.75,2.15);
        Row(3,new[]{160,90,88,67,86,66,78,77,188,190,191,38,161},
            "Shift Z X C V B N M , . / ↑ ⇧".Split(' '),2.1,1.8);
        // The bottom row includes a long space bar and dedicated arrow keys.
        int[] ids={162,91,164,32,165,163,37,40,39};
        string[] labels={"Ctrl","Win","Alt","Space","Alt","Ctrl","←","↓","→"};
        double[] widths={31,27,26,111,26,30,23,23,23};
        double x=423;
        for(int i=0;i<ids.Length;i++){
            double w=widths[i];int id=ids[i];
            var cap=new Cap{id=id,label=labels[i],center=new Point(x-w/2,371),width=w-2.3,special=id!=32};
            caps.Add(cap);at[id]=cap;names[id]=labels[i];x-=w;
        }
        names[8]="Backspace";names[13]="Enter";names[20]="Caps Lock";names[161]="Shift";
        Share(92,91,"Win");Share(93,163,"Menu");Share(192,27,"\u0060");
        for(int i=0;i<10;i++)Share(96+i,48+i,"Num "+i);
        Share(106,56,"Num *");Share(107,187,"Num +");Share(109,189,"Num -");
        Share(110,190,"Num .");Share(111,191,"Num /");Share(144,27,"Num Lock");
        for(int i=0;i<24;i++)Share(112+i,caps[1+i%12].id,"F"+(i+1));
        Share(45,8,"Ins");Share(46,8,"Del");Share(36,37,"Home");Share(35,39,"End");
        Share(33,38,"PgUp");Share(34,40,"PgDn");Share(44,8,"PrtSc");
        Share(145,27,"Scroll");Share(19,27,"Pause");
        // Resolve combinations in modifier-first order even in a single frame.
        buttons.AddRange(mods);
        for(int i=1;i<256;i++)if(at[i]!=null&&Array.IndexOf(mods,i)<0)buttons.Add(i);
    }
    public static int Nearest(Point p){
        int best=0;double distance=double.MaxValue;
        foreach(Cap cap in caps){
            Vector d=p-cap.center;
            d.X=Math.Max(0,Math.Abs(d.X)-cap.width*.5);
            if(d.LengthSquared<distance){best=cap.id;distance=d.LengthSquared;}
        }
        return best;
    }
    public static void Check(){
        if(at[32].center.Y>=at['Z'].center.Y||at['Q'].center.X<=at['P'].center.X)
            throw new Exception("Board orientation");
        foreach(var cap in caps)
            if(!Board.Contains(cap.center)||Nearest(cap.center)!=cap.id)throw new Exception("Board hit test");
        foreach(int offset in new[]{-52,52})
            if(Nearest(at[32].center+new Vector(offset,0))!=32)throw new Exception("Spacebar");
        for(int i='A';i<='Z';i++)if(at[i].label!=((char)i).ToString())throw new Exception("Letter mapping");
        for(int i=0;i<10;i++)if(at[48+i]!=at[96+i])throw new Exception("Number mapping");
    }
}

// Transient display state only. A released cap fades; no queue or input history.
sealed class KeyLights {
    readonly bool[] held=new bool[256];
    readonly double[] until=new double[256];
    public bool Held(int id){return held[id];}
    int active;
    string caption="";
    double captionUntil;
    DrawingGroup badge;
    public string Caption { get{return caption;} }
    public void Reset(){
        Array.Clear(held,0,held.Length);Array.Clear(until,0,until.Length);
        caption="";captionUntil=0;active=0;badge=null;
    }
    public bool Change(int id,bool down,double now){
        if(id<=0||id>=256||KeyLayout.at[id]==null||held[id]==down)return false;
        held[id]=down;
        if(down)Flash(id,now);
        else{
            until[id]=now+.21;
            if(id==active)captionUntil=now+.33;
        }
        return down;
    }
    public void Flash(int id,double now){
        active=id;until[id]=now+.33;captionUntil=now+.43;
        var pieces=new List<string>();
        foreach(int mod in KeyLayout.mods)if(held[mod]&&mod!=id&&!pieces.Contains(KeyLayout.names[mod]))
            pieces.Add(KeyLayout.names[mod]);
        if(!pieces.Contains(KeyLayout.names[id]))pieces.Add(KeyLayout.names[id]);
        caption=string.Join(" + ",pieces.ToArray());badge=null;
    }
    public void DrawCaps(DrawingContext dc,double time){
        for(int i=1;i<256;i++){
            if(!held[i]&&until[i]<=time)continue;
            var c=KeyLayout.at[i];Point p=c.center;
            dc.PushOpacity(held[i]?1:Scene.Smooth((until[i]-time)/.14));
            Art.Box(dc,"#ffaf3c",Art.P("#fff09a",2.3),p.X-c.width*.5,p.Y-7,c.width,17,4);
            dc.PushTransform(new RotateTransform(180,p.X,p.Y+1));
            string legend=c.id==i?c.label:KeyLayout.names[i];
            if(legend.StartsWith("Num "))legend=legend.Substring(4);
            Art.Text(dc,legend,"#64330d",Math.Min(12,(c.width-2)*1.44/legend.Length),p.X,p.Y+1);
            dc.Pop();dc.Pop();
        }
    }
    public void DrawBadge(DrawingContext dc,double time,bool girl){
        if(active==0)return;
        if(!held[active]&&captionUntil<=time){caption="";active=0;badge=null;return;}
        if(badge==null){
            badge=Art.Group(d=>{
                var text=new FormattedText(caption,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                    new Typeface("Segoe UI Bold"),23,Art.B("#fffaf1"),1);
                double w=Math.Max(46,text.Width+26);
                Art.Box(d,"#442b1609",null,-w/2,-14,w,34,13);
                Art.Box(d,girl?"#a04764":"#25675e",Art.P("#fff5df",2.6),-w/2,-17,w,34,13);
                d.DrawText(text,new Point(-text.Width/2,-text.Height/2-1));
            });
        }
        double alpha=held[active]?1:Scene.Smooth((captionUntil-time)/.12);
        double margin=badge.Bounds.Width/2+4;
        double x=Math.Max(KeyLayout.Board.Left+margin,Math.Min(KeyLayout.Board.Right-margin,KeyLayout.at[active].center.X));
        dc.PushOpacity(alpha);Art.Place(dc,badge,x,480,0,.94+.06*alpha);dc.Pop();
    }
}
