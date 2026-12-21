using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.Media;
using Windows.Media.Control;

// Query playback state and peak levels off the dispatcher.
// Missing WinRT types on older Windows builds must not prevent app startup.
sealed class MusicMonitor {
    Task<bool> pending;
    double next,lastSound=-10,started;
    bool playing;
    public bool Poll(double now,bool enabled){
        if(!enabled){
            Sample(false);
            playing=false;lastSound=-10;next=0;started=-10;
            if(pending!=null&&pending.IsCompleted)pending=null;
            return false;
        }
        if(pending!=null&&pending.IsCompleted){
            if(pending.Status==TaskStatus.RanToCompletion&&pending.Result&&now-started<4){
                playing=true;lastSound=now;
            }else if(now-lastSound>1.8)playing=false;
            pending=null;
        }
        if(pending==null&&now>=next){
            next=now+1;started=now;
            pending=Task.Run((Func<bool>)Read);
        }
        return playing&&now-lastSound<4;
    }

    // Consume the maximum since the last animation frame, so brief attacks
    // survive a delayed UI tick. Only the worker owns the COM meter.
    volatile bool listening;
    Task sampler;
    float peak;
    public float Sample(bool active){
        listening=active;
        if(active&&(sampler==null||sampler.IsCompleted))
            sampler=Task.Run((Action)SampleLoop);
        return System.Threading.Interlocked.Exchange(ref peak,0);
    }
    void SampleLoop(){
        while(listening){
            try{
                using(var meter=Output.Open(null)){
                    // Rebind periodically in case the player or output changes.
                    for(int i=0;listening&&i<180;i++){
                        float level=meter.Level();
                        float seen;
                        do{
                            seen=System.Threading.Volatile.Read(ref peak);
                            if(level<=seen)break;
                        }while(System.Threading.Interlocked.CompareExchange(ref peak,level,seen)!=seen);
                        System.Threading.Thread.Sleep(20);
                    }
                }
            }catch(Exception){
                // Headphones unplugged, device unavailable, or no meter.
                for(int i=0;listening&&i<10;i++)System.Threading.Thread.Sleep(100);
            }
        }
    }

    static bool IsPlayer(string name){
        switch(name.ToLowerInvariant()){
            case "cloudmusic":case "cloudmusic_web":case "orpheus":
            case "qqmusic":case "qqmusicexternal":case "kugou":case "kwmusic":
            case "spotify":case "applemusic":case "itunes":case "foobar2000":
            case "musicbee":case "aimp":case "lx-music-desktop":case "yesplaymusic":
                return true;
            default:return false;
        }
    }
    static bool IsSong(string app,bool music,bool video){
        string id=app.ToLowerInvariant();
        if(video||id.Contains("bilibili")||id.Contains("哔哩哔哩")||id.Contains("chatgpt")||
           id.Contains("douyin")||id.Contains("抖音")||id.Contains("tencentvideo"))return false;
        return music||IsPlayer(System.IO.Path.GetFileNameWithoutExtension(app));
    }
    static bool Read(){
        var reported=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try{if(Sessions.Playing(reported))return true;}catch(Exception){/* No session API. */}
        try{return Output.AudioActive(reported);}catch(Exception){return false;}
    }
    static class Sessions {
        public static bool Playing(HashSet<string> reported){
            // Take a fresh snapshot. A cached manager can omit newly opened players.
            var request=GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            for(int i=0;i<40&&request.Status==Windows.Foundation.AsyncStatus.Started;i++)
                System.Threading.Thread.Sleep(25);
            if(request.Status==Windows.Foundation.AsyncStatus.Started){request.Cancel();return false;}
            var manager=request.GetResults();
            foreach(var session in manager.GetSessions()){
                try{
                    string app=session.SourceAppUserModelId;
                    var info=session.GetPlaybackInfo();
                    if(info==null||String.IsNullOrEmpty(app))continue;
                    if(info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing&&
                        IsSong(app,info.PlaybackType==MediaPlaybackType.Music,info.PlaybackType==MediaPlaybackType.Video))
                        return true;
                    reported.Add(System.IO.Path.GetFileNameWithoutExtension(app));
                }catch(COMException){/* Player closed during enumeration. */}
            }
            return false;
        }
    }
    // For desktop players without transport controls, query the default output's
    // per-session peak meter. No audio buffers, song titles or microphones.
    sealed class Output : IDisposable {
        readonly IMeter meter;
        Output(IMeter value){meter=value;}
        public void Dispose(){Release(meter);}
        public float Level(){float level;meter.GetPeakValue(out level);return level;}

