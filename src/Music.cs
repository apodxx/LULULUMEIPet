using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.Media;
using Windows.Media.Control;

// Sample off the dispatcher. Only the playback flag crosses into the scene.
// Missing WinRT types on older Windows builds must not prevent app startup.
sealed class MusicMonitor {
    Task<bool> pending;
    double next,lastSound=-10,started;
    bool playing;
    public bool Poll(double now,bool enabled){
        if(!enabled){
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
    static class Output {
        [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class Devices {}
        [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevices {
            void EnumAudioEndpoints();
            void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
        }
        [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice {
            void Activate(ref Guid iid,int context,IntPtr activation,out IManager manager);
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
            var devices=(IDevices)new Devices();
            IDevice device=null;IManager mgr=null;IEnumeration sessions=null;
            try{
                devices.GetDefaultAudioEndpoint(0,1,out device);
                Guid iid=typeof(IManager).GUID;
                device.Activate(ref iid,23,IntPtr.Zero,out mgr);
                mgr.GetSessionEnumerator(out sessions);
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
                        if(reported.Contains(name)||!IsPlayer(name))continue;
                        float peak;((IMeter)session).GetPeakValue(out peak);
                        if(peak>.0001f)return true;
                    }catch(COMException){}catch(ArgumentException){}catch(InvalidOperationException){}catch(InvalidCastException){}
                    finally{Release(session);}
                }
                return false;
            }finally{Release(sessions);Release(mgr);Release(device);Release(devices);}
        }
    }
    public static string Next(string action,bool automatic,bool playing,bool free){
        if(action=="listen")return playing&&free?null:"";
        if(playing&&free&&(action==""||automatic))return "listen";
        return null;
    }
    public static void Check(){
        if(!IsSong("cloudmusic.exe",false,false)||!IsSong("Player",true,false)||
           IsSong("Player",false,true)||IsSong("ChatGPT.exe",true,false)||
           Next("",false,true,true)!="listen"||Next("sleep",true,true,true)!="listen"||
           Next("sleep",false,true,true)!=null||Next("cookie",false,true,true)!=null||
           Next("listen",false,false,true)!=""||Next("listen",false,true,false)!=""||
           Next("listen",false,true,true)!=null||Next("",false,true,false)!=null)
            throw new Exception("Music activation");
    }
}
