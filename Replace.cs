using System;
using System.IO;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows.Forms;

static class Replace
{
    internal static string Hash(string file) {
        using(var stream=File.OpenRead(file))
        using(var sha=SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
    }

    internal static void Install(string target,string staged,string digest,Action start) {
        if(Hash(staged)!=digest)throw new InvalidDataException("校验失败，未安装更新。");
        string backup=target+".bak";
        File.Replace(staged,target,backup);
        try { start(); }
        catch { File.Replace(backup,target,null); throw; }
    }
#if HELPER
    [STAThread]
    static void Main(string[] args) {
        try {
            if(args.Length!=3)return;
            string target=args[0], staged=target+".new";
            int pid=int.Parse(args[1]);
            try {
                using(var process=Process.GetProcessById(pid)) {
                    if(!String.Equals(process.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase))return;
                    if(!process.WaitForExit(30000))throw new IOException("请关闭桌宠后重试。");
                }
            }catch(ArgumentException) { /* The original process already exited. */ }
            Install(target,staged,args[2],delegate { Process.Start(target,"--panel"); });
        } catch(Exception e) { MessageBox.Show("更新失败，请重新打开桌宠。\n"+e.Message,"天素罗"); }
    }
#endif
}