        [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class Devices {}
        [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevices {
            void EnumAudioEndpoints();
            void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
        }
        [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice {
            void Activate(ref Guid iid,int context,IntPtr activation,[MarshalAs(UnmanagedType.IUnknown)]out object instance);
        }
        [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IManager {
            void GetAudioSessionControl(); void GetSimpleAudioVolume();
            void GetSessionEnumerator(out IEnumeration sessions);
        }
        [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEnumeration {
            void GetCount(out int count);
            void GetSession(int index,[MarshalAs(UnmanagedType.IUnknown)]out object session);
        }
        [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IControl {
            void GetState(out int state);
            void GetDisplayName();void SetDisplayName();void GetIconPath();void SetIconPath();
            void GetGroupingParam();void SetGroupingParam();void RegisterAudioSessionNotification();
            void UnregisterAudioSessionNotification();void GetSessionIdentifier();void GetSessionInstanceIdentifier();
            void GetProcessId(out uint pid);
        }
        [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMeter {void GetPeakValue(out float value);}
        static void Release(object obj){if(obj!=null)Marshal.ReleaseComObject(obj);}
        public static bool AudioActive(HashSet<string> reported){
            using(var source=Open(reported))return source!=null;
        }
        // Detection requires sound from a known player. Once a music session
        // is confirmed, prefer its meter and fall back to the output mix.
        public static Output Open(HashSet<string> reported){
            var devices=(IDevices)new Devices();
            IDevice device=null;object mgr=null;IEnumeration sessions=null;
            try{
                devices.GetDefaultAudioEndpoint(0,1,out device);
                Guid iid=typeof(IManager).GUID;
                device.Activate(ref iid,23,IntPtr.Zero,out mgr);
                ((IManager)mgr).GetSessionEnumerator(out sessions);
                int count;sessions.GetCount(out count);
                for(int i=0;i<count;i++){
                    object session=null;
                    try{
                        sessions.GetSession(i,out session);
                        var control=(IControl)session;
                        int state;control.GetState(out state);if(state!=1)continue;
                        uint pid;control.GetProcessId(out pid);if(pid==0)continue;
                        string name;
                        using(var p=Process.GetProcessById((int)pid))name=p.ProcessName;
                        if(!IsPlayer(name)||(reported!=null&&reported.Contains(name)))continue;
                        float peak;((IMeter)session).GetPeakValue(out peak);
                        if(peak>.0001f){
                            var source=new Output((IMeter)session);
                            session=null; // transfer ownership to source
                            return source;
                        }
                    }catch(COMException){}catch(ArgumentException){}catch(InvalidOperationException){}catch(InvalidCastException){}
                    finally{Release(session);}
                }
                if(reported!=null)return null;
                object mix;
                iid=typeof(IMeter).GUID;
                device.Activate(ref iid,23,IntPtr.Zero,out mix);
                return new Output((IMeter)mix);
            }finally{Release(sessions);Release(mgr);Release(device);Release(devices);}
        }
    }
    public static string Next(string action,bool automatic,bool playing,bool free){
        if(action=="listen")return playing&&free?null:"";
        if(playing&&free&&(action==""||automatic))return "listen";
        return null;
    }
    public static void Check(){
        MusicMotion.Check();
        if(!IsSong("cloudmusic.exe",false,false)||!IsSong("Player",true,false)||
           IsSong("Player",false,true)||IsSong("ChatGPT.exe",true,false)||
           Next("",false,true,true)!="listen"||Next("sleep",true,true,true)!="listen"||
           Next("sleep",false,true,true)!=null||Next("cookie",false,true,true)!=null||
           Next("listen",false,false,true)!=""||Next("listen",false,true,false)!=""||
           Next("listen",false,true,true)!=null||Next("",false,true,false)!=null)
            throw new Exception("Music activation");
    }
}

// Drive a short nod from a rise above the recent level, not absolute volume.
// Keep the sway continuous across beats and only change gestures after a phrase.
sealed class MusicMotion {
    public enum Gesture { Hear, Sing, Bounce }
    public Gesture Pose {get;private set;}
    public double Sway {get;private set;}
    public double Nod {get;private set;}
    public double Energy {get;private set;}
    public double Notes {get;private set;}
    double average,previous,phase,last,changed,period=.65,beat=-2,strength;
    int hits;
    public void Step(double age,double level){
        double dt=Math.Min(.12,Math.Max(0,age-last));
        last=age;
        average+=(level-average)*(1-Math.Exp(-dt/.64));
        double rise=(level-previous)/Math.Max(.0003,average);
        previous=level;
        double gap=age-beat;
        bool attack=gap>.23&&level>.0003&&level>average*1.1&&rise>.12;
        if(attack){
            if(gap<1.1)period+=.28*(Math.Max(.32,gap)-period);
            strength=.45+.55*Scene.Clamp(rise);
            beat=age;hits++;
        }
        double elapsed=age-beat;
        if(elapsed>1.6)period+=(.75-period)*dt;
        double drive=Scene.Clamp(level/Math.Max(.0003,average*1.6));
        Energy+=(drive-Energy)*(1-Math.Exp(-dt/.32));
        phase+=Math.PI*dt/period;
        Sway=Math.Sin(phase);
        Nod=strength*Scene.Smooth(elapsed/.07)*(1-Scene.Smooth((elapsed-.07)/.22));
        Notes+=dt*(.46+.32*Energy+.26*Nod);
        double held=age-changed;
        if((attack&&hits>=4&&held>=1.45)||held>3.65){
            if(Pose==Gesture.Hear)Pose=Gesture.Sing;
            else if(Pose==Gesture.Sing&&elapsed<1.5)Pose=Gesture.Bounce;
            else Pose=Gesture.Hear;
            changed=age;hits=0;
        }
    }
    public static void Check(){
        var steady=new MusicMotion();
        var pulse=new MusicMotion();
        int gestures=0;
        for(int i=0;i<250;i++){
            double age=i*.04;
            steady.Step(age,.1);
            pulse.Step(age,i%10==0?.32:.05);
            gestures|=1<<(int)pulse.Pose;
            if(i==62&&(pulse.Nod<.8||steady.Nod>.01))throw new Exception("Music accents");
        }
        if(gestures!=7||pulse.period>.46||steady.period<.7)throw new Exception("Music movement");
    }
}
