using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

// The pair shares one diary. Only the current day's counts, lifetime bond
// and recurring personal goals survive a restart.
sealed class DailyTasks {
    internal sealed class Goal {
        public readonly string Id,Name,Verb;
        public readonly int Target;
        public int Count;
        public bool Rewarded;
        public bool Done {get{return Count==Target;}}
        public Goal(string id,string name,int target,string verb){
            Id=id;Name=name;Target=target;Verb=verb;
        }
    }
    public readonly List<Goal> Pets=new List<Goal>{
        new Goal("pet","摸摸头",2,"摸一摸"),
        new Goal("cookie","喂小饼干",1,"喂一块"),
        new Goal("five","和我击掌",2,"击个掌"),
        new Goal("relay","抱抱换班",1,"换班"),
        new Goal("game","小游戏累计得分",5,"去玩")
    };
    public readonly List<Goal> Mine=new List<Goal>();
    readonly string path;
    readonly Func<DateTime> clock;
    public DateTime Day {get;private set;}
    public int Bond {get;private set;}
    public int Level {get{return 1+Bond/100;}}
    public int Total {get{return Pets.Count+Mine.Count;}}
    public int Done {get{return Pets.FindAll(g=>g.Done).Count+Mine.FindAll(g=>g.Done).Count;}}
    public double Progress {
        get {
            double value=0;
            foreach(var g in Pets)value+=(double)g.Count/g.Target;
            foreach(var g in Mine)value+=(double)g.Count/g.Target;
            return value/Total;
        }
    }
    public bool SaveError {get;private set;}
    public event Action<string> Changed;
    public DailyTasks(string file,Func<DateTime> now){
        path=file;clock=now;Day=clock().Date;
        if(file!=null&&File.Exists(file))Load();
    }
    public void Refresh(){
        DateTime today=clock().Date;
        if(today==Day)return;
        Day=today;
        foreach(var g in Pets){g.Count=0;g.Rewarded=false;}
        foreach(var g in Mine){g.Count=0;g.Rewarded=false;}
        Commit("");
    }
    public bool Add(string name,int target){
        Refresh();
        name=name.Trim();
        if(name.Length==0||name.Length>30||target<1||target>99||Mine.Exists(g=>g.Name==name))return false;
        Mine.Add(new Goal("",name,target,"打卡"));
        Commit("");return true;
    }
    public void Remove(Goal goal){
        Refresh();
        if(Mine.Remove(goal))Commit("");
    }
    public void Record(string id,int amount=1){
        Refresh();
        var goal=Pets.Find(g=>g.Id==id);
        if(goal!=null&&amount>0)Change(goal,amount);
    }
    public void Mark(Goal goal,int step){
        Refresh();
        if(Mine.Contains(goal))Change(goal,step);
    }
    void Change(Goal g,int step){
        int next=Math.Min(g.Target,Math.Max(0,g.Count+step));
        if(next==g.Count)return;
        g.Count=next;
        string message="";
        if(g.Done&&!g.Rewarded){
            g.Rewarded=true;
            Bond+=10;
            message=Bond%100==0?"升级啦！  Lv. "+Level:Done==Total?"今日全完成！  亲密度 +10":"亲密度 +10";
        }
        Commit(message);
    }
    // A complete snapshot is swapped in at once. Names can contain punctuation.
    void Commit(string message){
        if(path!=null){
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var lines=new List<string>{Day.ToString("yyyyMMdd",CultureInfo.InvariantCulture),Bond.ToString()};
                foreach(var g in Pets)lines.Add(g.Id+" "+g.Count);
                foreach(var g in Mine)lines.Add("custom "+g.Target+" "+g.Count+" "+(g.Rewarded?1:0)+" "+
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(g.Name)));
                string tmp=path+".tmp";
                File.WriteAllLines(tmp,lines);
                if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
                SaveError=false;
            }catch(IOException){SaveError=true;}catch(UnauthorizedAccessException){SaveError=true;}
        }
        if(Changed!=null)Changed(message);
    }
    void Load(){
        try{
            var lines=File.ReadAllLines(path);
            int xp;
            if(lines.Length<2||!int.TryParse(lines[1],out xp)||xp<0||xp>1000000000)return;
            Bond=xp;
            bool same=lines[0]==Day.ToString("yyyyMMdd",CultureInfo.InvariantCulture);
            for(int i=2;i<lines.Length;i++){
                var parts=lines[i].Split(' ');
                int n,goal;
                if(parts.Length==5&&parts[0]=="custom"){
                    if(!int.TryParse(parts[1],out goal)||goal<1||goal>99||!int.TryParse(parts[2],out n))continue;
                    string name;
                    try{name=Encoding.UTF8.GetString(Convert.FromBase64String(parts[4]));}
                    catch(FormatException){continue;}
                    if(name.Length==0||name.Length>30)continue;
                    var item=new Goal("",name,goal,"打卡");
                    if(same){item.Count=Math.Max(0,Math.Min(goal,n));item.Rewarded=item.Done||parts[3]=="1";}
                    Mine.Add(item);
                }else if(same&&parts.Length==2&&int.TryParse(parts[1],out n)){
                    var item=Pets.Find(g=>g.Id==parts[0]);
                    if(item!=null){item.Count=Math.Max(0,Math.Min(item.Target,n));item.Rewarded=item.Done;}
                }
            }
        }catch(IOException){SaveError=true;}catch(UnauthorizedAccessException){SaveError=true;}
    }
    public static void Check(){
        var day=new DateTime(2026,12,31);
        string file=Path.Combine(Path.GetTempPath(),"lulu-test-"+Guid.NewGuid()+".txt");
        try{
            var tasks=new DailyTasks(file,()=>day);
            tasks.Record("pet");tasks.Record("game",3);
            if(!tasks.Add("喝 水 · 早晚",2)||tasks.Add("喝 水 · 早晚",2)||tasks.Add("",0))throw new Exception("Goal creation");
            tasks.Mark(tasks.Mine[0],1);
            var next=new DailyTasks(file,()=>day);
            if(next.Pets[0].Count!=1||next.Mine[0].Count!=1||next.Mine[0].Name!="喝 水 · 早晚")throw new Exception("Daily save");
            next.Record("pet");next.Record("game",4);next.Record("game",2);
            next.Mark(next.Mine[0],1);next.Mark(next.Mine[0],-1);
            next=new DailyTasks(file,()=>day);
            next.Mark(next.Mine[0],1);
            if(next.Bond!=30||next.Done!=3||next.Total!=6||next.Progress!=.5)throw new Exception("Daily reward");
            day=day.AddDays(1);
            tasks=new DailyTasks(file,()=>day);
            if(tasks.Bond!=30||tasks.Done!=0||tasks.Total!=6||tasks.Progress!=0)throw new Exception("Daily restart");
            next.Refresh();
            if(next.Done!=0||next.Progress!=0||next.Bond!=30)throw new Exception("Daily rollover");
            foreach(var g in next.Pets)next.Record(g.Id,20);
            next.Mark(next.Mine[0],2);
            if(next.Done!=6||next.Progress!=1)throw new Exception("All tasks");
            next.Remove(next.Mine[0]);day=day.AddDays(1);next.Record("relay");
            if(next.Level!=2||next.Total!=5||next.Done!=1)throw new Exception("Daily level");
        }finally{File.Delete(file);File.Delete(file+".tmp");}
    }
}
