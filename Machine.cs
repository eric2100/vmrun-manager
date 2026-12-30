using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

sealed class Machine {
    public readonly string FilePath, Name, Cpu, Memory, Os;
    public readonly int Port;
    public readonly bool Encrypted;
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"VMware\VMware Workstation");
    public static readonly string Viewer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"uvnc\UltraVNC\vncviewer.exe");
    public Machine(string path, IEnumerable<string> lines) {
        FilePath = path;
        var data = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines) {
            int split = line.IndexOf('=');
            if (split <= 0) continue;
            string key = line.Substring(0,split).Trim();
            if (key.StartsWith("encryption.",StringComparison.OrdinalIgnoreCase)) {
                Encrypted = true;
                continue;
            }
            data[key] = line.Substring(split+1).Trim().Trim('"');
        }
        Func<string,string,string> read = (key, fallback) => data.ContainsKey(key) ? data[key] : fallback;
        Name = read("displayName",Path.GetFileNameWithoutExtension(path));
        Cpu = read("numvcpus","1");
        int mb;
        Memory = !int.TryParse(read("memsize",""),out mb) ? Lang.T("未知") :
            (mb % 1024 == 0 ? (mb/1024)+" GB" : mb+" MB");
        Os = read("guestOS",Lang.T("未知系統")).Replace("windows11-64","Windows 11").Replace("windows10-64","Windows 10");
        int port;
        if (read("RemoteDisplay.vnc.enabled","").Equals("TRUE",StringComparison.OrdinalIgnoreCase)
            && read("RemoteDisplay.vnc.ip","")=="127.0.0.1"
            && int.TryParse(read("RemoteDisplay.vnc.port",""),out port) && port>=1024 && port<=65535)
            Port = port;
    }
    public static Machine Load(string path) {
        if (!Path.IsPathRooted(path) || !path.EndsWith(".vmx",StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException(Lang.T("請選擇 VMX 檔案。"));
        return new Machine(path,File.ReadLines(path));
    }
    public static bool Running(string path,string output) {
        return output.Split('\n').Any(line=>line.Trim().Equals(path,StringComparison.OrdinalIgnoreCase));
    }
    public static string Quote(string path) {
        if (path.IndexOfAny(new[]{'"','\r','\n','\0'})>=0) throw new ArgumentException(Lang.T("路徑有誤"));
        return "\""+path+"\"";
    }
    public static string Command(string verb,string path) {
        string suffix;
        switch(verb) {
            case "start": suffix=" nogui"; break;
            case "stop": case "reset": suffix=" soft"; break;
            case "pause": case "unpause": suffix=""; break;
            default: throw new ArgumentException(Lang.T("不支援的操作"));
        }
        return "-T ws "+verb+" "+Quote(path)+suffix;
    }
}
