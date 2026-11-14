// Windows PowerShell 5.1 / .NET Framework. No third-party runtime or Flash-write API.
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;

namespace CharmeraCmd {
public interface ITransport : IDisposable { byte[] Command(byte[] cdb, int size, byte[] incoming); }

[StructLayout(LayoutKind.Sequential)]
public struct Spt {
    public ushort Length;
    public byte ScsiStatus, PathId, TargetId, Lun, CdbLength, SenseInfoLength, DataIn;
    public uint DataTransferLength, TimeOutValue;
    public IntPtr DataBuffer;
    public uint SenseInfoOffset;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst=16)] public byte[] Cdb;
}
[StructLayout(LayoutKind.Sequential)]
public struct Packet {
    public Spt spt;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst=32)] public byte[] sense;
}

public sealed class NativeTransport : ITransport {
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError=true)]
    static extern bool DeviceIoControl(SafeFileHandle handle, uint code, ref Packet input, uint inputSize, ref Packet output, uint outputSize, out uint returned, IntPtr overlapped);
    SafeFileHandle handle;
    public static int Opens;
    public NativeTransport(string drive) {
        Util.Require(System.Text.RegularExpressions.Regex.IsMatch(drive, @"^[A-Za-z]:$"), "盘符格式错误");
        Opens++;
        handle=CreateFile(@"\\.\"+drive, 0xc0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if(handle.IsInvalid) { int e=Marshal.GetLastWin32Error();handle.Dispose();throw new Win32Exception(e,"无法打开相机盘符"); }
    }
    public byte[] Command(byte[] cdb, int size, byte[] incoming) {
        Session.ValidateCommand(cdb,size,incoming);
        byte[] buffer=incoming==null?new byte[size]:(byte[])incoming.Clone();
        var pin=GCHandle.Alloc(buffer,GCHandleType.Pinned);
        try {
            Packet input=new Packet();input.sense=new byte[32];input.spt=new Spt();
            input.spt.Length=(ushort)Marshal.SizeOf(typeof(Spt));input.spt.CdbLength=(byte)cdb.Length;
            input.spt.SenseInfoLength=32;input.spt.DataIn=(byte)(incoming==null?1:0);
            input.spt.DataTransferLength=(uint)size;input.spt.TimeOutValue=3;input.spt.DataBuffer=pin.AddrOfPinnedObject();
            input.spt.SenseInfoOffset=(uint)Marshal.OffsetOf(typeof(Packet),"sense").ToInt32();
            input.spt.Cdb=new byte[16];Array.Copy(cdb,input.spt.Cdb,cdb.Length);
            Packet output=input;uint returned;uint bytes=(uint)Marshal.SizeOf(typeof(Packet));
            bool ok=DeviceIoControl(handle,0x4d014,ref input,bytes,ref output,bytes,out returned,IntPtr.Zero);
            int error=ok?0:Marshal.GetLastWin32Error();
            Util.Require(ok && output.spt.ScsiStatus==0 && output.spt.DataTransferLength==size,
                String.Format("USB 命令失败：Win32={0}，SCSI={1}，长度={2}",error,output.spt.ScsiStatus,output.spt.DataTransferLength));
            return buffer;
        } finally { pin.Free(); }
    }
    public void Dispose() { if(handle!=null)handle.Dispose(); }
}

