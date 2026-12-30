using System;
using System.Linq;
using System.IO;
using System.Reflection;
class TestFeed {
    static object Call(string name, params object[] args) {
        return typeof(NativeUpdate).GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);
    }
    static void Reject(string[] fields,byte[] data) {
        try { Call("Decode",fields,data); }
        catch (TargetInvocationException ex) { if (ex.InnerException is InvalidDataException) return; throw; }
        throw new Exception("Unverified package accepted");
    }
    static void Main(string[] args) {
        if (TimeSpan.FromMilliseconds(NativeUpdate.CheckIntervalMs) != TimeSpan.FromSeconds(30))
            throw new Exception("Expected a 30-second update interval");
        string prefix="feed/native-"+args[0];
        var fields=File.ReadAllLines(prefix+".txt");
        byte[] data=File.ReadAllBytes(prefix+".bin");
        if (!File.ReadAllBytes(args[1]).SequenceEqual((byte[])Call("Decode",fields,data))) throw new Exception("Mismatch");
        if(args.Length==3 && !File.ReadAllBytes(prefix+".txt").SequenceEqual((byte[])Call("Fetch",".txt?check="+DateTime.UtcNow.Ticks,2048)))
            throw new Exception("Manifest differs");
        data[0]^=1;
        Reject(fields,data);
        fields[0]="99999";
        Reject(fields,data);
        Console.WriteLine(args[0]+" signature, decryption and tamper checks passed");
    }
}
