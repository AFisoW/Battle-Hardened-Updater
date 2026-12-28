// Exercise the actual Windows assembly without opening a window or loading game code.
using System.Reflection;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

var app = Assembly.LoadFile(Path.GetFullPath(args[0]));
Type T(string name) => app.GetType("BH."+name,true);
object Call(string type,string method,params object[] p) =>
    T(type).GetMethod(method,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,p);
object Field(object o,string name) => o.GetType().GetField(name).GetValue(o);
int checks = 0;
void Check(bool ok,string label) {
    if(!ok) throw new Exception(label);
    Console.WriteLine($"PASS {++checks} {label}");
}
void Reject(Action a,string expected) {
    try { a(); } catch(TargetInvocationException ex) when(ex.GetBaseException().Message.Contains(expected)) {
        Check(true,"blocked: "+expected); return;
    }
    throw new Exception("Expected rejection: "+expected);
}
var root = Directory.CreateTempSubdirectory("gobby-tests-").FullName;
var home = Path.Combine(root,"logs");
var plugins = Path.Combine(root,"BepInEx","plugins");
var target = Path.Combine(plugins,"sub","EasyRed2HumanAI.dll");
var report = Delegate.CreateDelegate(T("Report"),typeof(Sink).GetMethod("Progress"));
var dir = "tests/metadata/";
async Task<byte[]> Asset(string id) {
    var meta = JsonDocument.Parse(File.ReadAllText(dir+id+".json")).RootElement;
    var file = meta.GetProperty("assets").EnumerateArray().Single(a=>a.GetProperty("name").GetString().EndsWith(".zip") && !a.GetProperty("name").GetString().Contains("with-BepInEx"));
    var url = file.GetProperty("browser_download_url").GetString();
    using var client = new HttpClient();
    var bytes = args.Length>1 ? File.ReadAllBytes(Path.Combine(args[1],id+".zip")) : await client.GetByteArrayAsync(url);
    Check("sha256:"+Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()==file.GetProperty("digest").GetString(),id+" fixture");
    return bytes;
}
byte[] Zip(params string[] names) {
    using var stream=new MemoryStream();
    using(var z=new ZipArchive(stream,ZipArchiveMode.Create,true))
        foreach(var n in names) { using var f=z.CreateEntry(n).Open(); f.WriteByte(42); }
    return stream.ToArray();
}
try {
    T("Log").GetField("Home").SetValue(null,home);
    Call("Log","Init");
    object Parse(string json) => Call("Release","Parse",new MemoryStream(Encoding.UTF8.GetBytes(json)));
    object Local() => Activator.CreateInstance(T("Installed"),root);
    byte[] Verify(byte[] b,object r)=>(byte[])Call("Download","Verify",new MemoryStream(b),r,report);
    Reject(()=>Local(),"Easy Red 2.exe");
    Directory.CreateDirectory(Path.GetDirectoryName(target));
    File.WriteAllText(Path.Combine(root,"Easy Red 2.exe"),"");
    File.WriteAllText(Path.Combine(Directory.CreateDirectory(Path.Combine(root,"BepInEx","core")).FullName,"BepInEx.Core.dll"),"");
    var other=Path.Combine(plugins,"untouched.cfg");
    File.WriteAllText(other,"keep");
    var metadata=File.ReadAllText(dir+"16.json");
    var release=Parse(metadata);
    var v=(Version)Field(release,"Version");
    Check(v==new Version(1,3,16),"stable release");
    Reject(()=>Parse(metadata.Replace("Plugin-Only","Other")),"exactly one");
    Reject(()=>Parse(metadata.Replace("sha256:","sha1:")),"complete SHA-256");
    Reject(()=>Parse(metadata.Replace("https://github.com/","https://example.org/")),"download URL");
    Reject(()=>Parse(metadata.Replace("\"draft\":false","\"draft\":true")),"stable");
    foreach(var u in new[]{"http://github.com/","https://github.com.invalid/","https://user@github.com/","https://github.com:444/","https://api.github.com/"})
        Reject(()=>Call("GitHub","Open",u,true),"redirect");
    var a=Verify(await Asset("15"),Parse(File.ReadAllText(dir+"15.json")));
    var b=await Asset("16");
    var dll=Verify(b,release);
    b[55]^=1;
    Reject(()=>Verify(b,release),"SHA-256 mismatch");
    Reject(()=>Verify(b[1..],release),"Incomplete");
    const string entry="BepInEx/plugins/EasyRed2HumanAI.dll";
    void Extract(byte[] bytes)=>Call("Archive","Extract",new MemoryStream(bytes),v);
    foreach(var z in new[]{Zip(entry,entry),Zip("wrong.dll"),Zip(entry,"../foo"),Zip(entry,"other.dll"),Zip("README"),Zip(entry)[..40]})
        Reject(()=>Extract(z),"Invalid ZIP");
    var bad=Zip(entry); bad[Array.LastIndexOf(bad,(byte)80,bad.Length-23)+16]^=1;
    Reject(()=>Extract(bad),"checksum");
    File.WriteAllBytes(target,a);
    var old=Local();
    Check((Version)Field(old,"Version")==new Version(1,3,15),"real installed version");
    var extra=Path.Combine(plugins,Path.GetFileName(target));
    File.Copy(target,extra); Reject(()=>Local(),"Multiple copies"); File.Delete(extra);
    void Apply(object current,Func<bool> running,Action fault=null) =>
        Call("Installer","Apply",current,v,dll,report,running,fault);
    Reject(()=>Apply(old,()=>true),"Close Easy Red");
    Reject(()=>Apply(old,()=>false,()=>throw new IOException("test")),"restored and verified");
    Check(File.ReadAllBytes(target).SequenceEqual(a),"byte-identical rollback");
    Apply(old,()=>false);
    Check(File.ReadAllBytes(target).SequenceEqual(dll),"verified install");
    Check(File.ReadAllBytes(Directory.GetFiles(home,"previous.bak",SearchOption.AllDirectories).Single()).SequenceEqual(a),"backup");
    Reject(()=>Apply(Local(),()=>false),"already installed");
    Reject(()=>Apply(old,()=>false),"Installation changed");
    Check(File.ReadAllText(other)=="keep" && !Directory.GetFiles(plugins,"*.tmp",SearchOption.AllDirectories).Any(),"config and cleanup");
    Check(File.ReadAllText(Path.Combine(home,"Updater.log")).Contains("Backup restored"),"rollback log");
    // More component checks
    Console.WriteLine($"{checks} checks passed");
} finally { Directory.Delete(root,true); }
public static class Sink { public static void Progress(string field,string message,int percent) {} }