public static class Util {
    public static void Require(bool condition,string message) { if(!condition)throw new InvalidOperationException(message); }
    public static string Hash(byte[] raw) { using(var h=SHA256.Create())return Hex(h.ComputeHash(raw)); }
    public static string Hex(byte[] raw) { return BitConverter.ToString(raw).Replace("-","").ToLowerInvariant(); }
    public static byte[] Bytes(string hex) { byte[] r=new byte[hex.Length/2];for(int i=0;i<r.Length;i++)r[i]=Convert.ToByte(hex.Substring(i*2,2),16);return r; }
    public static byte[] Slice(byte[] raw,int start,int length) { byte[] b=new byte[length];Array.Copy(raw,start,b,0,length);return b; }
    public static bool Same(byte[] a,byte[] b) { return a!=null && b!=null && a.SequenceEqual(b); }
    public static uint Word(byte[] raw,int offset) { return BitConverter.ToUInt32(raw,offset); }
    public static void Put(byte[] raw,int offset,uint value) { Array.Copy(BitConverter.GetBytes(value),0,raw,offset,4); }
    public static uint Branch(uint address,uint target) {
        long delta=(long)target-address-8;
        Require(address%4==0 && target%4==0 && delta>=-(1L<<25) && delta<(1L<<25),"ARM 跳转地址越界");
        return 0xeb000000|((uint)(delta>>2)&0xffffff);
    }
    public static void SaveNew(string path,byte[] raw) {
        using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)) { f.Write(raw,0,raw.Length);f.Flush(true); }
    }
    public static void SaveSame(string path,byte[] raw) {
        if(File.Exists(path))Require(Same(File.ReadAllBytes(path),raw),"文件已存在且内容不同，未覆盖："+path);
        else SaveNew(path,raw);
    }
    public static uint Sum(byte[] raw) { uint sum=0;unchecked { foreach(byte b in raw)sum+=b; }return sum; }
    public static string Root(string drive) { return drive.EndsWith(":",StringComparison.Ordinal)?drive+"\\":Path.GetFullPath(drive); }
}

public sealed class Session : IDisposable {
    public const uint Entry=0x2a614;
    ITransport io;
    HashSet<uint> allowed=new HashSet<uint>();
    public Session(ITransport transport,bool bridge) {
        io=transport;
        try {
            byte[] inquiry=Send(Util.Bytes("120000002400"),36,null);
            Util.Require(Encoding.ASCII.GetString(inquiry,8,28)=="GENPLUS USB-MSDC DISK A 1.00","相机 USB 标识不匹配");
            if(bridge) {
                Util.Require(Util.Same(Send(Cdb(0xf0,0xf0,0),2,null),Encoding.ASCII.GetBytes("GP")),"调试桥握手失败");
                Util.Require(Read(0)==0xe59ff018 && Read(0x2a9a0)==0xe3510001,"未检测到支持的调试桥固件");
            }
        } catch { io.Dispose();throw; }
    }
    public static byte[] Cdb(byte a,byte b,uint address) {
        byte[] c=new byte[16];c[0]=a;c[1]=b;c[2]=(byte)(address>>24);c[3]=(byte)(address>>16);
        c[4]=(byte)(address>>8);c[5]=(byte)address;c[14]=71;c[15]=80;return c;
    }
    public static void ValidateCommand(byte[] c,int size,byte[] incoming) {
        bool inquiry=Util.Same(c,Util.Bytes("120000002400")) && size==36 && incoming==null;
        bool vendor=c.Length==16 && c[14]==71 && c[15]==80 && c.Skip(6).Take(8).All(x=>x==0);
        bool read=vendor && c[0]==0xfd && c[1]==0x28 && size==4 && incoming==null;
        bool write=vendor && c[0]==0xfd && c[1]==0x2a && size==4 && incoming!=null && incoming.Length==4;
        bool f0=vendor && c[0]==0xf0 && c.Skip(2).Take(12).All(x=>x==0) && incoming==null &&
            ((c[1]==0xf0 && size==2)||(c[1]==1 && (size==1||size==256)));
        Util.Require(inquiry||read||write||f0,"拒绝未列入白名单的 USB 命令");
    }
    public byte[] Send(byte[] c,int size,byte[] incoming) { ValidateCommand(c,size,incoming);return io.Command(c,size,incoming); }
    public uint Read(uint address) {
        Util.Require(address%4==0 && address<=0x2000000-4,"RAM 读取地址越界");
        byte[] b=Send(Cdb(0xfd,0x28,address),4,null);
        return ((uint)b[0]<<24)|((uint)b[1]<<16)|((uint)b[2]<<8)|b[3];
    }
    public byte[] Words(uint address,int bytes) {
        Util.Require(bytes>=0 && bytes%4==0 && (ulong)address+(uint)bytes<=0x2000000,"RAM 读取长度越界");
        byte[] b=new byte[bytes];for(int i=0;i<bytes;i+=4)Util.Put(b,i,Read(address+(uint)i));return b;
    }
    public void Permit(IEnumerable<uint> addresses) {
        allowed=new HashSet<uint>(addresses);
        Util.Require(allowed.All(a=>a%4==0 && a<0x2000000),"RAM 写入范围错误");
    }
    public void Write(uint address,uint value,uint expected) {
        Util.Require(allowed.Contains(address),"拒绝范围外 RAM 写入");
        Util.Require(Read(address)==expected,"RAM 原值不匹配："+address.ToString("x"));
        byte[] b={(byte)(value>>24),(byte)(value>>16),(byte)(value>>8),(byte)value};
        Send(Cdb(0xfd,0x2a,address),4,b);
        Util.Require(Read(address)==value,"RAM 写入读回不一致");
    }
    public void Dispose() { io.Dispose(); }
}

