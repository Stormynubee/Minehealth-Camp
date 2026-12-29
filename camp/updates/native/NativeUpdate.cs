using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Diagnostics;

internal static class NativeUpdate {
    const string Channel = "@CHANNEL@";
    const int Current = @VERSION@;
    internal const int CheckIntervalMs = 15 * 60 * 1000;
    const string Base = "https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/camp-updates/native-";
    static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MinehealthCamp", "native", Channel);
    static readonly string Manifest = Path.Combine(Root, "current.txt");
    static Timer poll;
    static int busy;
    internal static volatile int Pending;
    internal static volatile bool Available;
    internal static bool Resuming { get; private set; }
    internal static bool InTray { get; private set; }
    static volatile object snapshot = new { current=Current, manual=true, phase="idle" };
    internal static object Status() { return snapshot; }
    static void Report(string phase,int target=0) {
        long timestamp = (DateTime.UtcNow.Ticks-621355968000000000L)/10000;
        Available = target>Current && (phase=="downloading" || phase=="ready");
        Pending = phase=="ready" ? target : 0;
        snapshot = new { current=Current, manual=true, auto=true, phase, target, @checked=timestamp };
    }
    static string Hash(Stream input) {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
    }
    static int Verify(string[] fields) {
        int version;
        if (fields.Length != 4 || !int.TryParse(fields[0], out version) || version <= 0 ||
            fields[1].Length != 64 || fields[2].Length != 64) throw new InvalidDataException();
        var message = Encoding.UTF8.GetBytes("camp-native-1\n"+Channel+"\n"+fields[0]+"\n"+fields[1]+"\n"+fields[2]);
        using (var rsa = new RSACryptoServiceProvider(new CspParameters(24))) {
            rsa.PersistKeyInCsp = false;
            rsa.FromXmlString("@XML@");
            if (!rsa.VerifyData(message, "SHA256", Convert.FromBase64String(fields[3]))) throw new InvalidDataException();
        }
        return version;
    }
    static byte[] Fetch(string suffix, int limit) {
        if (ServicePointManager.SecurityProtocol != 0) ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var request = (HttpWebRequest)WebRequest.Create(Base+Channel+suffix);
        request.AllowAutoRedirect = false;
        request.Timeout = request.ReadWriteTimeout = 90000;
        using (var response = (HttpWebResponse)request.GetResponse())
        using (var input = response.GetResponseStream())
        using (var output = new MemoryStream()) {
            if (response.StatusCode != HttpStatusCode.OK || response.ContentLength > limit) throw new InvalidDataException();
            var buffer = new byte[65536];
            int count;
            while ((count = input.Read(buffer,0,buffer.Length)) > 0) {
                if (output.Length+count > limit) throw new InvalidDataException();
                output.Write(buffer,0,count);
            }
            return output.ToArray();
        }
    }
    static byte[] Decode(string[] fields, byte[] payload) {
        Verify(fields);
        if (Hash(new MemoryStream(payload)) != fields[1]) throw new InvalidDataException();
        using (var aes = Aes.Create()) {
            var iv = new byte[16];
            Array.Copy(payload,iv,16);
            using (var decrypt = aes.CreateDecryptor(Convert.FromBase64String("@KEY@"),iv)) {
                var exe = decrypt.TransformFinalBlock(payload,16,payload.Length-16);
                if (Hash(new MemoryStream(exe)) != fields[2]) throw new InvalidDataException();
                return exe;
            }
        }
    }
    static void Save(string path, byte[] data) {
        string temp = path+"."+Guid.NewGuid().ToString("N");
        try {
            File.WriteAllBytes(temp,data);
            if (File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
        } finally { File.Delete(temp); }
    }
    static string Target(int version) { return Path.Combine(Root,Channel+"-"+version+".exe"); }
    internal static void Manual() {
        ThreadPool.QueueUserWorkItem(Check, true);
    }
    static void Check(object manual) {
        if (Interlocked.Exchange(ref busy,1)!=0) return;
        try {
            Report("checking");
            string suffix = object.Equals(manual,true) ? ".txt?check="+DateTime.UtcNow.Ticks : ".txt";
            string[] fields = Encoding.UTF8.GetString(Fetch(suffix,2048)).Split('\n');
            int version = Verify(fields);
            if (version <= Current) { Report("current"); return; }
            if (File.Exists(Manifest)) {
                try {
                var old = File.ReadAllLines(Manifest);
                if (Verify(old)>version) { Report("error"); return; }
                if (Verify(old)==version && File.Exists(Target(version)))
                    using (var f = File.OpenRead(Target(version))) if (Hash(f)==old[2]) { Report("ready",version); return; }
                } catch (Exception ex) { Trace.WriteLine(ex.Message); }
            }
            Report("downloading",version);
            byte[] data = Decode(fields,Fetch(".bin?v="+fields[1],64*1024*1024));
            Save(Target(version),data);
            Save(Manifest,Encoding.UTF8.GetBytes(string.Join("\n",fields)));
            Report("ready",version);
        } catch (Exception ex) { Report("error"); Trace.WriteLine(ex.Message); }
        finally { Interlocked.Exchange(ref busy,0); }
    }
    // The child waits before taking the single-instance mutex and opening the
    // WebView profile. A cold launch still works through the original shortcut.
    static bool Launch(int expected,string arguments) {
        if (!File.Exists(Manifest)) return false;
        var fields=File.ReadAllLines(Manifest);
        int version=Verify(fields);
        if (version<=Current || (expected!=0 && expected!=version)) return false;
        string path=Target(version);
        using (var file=File.OpenRead(path)) {
            if (Hash(file)!=fields[2]) throw new InvalidDataException();
            using (var child=Process.Start(new ProcessStartInfo(path,arguments) {
                UseShellExecute=false,WorkingDirectory=Root
            })) return child!=null;
        }
    }
    internal static bool Apply(int target,bool background) {
        if (target<=Current || target!=Pending || Interlocked.Exchange(ref busy,1)!=0) return false;
        try {
            string mode=background ? (Channel=="miso"?"--signin ":"--tray ") : "";
            if (Launch(target,mode+"--after-update "+Process.GetCurrentProcess().Id)) {
                Report("installing",target);
                return true;
            }
        } catch (Exception ex) { Trace.WriteLine(ex.Message); }
        Report("error",target);
        Interlocked.Exchange(ref busy,0);
        poll.Change(300000,CheckIntervalMs);
        return false;
    }
    static bool WaitForPrevious(string[] args) {
        int i=Array.IndexOf(args,"--after-update"),id;
        if (i<0) return true;
        if (i+1>=args.Length || !int.TryParse(args[i+1],out id) || id<=0) return false;
        Resuming=true;
        InTray=Array.IndexOf(args,"--tray")>=0;
        try {
            using (var parent=Process.GetProcessById(id)) return parent.WaitForExit(30000);
        } catch (ArgumentException) { return true; } // Already exited.
        catch (InvalidOperationException) { return true; }
        catch (Exception e) { Trace.WriteLine(e.Message); return false; }
    }
    internal static bool Start(bool signIn) {
        if (!WaitForPrevious(Environment.GetCommandLineArgs())) return true;
        try {
            Directory.CreateDirectory(Root);
            if (Launch(0,signIn?"--signin":"")) return true;
        } catch (Exception ex) { Trace.WriteLine(ex.Message); }
        poll = new Timer(Check,null,1500,CheckIntervalMs);
        return false;
    }
}
