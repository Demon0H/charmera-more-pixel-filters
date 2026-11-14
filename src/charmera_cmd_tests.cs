// Offline transport and filesystem tests. Never opens a camera.
using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;

namespace CharmeraCmd {
public sealed class FakeTransport : ITransport {
    public byte[] Ram=new byte[0x2000000],Flash;
    public App app;
    public uint Allocation=0x300000;
    public int Writes,Allocations,Disposals,FailedPage=-1;
    public bool CorruptGuard;
    public FakeTransport(App a) {
        app=a;Flash=new byte[0x200000];byte[] image=Convert.FromBase64String(a.bundle.image);
        Array.Copy(image,Flash,image.Length);for(int i=image.Length;i<Flash.Length;i++)Flash[i]=255;
        foreach(var seg in a.bundle.segments)Array.Copy(Util.Bytes(seg.Value),0,Ram,Convert.ToInt32(seg.Key,16),seg.Value.Length/2);
        Put(0,0xe59ff018);Put(0x2a9a0,0xe3510001);Put(0x10b048,0x1ae750);Put(0x10b04c,0x800000);
    }
    public void Put(uint address,uint value) { Util.Put(Ram,(int)address,value); }
    public uint Read(uint address) { return Util.Word(Ram,(int)address); }
    public byte[] Command(byte[] c,int size,byte[] incoming) {
        Session.ValidateCommand(c,size,incoming);
        if(c[0]==0x12) { byte[] b=new byte[36];Array.Copy(Encoding.ASCII.GetBytes("GENPLUS USB-MSDC DISK A 1.00"),0,b,8,28);return b; }
        uint address=((uint)c[2]<<24)|((uint)c[3]<<16)|((uint)c[4]<<8)|c[5];
        if(c[0]==0xfd && c[1]==0x28) { uint v=Read(address);return new[]{(byte)(v>>24),(byte)(v>>16),(byte)(v>>8),(byte)v}; }
        if(c[0]==0xfd && c[1]==0x2a) {
            Writes++;Put(address,((uint)incoming[0]<<24)|((uint)incoming[1]<<16)|((uint)incoming[2]<<8)|incoming[3]);return incoming;
        }
        if(c[1]==0xf0)return Encoding.ASCII.GetBytes("GP");
        if(Util.Same(Util.Slice(Ram,(int)Session.Entry,44),Util.Bytes(app.bundle.allocation))) {
            Allocations++;Put(Session.Entry+4,Allocation);return new byte[1];
        }
        if(Util.Same(Util.Slice(Ram,(int)Session.Entry,44),Util.Bytes(app.bundle.f001))) {
            Util.Require(size==1,"原生 F001 不应读取整页");return new byte[1];
        }
        Layout l=app.MakeLayout(0x300000);
        Util.Require(Read(Session.Entry+4)==l.patches[Session.Entry+4],"调用的不是 SPI 读取跳板");
        Util.Require(Util.Same(Util.Slice(Ram,(int)l.helper,l.code.Length),l.code),"SPI 辅助指令不匹配");
        uint offset=Read(l.meta);Util.Require(offset%256==0 && offset<=0x1fff00,"SPI 偏移越界");
        if(size==256) {
            foreach(var p in l.patches)Util.Require(Read(p.Key)==p.Value,"快速读取指令不完整");
            if(FailedPage==(int)offset) { FailedPage=-1;throw new IOException("模拟读取中断"); }
        }
        Array.Copy(Flash,offset,Ram,l.buf,256);Put(l.meta+4,0);
        if(CorruptGuard && size==256 && offset==0x100)Ram[l.buf-1]=0;
        return size==1?new byte[1]:Util.Slice(Flash,(int)offset,256);
    }
    public void Dispose() { Disposals++; }
}

public static class CmdTests {
    static int checks;
    static void Check(bool condition) { checks++;Util.Require(condition,"离线自检失败："+checks); }
    static void Reject(Action action) { bool rejected=false;try { action(); }catch(InvalidOperationException) { rejected=true; }catch(IOException) { rejected=true; }Check(rejected); }
    static App New(string source,string dir) { var app=new App(source,dir);app.ConfirmUpgrade=()=>true;return app; }
    static BackupRecord Fixture(App app,string name,byte[] raw) {
        string dir=Path.Combine(app.Data,"backups",name);Directory.CreateDirectory(dir);
        foreach(int pass in new[]{1,2})Util.SaveNew(Path.Combine(dir,"current-postbridge-pass"+pass+".bin"),raw);
        var record=new BackupRecord { drive="D:",directory=dir,sha256=Util.Hash(raw),two_reads_identical=true,bytes=raw.Length };
        app.SaveJson(Path.Combine(dir,"backup-result.json"),record);return record;
    }
    public static string Run(string source) {
        checks=0;
        string root=Path.Combine(Path.GetTempPath(),"charmera-cmd-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
        int initialOpens=NativeTransport.Opens;
        try {
            App app=New(source,Path.Combine(root,"successful"));var device=new FakeTransport(app);
            app.Open=(drive,bridge)=>new Session(device,bridge);
            string before=Util.Hash(device.Flash);BackupRecord first=app.Backup("D:");
            Check(first.sha256==app.bundle.package.to_sha256 && first.two_reads_identical && first.temporary_f001_restored);
            Check(Util.Hash(app.VerifyPair(first.directory,first))==first.sha256 && Util.Hash(device.Flash)==before);
            Check(Util.Same(Util.Slice(device.Ram,(int)Session.Entry,44),Util.Bytes(app.bundle.f001)));
            BackupRecord second=app.Backup("D:");Check(device.Allocations==1 && second.directory!=first.directory);
            Check(app.Remember(second).source_directory==first.directory);
            // Verify rejection before any temporary write, and restoration after failures.
            int failureCases=0;
            foreach(string kind in new[]{"allocator-code","f001-code","allocation-failed","header","page-failed","guard"}) {
                App a=New(source,Path.Combine(root,kind));var f=new FakeTransport(a);a.Open=(drive,bridge)=>new Session(f,bridge);
                if(kind=="allocator-code")f.Ram[0x51c]^=1;
                if(kind=="f001-code")f.Ram[Session.Entry+4]^=1;
                if(kind=="allocation-failed")f.Allocation=0;
                if(kind=="header")f.Flash[0]^=1;
                if(kind=="page-failed")f.FailedPage=512;
                if(kind=="guard")f.CorruptGuard=true;
                Reject(()=>a.Backup("D:"));failureCases++;
                if(kind=="allocator-code"||kind=="f001-code")Check(f.Writes==0);
                else Check(Util.Same(Util.Slice(f.Ram,(int)Session.Entry,44),Util.Bytes(a.bundle.f001)));
                Check(!Directory.Exists(Path.Combine(a.Data,"backups")) || Directory.GetFiles(Path.Combine(a.Data,"backups"),"backup-result.json",SearchOption.AllDirectories).Length==0);
            }
            using(var s=new Session(new FakeTransport(app),true)) {
                Reject(()=>s.Write(0,1,0xe59ff018));s.Permit(new uint[]{0x300000});Reject(()=>s.Write(0x300000,1,2));
                Reject(()=>s.Read(1));Reject(()=>s.Read(0x2000000));
                Reject(()=>s.Send(Session.Cdb(0xf0,0x02,0),1,null));
            }
            // A different, supported fixture stands in for the first camera image.
            App restore=New(source,Path.Combine(root,"restore"));byte[] original=(byte[])device.Flash.Clone();
            Encoding.ASCII.GetBytes("202505201029").CopyTo(original,0x218c4);original[16]^=1;
            string oldHash=Util.Hash(original);
            restore.bundle.package.from_sha256s=restore.bundle.package.from_sha256s.Concat(new[]{oldHash}).ToArray();
            BackupRecord corrupt=Fixture(restore,"00-corrupt",original);
            File.WriteAllBytes(Path.Combine(corrupt.directory,"current-postbridge-pass2.bin"),device.Flash);
            BackupRecord old=Fixture(restore,"01-original",original),current=Fixture(restore,"02-current",device.Flash);
            BackupRecord saved=restore.Remember(current);Check(saved.sha256==oldHash && saved.source_directory==old.directory);
            byte[] index=File.ReadAllBytes(Path.Combine(saved.directory,"record.json"));Fixture(restore,"00-later",device.Flash);
            Check(restore.Remember(current).sha256==oldHash && Util.Same(index,File.ReadAllBytes(Path.Combine(saved.directory,"record.json"))));
            Package recovery=restore.Recovery(current);Check(recovery.to_sha256==oldHash && Util.Same(restore.Validate(recovery),Util.Slice(original,0,0x1e0000)));
            string card=Path.Combine(root,"card");Directory.CreateDirectory(card);
            string file=restore.StageFiles(card,recovery,current.sha256);Check(Util.Same(File.ReadAllBytes(file),Util.Slice(original,0,0x1e0000)));
            Reject(()=>restore.StageFiles(card,recovery,current.sha256));File.Delete(file);
            Reject(()=>restore.StageFiles(card,recovery,"unknown"));
            string valid=recovery.source_path;recovery.source_path=Path.Combine(root,recovery.filename);File.Copy(valid,recovery.source_path);
            Reject(()=>restore.Validate(recovery));recovery.source_path=valid;
            string target=recovery.to_sha256;recovery.to_sha256=current.sha256;Reject(()=>restore.Validate(recovery));recovery.to_sha256=target;
            // Only remove a file with the recorded name and hash; failed verification retains it.
            int cleanCases=0;
            foreach(string kind in new[]{"wrong-target","changed","single-read","success","cancel-own","cancel-missing","cancel-changed","bad-name"}) {
                string data=Path.Combine(root,"clean-"+kind);Directory.CreateDirectory(data);
                App a=New(source,data);string volume=Path.Combine(data,"card"),backup=Path.Combine(data,"backup");Directory.CreateDirectory(volume);Directory.CreateDirectory(backup);
                Package p=a.bundle.package;string own=Path.Combine(volume,p.filename),other=Path.Combine(volume,"JH_unowned.bin");
                File.WriteAllBytes(own,a.Validate(p));File.WriteAllText(other,"other");
                if(kind=="changed"||kind=="cancel-changed")File.AppendAllText(own,"changed");if(kind=="cancel-missing")File.Delete(own);
                a.SaveJson(a.PendingPath,new Pending { filename=kind=="bad-name"?"../escape.bin":p.filename,package=p });
                var r=new BackupRecord { directory=backup,drive=volume,two_reads_identical=kind!="single-read",sha256=kind=="wrong-target"?"bad":p.to_sha256 };
                bool cancel=kind.StartsWith("cancel",StringComparison.Ordinal)||kind=="bad-name";
                bool success=kind=="success"||kind=="cancel-own"||kind=="cancel-missing";
                Action act=()=>{ if(cancel)a.Cancel(volume);else a.Complete(volume,r); };
                if(success)act();else Reject(act);
                Check(File.Exists(a.PendingPath)!=success && File.ReadAllText(other)=="other");
                Check(File.Exists(own)!=success);cleanCases++;
            }
            File.WriteAllBytes(Path.Combine(saved.directory,"current-postbridge-pass2.bin"),device.Flash);
            Reject(()=>restore.Remember(current));
            // Run the actual install/backup/restore control flow with temp SD roots.
            int workflows=0;
            foreach(string kind in new[]{"install","already","backup","restore","restore-already","resume","completed","wrong-readback","unknown","cancel-install","cancel-restore"}) {
                App a=New(source,Path.Combine(root,"flow-"+kind));Directory.CreateDirectory(a.Data);
                a.bundle.package.from_sha256s=a.bundle.package.from_sha256s.Concat(new[]{oldHash}).ToArray();
                string volume=Path.Combine(a.Data,"card");Directory.CreateDirectory(volume);
                var native=new FakeTransport(a);a.Open=(d,b)=>new Session(native,b);a.Find=()=>volume;
                BackupRecord o=Fixture(a,"01-original",original),n=Fixture(a,"02-new",device.Flash);
                o.drive=n.drive=volume;
                int reads=0,waits=0;
                bool startsNew=kind=="already"||kind=="completed"||kind=="restore"||kind=="cancel-install";
                bool restoring=kind.StartsWith("restore",StringComparison.Ordinal)||kind=="cancel-restore";
                a.ReadBackup=d=>{
                    reads++;BackupRecord r=reads==1?(startsNew?n:o):(restoring?o:n);
                    if(kind=="wrong-readback")r=o;
                    if(kind=="unknown")r=new BackupRecord { directory=o.directory,drive=volume,two_reads_identical=true,sha256="unknown" };
                    return r;
                };
                a.Wait=d=>{ waits++;return volume; };
                if(kind=="resume"||kind=="completed"||kind=="cancel-restore") {
                    a.StageFiles(volume,a.bundle.package,oldHash);a.SaveJson(a.PendingPath,new Pending { filename=a.bundle.package.filename,package=a.bundle.package });
                }
                if(kind=="cancel-install") {
                    a.Remember(o);Package p=a.Recovery(n);a.StageFiles(volume,p,n.sha256);a.SaveJson(a.PendingPath,new Pending { filename=p.filename,package=p });
                }
                string action=kind=="backup"?"backup":restoring?"restore":"install";
                bool fails=kind=="wrong-readback"||kind=="unknown";
                if(fails)Reject(()=>a.RunAction(action));else a.RunAction(action);
                Check(reads==(kind=="install"||kind=="restore"||kind=="resume"||kind=="wrong-readback"?2:1));
                Check(waits==(reads==2?1:0));
                Check(File.Exists(a.PendingPath)==(kind=="wrong-readback"));
                Check(Directory.GetFiles(volume,"JH_*.bin").Length==(kind=="wrong-readback"?1:0));workflows++;
            }
            int confirmationCases=0;var previousInput=Console.In;
            try {
                foreach(string answer in new[]{"yes"," yes ","Yes","YES","y","no",""}) {
                    Console.SetIn(new StringReader(answer+"\n"));Check(app.ConfirmFlash()==(answer.Trim()=="yes"));confirmationCases++;
                }
                Console.SetIn(new StringReader(""));Check(!app.ConfirmFlash());confirmationCases++;
            } finally { Console.SetIn(previousInput); }
            foreach(string action in new[]{"install","restore"})foreach(bool resume in new[]{false,true}) {
                App a=New(source,Path.Combine(root,"cancel-"+action+(resume?"-pending":"-new")));Directory.CreateDirectory(a.Data);
                a.bundle.package.from_sha256s=a.bundle.package.from_sha256s.Concat(new[]{oldHash}).ToArray();
                string volume=Path.Combine(a.Data,"card");Directory.CreateDirectory(volume);
                var o=Fixture(a,"01-original",original);o.drive=volume;var n=Fixture(a,"02-new",device.Flash);n.drive=volume;
                var cancelledRecord=action=="restore"?n:o;a.Find=()=>volume;a.ReadBackup=d=>cancelledRecord;
                a.Open=(d,b)=>new Session(new FakeTransport(a),b);a.Wait=d=>{throw new InvalidOperationException("Unexpected wait after cancellation");};a.ConfirmUpgrade=()=>false;
                if(resume) { a.Remember(cancelledRecord);var cancelledPackage=action=="restore"?a.Recovery(cancelledRecord):a.bundle.package;a.StageFiles(volume,cancelledPackage,cancelledRecord.sha256);a.SaveJson(a.PendingPath,new Pending{filename=cancelledPackage.filename,package=cancelledPackage}); }
                a.RunAction(action);Check(!File.Exists(a.PendingPath) && Directory.GetFiles(volume,"JH_*.bin").Length==0);
            }
            if(app.bundle.verified_variants!=null) {
                string restored="360fe6ec956ad8cb8a01ebf8d7c409d37472c1967b9e3980e8a87538a30c988b";
                Check(app.Sources(app.bundle.package).Contains(restored));
                Check(app.Targets(app.bundle.package).Contains("3c2f650ec431216715bfb937f3503ab8cba9654cdfab0c9d03fdc2114e244bfd"));
                string card2=Path.Combine(root,"restored-device-install");Directory.CreateDirectory(card2);
                app.StageFiles(card2,app.bundle.package,restored);Check(Directory.GetFiles(card2,"JH_*.bin").Length==1);
                string unknown=restored.Substring(0,63)+(restored[63]=='0'?"1":"0");
                Reject(()=>app.StageFiles(card2,app.bundle.package,unknown));Check(!app.Supported().Contains(unknown));
            }
            var helpers=new List<object>();
            foreach(uint address in new uint[]{0x1ae750,0x240000,0x2415e4,0x600000,0x7fc000}) {
                Layout l=app.MakeLayout(address);helpers.Add(new { address=address,code=Util.Hex(l.code),patches=l.patches.ToDictionary(x=>x.Key.ToString(),x=>x.Value) });
            }
            Check(NativeTransport.Opens==initialOpens);
            return new JavaScriptSerializer().Serialize(new {
                simulated_full_double_backups=2,allocation_reused_in_same_boot=device.Allocations==1,
                failure_and_restore_cases=failureCases,workflow_cases=workflows,cleanup_cases=cleanCases,confirmation_cases=confirmationCases,cancel_before_staging_verified=true,
                immutable_first_backup=true,recovery_file_verified=true,unknown_firmware_rejected=true,
                actual_device_opens=NativeTransport.Opens-initialOpens,flash_writes=false,
                spt_bytes=Marshal.SizeOf(typeof(Spt)),packet_bytes=Marshal.SizeOf(typeof(Packet)),
                data_buffer_offset=Marshal.OffsetOf(typeof(Spt),"DataBuffer").ToInt32(),
                cdb_offset=Marshal.OffsetOf(typeof(Spt),"Cdb").ToInt32(),sense_offset=Marshal.OffsetOf(typeof(Packet),"sense").ToInt32(),
                allocation_code=app.bundle.allocation,helpers=helpers
            });
        } finally {
            string resolved=Path.GetFullPath(root),tempRoot=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            Util.Require(resolved.StartsWith(tempRoot,StringComparison.OrdinalIgnoreCase) && Path.GetFileName(resolved).StartsWith("charmera-cmd-",StringComparison.Ordinal),"临时目录清理范围错误");
            if(Directory.Exists(resolved))Directory.Delete(resolved,true);
        }
    }
}
}