public sealed class Package {
    public string id,name,filename,from_sha256,to_sha256,file_sha256,source_path;
    public string[] from_sha256s;
}
public sealed class Bundle {
    public Package package;
    public Dictionary<string,string> segments;
    public string header,bridge_page,f001,allocation,reader,cookie,image;
}
public sealed class BackupRecord {
    public string directory,drive,sha256,source_directory,kind;
    public bool two_reads_identical,temporary_f001_restored;
    public int bytes;
}
public sealed class Pending {
    public string drive,backup_directory,filename;
    public Package package;
}
public sealed class Layout {
    public uint arena,helper,buf,meta;
    public byte[] code;
    public Dictionary<uint,uint> patches,old;
}

public sealed class App {
    public readonly Bundle bundle;
    public readonly string Data;
    readonly JavaScriptSerializer json=new JavaScriptSerializer { MaxJsonLength=20000000 };
    readonly byte[] image;
    public Func<string,bool,Session> Open;
    public Func<string> Find;
    public Func<string,BackupRecord> ReadBackup;
    public Func<string,string> Wait;
    public App(string source,string data) {
        bundle=json.Deserialize<Bundle>(source);Data=Path.GetFullPath(data);image=Convert.FromBase64String(bundle.image);
        Validate(bundle.package);
        Open=(drive,bridge)=>new Session(new NativeTransport(drive),bridge);
        Find=Detect;ReadBackup=Backup;Wait=Reconnect;
    }
    public static string Inflate(string encoded) {
        using(var m=new MemoryStream(Convert.FromBase64String(encoded)))
        using(var g=new GZipStream(m,CompressionMode.Decompress))
        using(var r=new StreamReader(g,Encoding.UTF8))return r.ReadToEnd();
    }
    public T ReadJson<T>(string path) { return json.Deserialize<T>(File.ReadAllText(path,Encoding.UTF8)); }
    public void SaveJson(string path,object value) { Util.SaveNew(path,new UTF8Encoding(false).GetBytes(json.Serialize(value))); }
    public string PendingPath { get { return Path.Combine(Data,"pending-upgrade.json"); } }
    public HashSet<string> Supported() { return new HashSet<string>(Sources(bundle.package).Concat(new[]{bundle.package.to_sha256})); }
    public string[] Sources(Package p) { return p.from_sha256s??new[]{p.from_sha256}; }
    public byte[] Validate(Package p) {
        var match=System.Text.RegularExpressions.Regex.Match(p.filename??"",@"^JH_5408(\d{12})_([0-9A-F]{8})\.bin$");
        Util.Require(match.Success,"升级文件名格式错误");
        byte[] raw;
        if(p.source_path!=null) {
            string path=Path.GetFullPath(p.source_path),recovery=Path.GetFullPath(Path.Combine(Data,"recovery"))+Path.DirectorySeparatorChar;
            Util.Require(path.StartsWith(recovery,StringComparison.OrdinalIgnoreCase) && Path.GetFileName(path)==p.filename && Supported().Contains(p.to_sha256),"恢复文件位置或版本错误");
            raw=File.ReadAllBytes(path);
        } else { Util.Require(p.filename==bundle.package.filename,"未知内置升级包");raw=image; }
        Util.Require(raw.Length==0x1e0000 && Encoding.ASCII.GetString(raw,0,4)=="SPII","升级文件长度或文件头错误");
        Util.Require(Util.Hash(raw)==p.file_sha256,"升级包哈希不匹配");
        byte[] full=new byte[0x200000];Array.Copy(raw,full,raw.Length);for(int i=raw.Length;i<full.Length;i++)full[i]=255;
        Util.Require(Util.Hash(full)==p.to_sha256,"升级内容与完整目标固件不匹配");
        Util.Require(Util.Sum(raw)==Convert.ToUInt32(match.Groups[2].Value,16),"升级校验和错误");
        Util.Require(Encoding.ASCII.GetString(raw,0x218c4,12)==match.Groups[1].Value,"升级时间戳不一致");
        return raw;
    }
    public string Detect() {
        List<string> found=new List<string>();
        foreach(var d in DriveInfo.GetDrives()) {
            if(d.Name[0]<'D'||d.Name[0]>'Z'||d.DriveType!=DriveType.Removable)continue;
            string drive=d.Name.Substring(0,2);
            try { using(var r=Open(drive,false))found.Add(drive); } catch(Win32Exception) {} catch(IOException) {} catch(InvalidOperationException) {}
        }
        Util.Require(found.Count==1,found.Count==0?"请插入 SD 卡并连接相机。":"检测到多台相机，请只保留一台。");
        return found[0];
    }
    public void CheckBridge(Session r) {
        foreach(var seg in bundle.segments) {
            uint address=Convert.ToUInt32(seg.Key,16);byte[] raw=Util.Bytes(seg.Value);
            Util.Require(Util.Same(r.Words(address,raw.Length),raw),"固件读取例程不匹配，已停止操作");
        }
    }
    byte[] Original { get { return Util.Bytes(bundle.f001); } }
    byte[] Cookie { get { return Util.Bytes(bundle.cookie); } }
    public Layout MakeLayout(uint arena) {
        Util.Require(arena%4==0 && arena>=0x1ae750 && arena<=0x800000-0x4000,"RAM 工作区越界");
        Layout l=new Layout { arena=arena,helper=arena+0x3a00,buf=(arena+0x13f)&~31U,meta=arena+0x280,code=Util.Bytes(bundle.reader) };
        Util.Put(l.code,0x24,Util.Branch(l.helper+0x24,0x119c));Util.Put(l.code,0x3c,l.meta);
        Util.Put(l.code,0x44,l.buf);Util.Put(l.code,0x48,l.buf);
        l.patches=new Dictionary<uint,uint> { {Session.Entry+4,Util.Branch(Session.Entry+4,l.helper)},
            {Session.Entry+12,0xe1a00000},{Session.Entry+16,0xe3a01c01},{Session.Entry+32,0xe2411c01} };
        l.old=l.patches.ToDictionary(x=>x.Key,x=>Util.Word(Original,(int)(x.Key-Session.Entry)));
        Util.Require(l.code.Length==76 && l.helper+l.code.Length<=arena+0x4000 && l.buf+272<l.meta,"读取辅助代码范围错误");
        return l;
    }
    uint Arena(Session r) {
        string path=Path.Combine(Data,"ram-arena.json");
        if(File.Exists(path)) {
            var old=ReadJson<Dictionary<string,object>>(path);uint a=Convert.ToUInt32(old["address"]);
            if(a>=0x1ae750 && a<=0x800000-0x4000 && Util.Same(r.Words(a,16),Cookie))return a;
        }
        byte[] saved=r.Words(Session.Entry,44);Util.Require(Util.Same(saved,Original),"F001 已被修改");
        uint lower=r.Read(0x10b048),upper=r.Read(0x10b04c);
        Util.Require(lower>=0x1ae750 && lower<upper && upper<=0x2000000,"相机堆边界异常");
        r.Permit(new[]{Session.Entry+4,Session.Entry+8,Session.Entry+12});
        uint address=0;byte[] alloc=Util.Bytes(bundle.allocation);
        try {
            foreach(int i in new[]{4,8,12})r.Write(Session.Entry+(uint)i,Util.Word(alloc,i),Util.Word(saved,i));
            r.Send(Session.Cdb(0xf0,1,0),1,null);address=r.Read(Session.Entry+4);
            Util.Require(address>=lower && (ulong)address+0x4000<=upper && address%4==0 && address<=0x800000-0x4000,"RAM 分配失败或越界");
        } finally {
            foreach(int i in new[]{12,8,4}) { uint a=Session.Entry+(uint)i,old=Util.Word(saved,i),cur=r.Read(a);if(cur!=old)r.Write(a,old,cur); }
            Util.Require(Util.Same(r.Words(Session.Entry,44),saved) && r.Send(Session.Cdb(0xf0,1,0),1,null)[0]==0,"F001 恢复失败");
        }
        r.Permit(Enumerable.Range(0,4).Select(i=>address+(uint)i*4));
        for(int i=0;i<16;i+=4)r.Write(address+(uint)i,Util.Word(Cookie,i),r.Read(address+(uint)i));
        Util.Require(Util.Same(r.Words(address,16),Cookie),"工作区标记检查失败");
        string tmp=path+".new-"+Guid.NewGuid().ToString("N");SaveJson(tmp,new{address=address});
        if(File.Exists(path))File.Delete(path);File.Move(tmp,path);return address;
    }
    void Guards(Session r,Layout l) {
        Util.Require(r.Words(l.buf-16,16).All(x=>x==165) && r.Words(l.buf+256,16).All(x=>x==90),"RAM 缓冲区哨兵被修改");
    }
    byte[] Page(Session r,Layout l,uint offset,bool fast) {
        Util.Require(offset%256==0 && offset<=0x1fff00,"SPI 读取偏移越界");
        r.Write(l.meta,offset,r.Read(l.meta));
        if(!fast) {
            try { r.Write(Session.Entry+4,l.patches[Session.Entry+4],l.old[Session.Entry+4]);r.Send(Session.Cdb(0xf0,1,0),1,null); }
            finally { uint cur=r.Read(Session.Entry+4);if(cur!=l.old[Session.Entry+4])r.Write(Session.Entry+4,l.old[Session.Entry+4],cur); }
            Util.Require(r.Read(l.meta+4)==0,"SPI 读取失败");return r.Words(l.buf,256);
        }
        byte[] raw=r.Send(Session.Cdb(0xf0,1,0),256,null);Util.Require(r.Read(l.meta+4)==0,"SPI 读取失败");return raw;
    }
    public BackupRecord Backup(string drive) {
        Directory.CreateDirectory(Data);
        using(var r=Open(drive,true)) {
            CheckBridge(r);Layout l=MakeLayout(Arena(r));
            string dest=Path.Combine(Data,"backups",DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff")+"-"+Guid.NewGuid().ToString("N").Substring(0,8));
            Directory.CreateDirectory(dest);
            var allowed=l.patches.Keys.Concat(new[]{l.meta,l.meta+4})
                .Concat(Enumerable.Range(0,l.code.Length/4).Select(i=>l.helper+(uint)i*4))
                .Concat(Enumerable.Range(0,72).Select(i=>l.buf-16+(uint)i*4));r.Permit(allowed);
            Util.Require(Util.Same(r.Words(l.arena,16),Cookie),"工作区不属于当前开机");
            foreach(var p in l.old)Util.Require(r.Read(p.Key)==p.Value,"F001 已被修改");
            for(int i=0;i<l.code.Length;i+=4)r.Write(l.helper+(uint)i,Util.Word(l.code,i),r.Read(l.helper+(uint)i));
            Util.Require(Util.Same(r.Words(l.helper,l.code.Length),l.code),"辅助代码读回不一致");
            for(uint a=l.buf-16;a<l.buf;a+=4)r.Write(a,0xa5a5a5a5,r.Read(a));
            for(uint a=l.buf+256;a<l.buf+272;a+=4)r.Write(a,0x5a5a5a5a,r.Read(a));
            string hash=null;List<uint> changed=new List<uint>();
            try {
                byte[] header=Page(r,l,0,false),bridge=Page(r,l,0x2ab00,false);
                Util.Require(Util.Same(header,Util.Bytes(bundle.header)) && Util.Same(bridge,Util.Bytes(bundle.bridge_page)),"物理 Flash 识别页不匹配");Guards(r,l);
                foreach(uint a in new[]{Session.Entry+12,Session.Entry+16,Session.Entry+32,Session.Entry+4}) { changed.Add(a);r.Write(a,l.patches[a],l.old[a]); }
                Util.Require(Util.Same(Page(r,l,0,true),header) && Util.Same(Page(r,l,0x2ab00,true),bridge),"快速读取响应不匹配");
                for(int pass=1;pass<=2;pass++) {
                    byte[] raw=new byte[0x200000];DateTime last=DateTime.UtcNow;
                    for(uint offset=0;offset<raw.Length;offset+=256) {
                        Array.Copy(Page(r,l,offset,true),0,raw,offset,256);
                        if((DateTime.UtcNow-last).TotalSeconds>5) { Console.WriteLine("  备份 {0}/2：{1}%",pass,(offset+256)*100/raw.Length);last=DateTime.UtcNow; }
                    }
                    Guards(r,l);string now=Util.Hash(raw);
                    Util.Require(hash==null || hash==now,"两次完整 Flash 读取不一致，已停止");hash=now;
                    Util.SaveNew(Path.Combine(dest,"current-postbridge-pass"+pass+".bin"),raw);
                    Console.WriteLine("  备份 {0}/2：100%",pass);
                }
            } finally {
                Exception restoration=null;
                foreach(uint a in changed.AsEnumerable().Reverse()) {
                    try { uint cur=r.Read(a);if(cur!=l.old[a])r.Write(a,l.old[a],cur); }
                    catch(Exception e) { restoration=e; }
                }
                if(restoration!=null)throw new InvalidOperationException("临时 RAM 入口恢复失败；请重启相机后重试。",restoration);
                foreach(var p in l.old)Util.Require(r.Read(p.Key)==p.Value,"临时 RAM 入口未恢复");
                Util.Require(r.Send(Session.Cdb(0xf0,1,0),1,null)[0]==0,"F001 响应未恢复");Guards(r,l);
            }
            BackupRecord record=new BackupRecord { directory=dest,drive=drive,sha256=hash,two_reads_identical=true,
                bytes=0x200000,temporary_f001_restored=true,kind="current POST-BRIDGE physical SPI Flash" };
            SaveJson(Path.Combine(dest,"backup-result.json"),record);return record;
        }
    }
    public byte[] VerifyPair(string dir,BackupRecord record) {
        byte[] a=File.ReadAllBytes(Path.Combine(dir,"current-postbridge-pass1.bin"));
        byte[] b=File.ReadAllBytes(Path.Combine(dir,"current-postbridge-pass2.bin"));
        Util.Require(record.two_reads_identical && a.Length==0x200000 && Encoding.ASCII.GetString(a,0,4)=="SPII" &&
            Util.Hash(a)==record.sha256 && Util.Same(a,b) && Supported().Contains(record.sha256),"备份内容、双份一致性或版本检查失败");return a;
    }
    public BackupRecord Remember(BackupRecord current) {
        string dir=Path.Combine(Data,"original-firmware"),index=Path.Combine(dir,"record.json");
        if(File.Exists(index)) { var saved=ReadJson<BackupRecord>(index);VerifyPair(dir,saved);return saved; }
        BackupRecord record=null;byte[] raw=null;string source=null,backups=Path.Combine(Data,"backups");
        if(Directory.Exists(backups))foreach(string path in Directory.GetFiles(backups,"backup-result.json",SearchOption.AllDirectories).OrderBy(x=>x,StringComparer.Ordinal)) {
            try { var c=ReadJson<BackupRecord>(path);byte[] bytes=VerifyPair(Path.GetDirectoryName(path),c);record=c;raw=bytes;source=Path.GetDirectoryName(path);break; }
            catch(IOException) {} catch(InvalidOperationException) {} catch(ArgumentException) {} catch(FormatException) {}
        }
        if(record==null && current!=null) { record=current;source=current.directory;raw=VerifyPair(source,record); }
        Util.Require(record!=null,"没有可用的首次备份；请先选择 2 备份");Directory.CreateDirectory(dir);
        foreach(int pass in new[]{1,2})Util.SaveSame(Path.Combine(dir,"current-postbridge-pass"+pass+".bin"),raw);
        record=json.Deserialize<BackupRecord>(json.Serialize(record));record.directory=dir;record.source_directory=source;
        record.kind="first preserved local backup; not necessarily factory firmware";SaveJson(index,record);return record;
    }
    public Package Recovery(BackupRecord current) {
        var original=Remember(null);byte[] full=VerifyPair(original.directory,original);
        Util.Require(Supported().Contains(current.sha256),"当前版本不支持恢复");
        Util.Require(full.Skip(0x1e0000).All(x=>x==255),"备份尾部包含数据，不能用 SD 升级器完整恢复");
        byte[] raw=Util.Slice(full,0,0x1e0000);string stamp=Encoding.ASCII.GetString(raw,0x218c4,12);
        Util.Require(System.Text.RegularExpressions.Regex.IsMatch(stamp,@"^\d{12}$"),"恢复固件时间戳错误");
        string name="JH_5408"+stamp+"_"+Util.Sum(raw).ToString("X8")+".bin",dir=Path.Combine(Data,"recovery");Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,name);Util.SaveSame(path,raw);
        Package p=new Package { id="restore-original",name="恢复首次备份固件",filename=name,source_path=path,from_sha256=current.sha256,
            to_sha256=original.sha256,file_sha256=Util.Hash(raw) };Validate(p);return p;
    }
    public string StageFiles(string drive,Package p,string current) {
        byte[] raw=Validate(p);Util.Require(Sources(p).Contains(current),"当前固件与升级包不匹配");string root=Util.Root(drive);
        Util.Require(Directory.GetFiles(root,"JH_*.bin").Length==0,"SD 根目录已有升级文件，请先处理");
        string target=Path.Combine(root,p.filename),temp=Path.Combine(root,"charmera-upgrade.tmp");
        bool created=false;
        try {
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) { created=true;f.Write(raw,0,raw.Length);f.Flush(true); }
            Util.Require(Util.Hash(File.ReadAllBytes(temp))==p.file_sha256,"SD 卡写回校验失败");File.Move(temp,target);created=false;
            Util.Require(Util.Hash(File.ReadAllBytes(target))==p.file_sha256,"SD 卡最终文件校验失败");return target;
        } finally { if(created && File.Exists(temp))File.Delete(temp); }
    }
    public void Stage(string drive,Package p,BackupRecord record) {
        Util.Require(!File.Exists(PendingPath),"已有未完成升级记录");
        Util.Require(record.drive==drive && record.two_reads_identical,"需要当前相机的双份备份");
        using(var r=Open(drive,true))CheckBridge(r);
        string target=StageFiles(drive,p,record.sha256);
        SaveJson(PendingPath,new Pending { drive=drive,package=p,backup_directory=record.directory,filename=Path.GetFileName(target) });
    }
    string OwnedFile(string drive,Pending pending) {
        Util.Require(System.Text.RegularExpressions.Regex.IsMatch(pending.filename??"",@"^JH_5408\d{12}_[0-9A-F]{8}\.bin$"),"待升级文件名错误");
        string path=Path.Combine(Util.Root(drive),pending.filename);
        if(File.Exists(path))Util.Require(Util.Hash(File.ReadAllBytes(path))==pending.package.file_sha256,"升级文件已变化，未删除");return path;
    }
    public void Cancel(string drive) {
        Pending pending=ReadJson<Pending>(PendingPath);string path=OwnedFile(drive,pending);if(File.Exists(path))File.Delete(path);
        string dir=Path.Combine(Data,"cancelled-upgrades");Directory.CreateDirectory(dir);File.Move(PendingPath,Path.Combine(dir,Guid.NewGuid().ToString("N")+".json"));
    }
    public BackupRecord Complete(string drive,BackupRecord record) {
        Pending pending=ReadJson<Pending>(PendingPath);
        Util.Require(record.drive==drive && record.two_reads_identical && record.sha256==pending.package.to_sha256,"实际固件与目标不一致，保留升级文件和备份");
        string path=OwnedFile(drive,pending);if(File.Exists(path))File.Delete(path);
        File.Move(PendingPath,Path.Combine(record.directory,"completed-upgrade.json"));return record;
    }
    public string Reconnect(string drive) {
        Console.WriteLine("\n请断开 USB，确认电量充足后关机再开机，等待 Upgrade 到 100%。");
        Console.WriteLine("升级期间不要断电或拔卡。完成后重新开机并接回 USB，程序会自动继续。");
        while(true) { try { using(var r=Open(drive,false)) {} } catch(Win32Exception) { break; } catch(IOException) { break; } catch(InvalidOperationException) { break; }Thread.Sleep(1000); }
        Console.WriteLine("等待相机升级后接回…");
        while(true) { try { return Find(); } catch(Win32Exception) {} catch(IOException) {} catch(InvalidOperationException) {}Thread.Sleep(1000); }
    }
    public void RunAction(string action) {
        Util.Require(action=="install"||action=="backup"||action=="restore","未知操作");Directory.CreateDirectory(Data);
        Console.WriteLine("请先插入 SD 卡并连接 USB。");string drive=Find();Console.WriteLine("已连接相机，正在双份备份…");
        BackupRecord record=ReadBackup(drive),original=Remember(record);Console.WriteLine("备份已保存："+record.directory);
        if(action=="backup") { Console.WriteLine("备份完成，首次备份已保留："+original.directory);return; }
        Package package=action=="restore"?Recovery(record):bundle.package;Validate(package);Console.WriteLine("目标："+package.name);
        if(File.Exists(PendingPath)) {
            Pending pending=ReadJson<Pending>(PendingPath);
            if(record.sha256==pending.package.to_sha256) { record=Complete(drive,record);Console.WriteLine("上次升级已验证，升级文件已清理。"); }
            else if(package.to_sha256==pending.package.to_sha256) { drive=Wait(drive);record=Complete(drive,ReadBackup(drive));Console.WriteLine("上次升级已验证，升级文件已清理。"); }
            else { Cancel(drive);Console.WriteLine("已撤回此前尚未执行的升级文件。"); }
        }
        if(record.sha256==package.to_sha256) { Console.WriteLine("已安装此版本，无需重复升级。");return; }
        if(action=="restore")package=Recovery(record);
        Stage(drive,package,record);Console.WriteLine("升级文件已准备并读回校验。");
        drive=Wait(drive);Console.WriteLine("已重新连接，正在验证实际固件…");Complete(drive,ReadBackup(drive));
        Console.WriteLine(action=="restore"?"恢复成功，实际固件一致，升级文件已清理。":"升级成功，实际固件一致，升级文件已清理。");
    }
    public void Menu() {
        Console.WriteLine("更多像素滤镜 · CHARMERA");Console.WriteLine("备份保存当前完整固件；恢复使用首次备份。");
        while(true) {
            Console.WriteLine("\n0 退出\n1 一键安装（自动备份）\n2 备份原固件\n3 恢复原固件");Console.Write("请选择 [0-3]：");
            string choice=Console.ReadLine();if(choice==null||choice.Trim()=="0")return;choice=choice.Trim();
            if(choice!="1"&&choice!="2"&&choice!="3") { Console.WriteLine("请输入 0、1、2 或 3。");continue; }
            try { RunAction(choice=="1"?"install":choice=="2"?"backup":"restore"); }
            catch(Exception e) {
                Directory.CreateDirectory(Data);File.WriteAllText(Path.Combine(Data,"last-error.txt"),e.ToString(),new UTF8Encoding(false));
                Console.WriteLine("\n未完成："+e.Message);
            }
        }
    }
}
}
