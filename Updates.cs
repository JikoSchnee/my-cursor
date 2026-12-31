using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Forms;
using System.Web.Script.Serialization;

[assembly:System.Reflection.AssemblyVersion("0.0.0.0")]

sealed partial class ConsoleWindow {
    const string Repository="JikoSchnee/my-cursor";
    const string Home="https://github.com/"+Repository;
    static readonly Version Installed=typeof(ConsoleWindow).Assembly.GetName().Version;
    static Task<ReleaseInfo> pending;
    static DateTime lastCheck;
    ReleaseInfo release;
    Version available;
    string status=Repository;
    bool installing;

    sealed class Asset { public string name {get;set;} public string digest {get;set;} }
    sealed class Latest { public string tag_name {get;set;} public Asset[] assets {get;set;} }
    sealed class ReleaseInfo { public Version version; public string digest; }
    static Version Newer(string tag) {
        Version v;
        if(String.IsNullOrEmpty(tag)||!Version.TryParse(tag.Substring(1),out v)||v.Build<0||tag!="v"+v.ToString(3))return null;
        return v>Installed?v:null;
    }
    static WebClient Client(){
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var web=new WebClient();web.Headers["User-Agent"]="my-cursor/"+Installed.ToString(3);return web;
    }
    static async Task<ReleaseInfo> ReadLatest(){
        using(var client=Client()) {
            var json=await client.DownloadStringTaskAsync("https://api.github.com/repos/"+Repository+"/releases/latest");
            Latest latest=new JavaScriptSerializer().Deserialize<Latest>(json);
            Version version=Newer(latest.tag_name);
            if(version==null)return null;
            foreach(Asset a in latest.assets) {
                if(a.name=="Cry.exe" && a.digest!=null && a.digest.StartsWith("sha256:") && a.digest.Length==71)
                    return new ReleaseInfo{version=version,digest=a.digest.Substring(7)};
            }
            throw new InvalidDataException("缺少更新文件或校验值");
        }
    }
    internal static async void CheckAtStartup(){
        try {await LatestTask();}catch(Exception) { /* Offline startup is supported. */ }
    }
    static Task<ReleaseInfo> LatestTask(){
        if(pending==null||DateTime.UtcNow-lastCheck>TimeSpan.FromHours(6)||
           (pending.IsFaulted&&DateTime.UtcNow-lastCheck>TimeSpan.FromMinutes(1))){
            lastCheck=DateTime.UtcNow;pending=ReadLatest();
        }
        return pending;
    }
    async void CheckRelease(){
        try {
            release=await LatestTask();
            available=release==null?null:release.version;
            status=available==null?Repository:"点击更新至 v"+available.ToString(3);
        }catch(Exception){status="检查更新失败，点击查看仓库";}
        if(!IsDisposed)Invalidate();
    }
    async void OpenGitHub(){
        if(installing)return;
        if(release==null){
            try{Process.Start(Home);}catch(System.ComponentModel.Win32Exception){MessageBox.Show(this,Home);}
            return;
        }
        ReleaseInfo update=release;
        string version="v"+update.version.ToString(3);
        if(MessageBox.Show(this,"下载并覆盖更新到 "+version+"？更新后自动重启，保留设置和旧版备份。","天素罗",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        installing=true;Invalidate();
        string target=Application.ExecutablePath, staged=target+".new";
        try {
            using(var client=Client())await client.DownloadFileTaskAsync(new Uri(Home+"/releases/download/"+version+"/Cry.exe"),staged);
            if(IsDisposed)return;
            if(await Task.Run(()=>Replace.Hash(staged))!=update.digest || System.Reflection.AssemblyName.GetAssemblyName(staged).Version!=update.version)
                throw new InvalidDataException("下载的版本或 SHA-256 不匹配");
            if(IsDisposed)return;
            string helper=Path.Combine(Path.GetDirectoryName(Preferences.FileName),"Update.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(helper));
            using(var source=typeof(ConsoleWindow).Assembly.GetManifestResourceStream("Update.exe"))
            using(var dest=File.Create(helper))source.CopyTo(dest);
            Process.Start(helper,"\""+target+"\" "+Process.GetCurrentProcess().Id+" "+update.digest);
            Application.ExitThread();
        }catch(Exception e){
            if(!IsDisposed)MessageBox.Show(this,"未能更新，当前版本仍可使用。\n"+e.Message,"天素罗");
        }finally {installing=false;if(!IsDisposed)Invalidate();}
    }
}
