using System;
using System.IO;
using System.Linq;

class Tests {
    static void Check(bool value, string reason) {
        if (!value) throw new Exception(reason);
    }
    public static void Main() {
        string path = @"D:\DemoVMs\LabVM.vmx";
        var vm = new Machine(path, new[] {
            "displayName = \"LabVM\"", "memsize = \"2048\"", "numvcpus = \"2\"",
            "guestOS = \"windows11-64\"", "encryption.keySafe = \"dummy\"",
            "RemoteDisplay.vnc.ip = \"127.0.0.1\"", "RemoteDisplay.vnc.port = \"5905\"",
            "RemoteDisplay.vnc.enabled = \"TRUE\"" });
        Check(vm.Encrypted && vm.Memory == "2 GB" && vm.Cpu == "2" && vm.Os == "Windows 11", "metadata");
        Check(vm.Port == 5905, "loopback");
        Check(new Machine(path, new[] {"RemoteDisplay.vnc.enabled = \"TRUE\"", "RemoteDisplay.vnc.port = \"5905\""}).Port == 0, "unsafe listener");
        Check(new Machine(path, new[] {"RemoteDisplay.vnc.enabled = \"TRUE\"", "RemoteDisplay.vnc.ip = \"127.0.0.1\"", "RemoteDisplay.vnc.port = \"99999\""}).Port == 0, "invalid port");
        Check(!Machine.Running(path, "Total running VMs: 1\r\n"+path+".old"), "prefix mismatch");
        Check(Machine.Running(path, "Total running VMs: 1\r\n"+path.ToUpperInvariant()+"\r\n"), "running");
        Check(Machine.Command("stop",path).EndsWith(" soft"), "safe shutdown");
        Check(Machine.Command("reset",path).EndsWith(" soft"), "safe reboot");
        Check(Machine.Command("start",path).EndsWith(" nogui"), "headless");
        try { Machine.Command("hard",path); throw new Exception("invalid command"); } catch (ArgumentException) {}
        try { Machine.Command("start","bad\".vmx"); throw new Exception("bad quote"); } catch (ArgumentException) {}
        Console.WriteLine("11 checks passed");
    }
}
