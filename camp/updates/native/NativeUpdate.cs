using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Diagnostics;

internal static class NativeUpdate {
    const string Channel = "@CHANNEL@";
    internal const int Current = @VERSION@;
    internal const int CheckIntervalMs = 30 * 1000;
    const string Base = "https://raw.githubusercontent.com/Stormynubee/Minehealth-Camp/camp-updates/native-";
    static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MinehealthCamp", "native", Channel);
    static readonly string Manifest = Path.Combine(Root, "current.txt");
    static Timer poll,watch;
    // The mapping exists only while Miso runs. A downloaded file can be newer
    // than the actual process, so never infer the running build from current.txt.
    static System.IO.MemoryMappedFiles.MemoryMappedFile companion;
    static void AnnounceCompanion() {
        try {
            companion=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(PairLock+".Miso",4);
            using(var view=companion.CreateViewAccessor()) view.Write(0,Current);
        } catch(Exception ex) { Trace.WriteLine(ex.Message); }
    }
    internal static int CompanionVersion() {
        try {
            using(var map=System.IO.MemoryMappedFiles.MemoryMappedFile.OpenExisting(PairLock+".Miso",System.IO.MemoryMappedFiles.MemoryMappedFileRights.Read))
            using(var view=map.CreateViewAccessor(0,4,System.IO.MemoryMappedFiles.MemoryMappedFileAccess.Read))
                return view.ReadInt32(0);
        } catch(Exception) { return 0; }
    }
    static long observed;
    static readonly string PairLock=@"Local\Minehealth.Desktop.Update."+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
    static int busy;
    internal static volatile int Pending;
    internal static volatile int Available;
    internal static bool Resuming { get; private set; }
    internal static bool InTray { get; private set; }
    static volatile object snapshot = new { current=Current, manual=true, phase="idle" };
    internal static object Status() { return snapshot; }
    static void Report(string phase,int target=0) {
        long timestamp = (DateTime.UtcNow.Ticks-621355968000000000L)/10000;
        Available = target>Current && (phase=="downloading" || phase=="ready") ? target : 0;
        Pending = phase=="ready" ? target : 0;
        snapshot = new { current=Current, manual=true, auto=true, phase, target, @checked=timestamp };
    }
    static string Hash(Stream input) {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
    }
    static int Verify(string[] fields) { return VerifyFor(Channel,fields); }
    static int VerifyFor(string channel,string[] fields) {
        int version;
        if (fields.Length != 4 || !int.TryParse(fields[0], out version) || version <= 0 ||
            fields[1].Length != 64 || fields[2].Length != 64) throw new InvalidDataException();
        var message = Encoding.UTF8.GetBytes("camp-native-1\n"+channel+"\n"+fields[0]+"\n"+fields[1]+"\n"+fields[2]);
        using (var rsa = new RSACryptoServiceProvider(new CspParameters(24))) {
            rsa.PersistKeyInCsp = false;
            rsa.FromXmlString("@XML@");
            if (!rsa.VerifyData(message, "SHA256", Convert.FromBase64String(fields[3]))) throw new InvalidDataException();
        }
        return version;
    }
    static byte[] Fetch(string suffix,int limit) { return FetchFor(Channel,suffix,limit); }
    static byte[] FetchFor(string channel,string suffix,int limit) {
        if (ServicePointManager.SecurityProtocol != 0) ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var request = (HttpWebRequest)WebRequest.Create(Base+channel+suffix);
        request.AllowAutoRedirect = false;
        request.Timeout = request.ReadWriteTimeout = limit<=4096 ? 15000 : 90000;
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
        return DecodeFor(Channel,fields,payload);
    }
    static byte[] DecodeFor(string channel,string[] fields,byte[] payload) {
        VerifyFor(channel,fields);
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
    // Each channel still authenticates its own manifest. Either running host
    // can prepare both packages, but only the owner decides when to restart.
    static int LocalVersion(string channel,string dir) {
        string file=Path.Combine(dir,"current.txt");
        if (!File.Exists(file)) return 0;
        try {
            var fields=File.ReadAllLines(file);
            int version=VerifyFor(channel,fields);
            string exe=Path.Combine(dir,channel+"-"+version+".exe");
            using (var input=File.OpenRead(exe)) return Hash(input)==fields[2]?version:0;
        } catch (Exception ex) { Trace.WriteLine(ex.Message);return 0; }
    }
    internal static string InstalledDesktop(bool pet) {
        string channel=pet?"miso":"windows";
        string dir=Path.Combine(Path.GetDirectoryName(Root),channel);
        int version=LocalVersion(channel,dir);
        return version==0?null:Path.Combine(dir,channel+"-"+version+".exe");
    }
    static void Stage(string channel) {
        bool own=channel==Channel;
        string dir=own?Root:Path.Combine(Path.GetDirectoryName(Root),channel);
        if (!own&&!Directory.Exists(dir)) return;
        string suffix=".txt?check="+DateTime.UtcNow.Ticks;
        var fields=Encoding.UTF8.GetString(FetchFor(channel,suffix,2048)).Split('\n');
        int version=VerifyFor(channel,fields);
        if (own&&version<=Current) return;
        if (version<=LocalVersion(channel,dir)) return;
        if (own) Report("downloading",version);
        var data=DecodeFor(channel,fields,FetchFor(channel,".bin?v="+fields[1],64*1024*1024));
        Directory.CreateDirectory(dir);
        Save(Path.Combine(dir,channel+"-"+version+".exe"),data);
        Save(Path.Combine(dir,"current.txt"),Encoding.UTF8.GetBytes(string.Join("\n",fields)));
    }
    static void RefreshLocal(bool failed) {
        long stamp=File.GetLastWriteTimeUtc(Manifest).Ticks;
        int version=LocalVersion(Channel,Root);
        if (version>Current) Report("ready",version);
        else Report(failed?"error":"current");
        observed=stamp;
    }
    static void NoticeInstall(object unused) {
        if (Interlocked.CompareExchange(ref busy,1,0)!=0) return;
        try {
            if (File.GetLastWriteTimeUtc(Manifest).Ticks!=observed) RefreshLocal(false);
        } catch (Exception ex) { Trace.WriteLine(ex.Message); }
        finally { Interlocked.Exchange(ref busy,0); }
    }
    static void Check(object manual) {
        if (Interlocked.CompareExchange(ref busy,1,0)!=0) return;
        bool failed=false;
        try {
            if (Pending==0) Report("checking");
            using(var gate=new Mutex(false,PairLock)) {
                bool owns;
                try { owns=gate.WaitOne(0); } catch(AbandonedMutexException) { owns=true; }
                if (owns) {
                    try {
                        foreach(string channel in new[]{Channel,Channel=="windows"?"miso":"windows"}) {
                            try { Stage(channel); }
                            catch(Exception ex) { failed=true;Trace.WriteLine(ex.Message); }
                        }
                    } finally { gate.ReleaseMutex(); }
                }
            }
        } catch(Exception ex) { failed=true;Trace.WriteLine(ex.Message); }
        finally {
            // A failed network check must never discard a verified pending update.
            try { RefreshLocal(failed); }
            catch(Exception ex) { failed=true;Trace.WriteLine(ex.Message); }
            if (failed&&poll!=null) poll.Change(CheckIntervalMs,CheckIntervalMs);
            Interlocked.Exchange(ref busy,0);
        }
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
        poll.Change(CheckIntervalMs,CheckIntervalMs);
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
        if (Channel.Equals("miso")) AnnounceCompanion();
        watch = new Timer(NoticeInstall,null,500,3000);
        poll = new Timer(Check,null,1500,CheckIntervalMs);
        GC.KeepAlive(watch);
        return false;
    }
}
