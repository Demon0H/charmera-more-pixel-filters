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
using System.Net;
using System.Web.Script.Serialization;
using Microsoft.Win32.SafeHandles;

namespace CharmeraCmd {
public static class I18n {
    [DllImport("kernel32.dll")] static extern ushort GetUserDefaultUILanguage();
    public static bool Resolve(string requested,string systemLanguage) {
        string value=String.IsNullOrWhiteSpace(requested) || requested.Trim().Equals("auto",StringComparison.OrdinalIgnoreCase)?systemLanguage:requested;
        return value!=null && (value.Equals("zh",StringComparison.OrdinalIgnoreCase) || value.StartsWith("zh-",StringComparison.OrdinalIgnoreCase));
    }
    static bool InitialLanguage() {
        string requested=Environment.GetEnvironmentVariable("MORE_PIXEL_FILTERS_LANG");
        if(!String.IsNullOrWhiteSpace(requested) && !requested.Trim().Equals("auto",StringComparison.OrdinalIgnoreCase))return Resolve(requested.Trim(),"en");
        try { return Resolve(null,System.Globalization.CultureInfo.GetCultureInfo((int)GetUserDefaultUILanguage()).Name); }
        catch { return false; }
    }
    public static bool Zh=InitialLanguage();
    static readonly Dictionary<string,string> English=new Dictionary<string,string> {{"\u76d8\u7b26\u683c\u5f0f\u9519\u8bef","Invalid drive letter"},
{"\u65e0\u6cd5\u6253\u5f00\u76f8\u673a\u76d8\u7b26","Cannot open the camera volume"},
{"USB \u547d\u4ee4\u5931\u8d25\uff1aWin32={0}\uff0cSCSI={1}\uff0c\u957f\u5ea6={2}","USB command failed: Win32={0}, SCSI={1}, length={2}"},
{"ARM \u8df3\u8f6c\u5730\u5740\u8d8a\u754c","ARM branch address out of range"},
{"\u6587\u4ef6\u5df2\u5b58\u5728\u4e14\u5185\u5bb9\u4e0d\u540c\uff0c\u672a\u8986\u76d6\uff1a","Existing file differs; not overwritten: "},
{"\u76f8\u673a USB \u6807\u8bc6\u4e0d\u5339\u914d","Camera USB identity mismatch"},
{"\u8c03\u8bd5\u6865\u63e1\u624b\u5931\u8d25","Debug bridge handshake failed"},
{"\u672a\u68c0\u6d4b\u5230\u652f\u6301\u7684\u8c03\u8bd5\u6865\u56fa\u4ef6","Supported debug bridge firmware not detected"},
{"\u62d2\u7edd\u672a\u5217\u5165\u767d\u540d\u5355\u7684 USB \u547d\u4ee4","USB command is not allowlisted"},
{"RAM \u8bfb\u53d6\u5730\u5740\u8d8a\u754c","RAM read address out of bounds"},
{"RAM \u8bfb\u53d6\u957f\u5ea6\u8d8a\u754c","RAM read length out of bounds"},
{"RAM \u5199\u5165\u8303\u56f4\u9519\u8bef","Invalid RAM write range"},
{"\u62d2\u7edd\u8303\u56f4\u5916 RAM \u5199\u5165","RAM write is outside the allowed range"},
{"RAM \u539f\u503c\u4e0d\u5339\u914d\uff1a","RAM value mismatch at: "},
{"RAM \u5199\u5165\u8bfb\u56de\u4e0d\u4e00\u81f4","RAM write readback mismatch"},
{"\u5347\u7ea7\u6587\u4ef6\u540d\u683c\u5f0f\u9519\u8bef","Invalid upgrade filename"},
{"\u6062\u590d\u6587\u4ef6\u4f4d\u7f6e\u6216\u7248\u672c\u9519\u8bef","Invalid recovery file path or firmware version"},
{"\u672a\u77e5\u5185\u7f6e\u5347\u7ea7\u5305","Unknown bundled firmware package"},
{"\u5347\u7ea7\u6587\u4ef6\u957f\u5ea6\u6216\u6587\u4ef6\u5934\u9519\u8bef","Invalid upgrade file length or header"},
{"\u5347\u7ea7\u5305\u54c8\u5e0c\u4e0d\u5339\u914d","Upgrade package hash mismatch"},
{"\u5347\u7ea7\u5185\u5bb9\u4e0e\u5b8c\u6574\u76ee\u6807\u56fa\u4ef6\u4e0d\u5339\u914d","Upgrade content does not match the complete target firmware"},
{"\u5347\u7ea7\u6821\u9a8c\u548c\u9519\u8bef","Upgrade checksum mismatch"},
{"\u5347\u7ea7\u65f6\u95f4\u6233\u4e0d\u4e00\u81f4","Upgrade timestamp mismatch"},
{"\u8bf7\u63d2\u5165 SD \u5361\u5e76\u8fde\u63a5\u76f8\u673a\u3002","Insert the SD card and connect the camera."},
{"\u68c0\u6d4b\u5230\u591a\u53f0\u76f8\u673a\uff0c\u8bf7\u53ea\u4fdd\u7559\u4e00\u53f0\u3002","Multiple cameras detected. Connect only one."},
{"\u56fa\u4ef6\u8bfb\u53d6\u4f8b\u7a0b\u4e0d\u5339\u914d\uff0c\u5df2\u505c\u6b62\u64cd\u4f5c","Firmware read routines do not match; operation stopped"},
{"RAM \u5de5\u4f5c\u533a\u8d8a\u754c","RAM arena out of bounds"},
{"\u8bfb\u53d6\u8f85\u52a9\u4ee3\u7801\u8303\u56f4\u9519\u8bef","Read helper exceeds its allowed range"},
{"F001 \u5df2\u88ab\u4fee\u6539","F001 is already modified"},
{"\u76f8\u673a\u5806\u8fb9\u754c\u5f02\u5e38","Invalid camera heap bounds"},
{"RAM \u5206\u914d\u5931\u8d25\u6216\u8d8a\u754c","RAM allocation failed or is out of bounds"},
{"F001 \u6062\u590d\u5931\u8d25","F001 restoration failed"},
{"\u5de5\u4f5c\u533a\u6807\u8bb0\u68c0\u67e5\u5931\u8d25","RAM ownership marker check failed"},
{"RAM \u7f13\u51b2\u533a\u54e8\u5175\u88ab\u4fee\u6539","RAM buffer guard was modified"},
{"SPI \u8bfb\u53d6\u504f\u79fb\u8d8a\u754c","SPI read offset out of bounds"},
{"SPI \u8bfb\u53d6\u5931\u8d25","SPI read failed"},
{"\u5de5\u4f5c\u533a\u4e0d\u5c5e\u4e8e\u5f53\u524d\u5f00\u673a","RAM arena does not belong to the current boot"},
{"\u8f85\u52a9\u4ee3\u7801\u8bfb\u56de\u4e0d\u4e00\u81f4","Read helper verification failed"},
{"\u7269\u7406 Flash \u8bc6\u522b\u9875\u4e0d\u5339\u914d","Physical Flash identity page mismatch"},
{"\u5feb\u901f\u8bfb\u53d6\u54cd\u5e94\u4e0d\u5339\u914d","Fast read response mismatch"},
{"  \u5907\u4efd {0}/2\uff1a{1}%","  Backup {0}/2: {1}%"},
{"\u4e24\u6b21\u5b8c\u6574 Flash \u8bfb\u53d6\u4e0d\u4e00\u81f4\uff0c\u5df2\u505c\u6b62","Repeated full Flash reads differ; operation stopped"},
{"  \u5907\u4efd {0}/2\uff1a100%","  Backup {0}/2: 100%"},
{"\u4e34\u65f6 RAM \u5165\u53e3\u6062\u590d\u5931\u8d25\uff1b\u8bf7\u91cd\u542f\u76f8\u673a\u540e\u91cd\u8bd5\u3002","Temporary RAM handler restoration failed. Restart the camera before retrying."},
{"\u4e34\u65f6 RAM \u5165\u53e3\u672a\u6062\u590d","Temporary RAM handler was not restored"},
{"F001 \u54cd\u5e94\u672a\u6062\u590d","F001 response was not restored"},
{"\u5907\u4efd\u5185\u5bb9\u3001\u53cc\u4efd\u4e00\u81f4\u6027\u6216\u7248\u672c\u68c0\u67e5\u5931\u8d25","Backup contents, matching reads, or firmware version check failed"},
{"\u6ca1\u6709\u53ef\u7528\u7684\u9996\u6b21\u5907\u4efd\uff1b\u8bf7\u5148\u9009\u62e9 2 \u5907\u4efd","No valid first backup found. Select 2 to back up first"},
{"\u5f53\u524d\u7248\u672c\u4e0d\u652f\u6301\u6062\u590d","Current firmware version cannot be restored with this tool"},
{"\u5907\u4efd\u5c3e\u90e8\u5305\u542b\u6570\u636e\uff0c\u4e0d\u80fd\u7528 SD \u5347\u7ea7\u5668\u5b8c\u6574\u6062\u590d","Backup tail contains data; the SD updater cannot fully restore it"},
{"\u6062\u590d\u56fa\u4ef6\u65f6\u95f4\u6233\u9519\u8bef","Invalid recovery firmware timestamp"},
{"\u6062\u590d\u9996\u6b21\u5907\u4efd\u56fa\u4ef6","Restore the first preserved firmware backup"},
{"\u5f53\u524d\u56fa\u4ef6\u4e0e\u5347\u7ea7\u5305\u4e0d\u5339\u914d","Current firmware does not match this upgrade package"},
{"SD \u6839\u76ee\u5f55\u5df2\u6709\u5347\u7ea7\u6587\u4ef6\uff0c\u8bf7\u5148\u5904\u7406","The SD root already contains an upgrade file. Resolve it first"},
{"SD \u5361\u5199\u56de\u6821\u9a8c\u5931\u8d25","SD writeback verification failed"},
{"SD \u5361\u6700\u7ec8\u6587\u4ef6\u6821\u9a8c\u5931\u8d25","Final SD file verification failed"},
{"\u5df2\u6709\u672a\u5b8c\u6210\u5347\u7ea7\u8bb0\u5f55","An unfinished upgrade record already exists"},
{"\u9700\u8981\u5f53\u524d\u76f8\u673a\u7684\u53cc\u4efd\u5907\u4efd","A matching double backup of this camera is required"},
{"\u5f85\u5347\u7ea7\u6587\u4ef6\u540d\u9519\u8bef","Invalid pending upgrade filename"},
{"\u5347\u7ea7\u6587\u4ef6\u5df2\u53d8\u5316\uff0c\u672a\u5220\u9664","Upgrade file has changed; it was not deleted"},
{"\u5b9e\u9645\u56fa\u4ef6\u4e0e\u76ee\u6807\u4e0d\u4e00\u81f4\uff0c\u4fdd\u7559\u5347\u7ea7\u6587\u4ef6\u548c\u5907\u4efd","Actual firmware differs from the target; upgrade file and backups retained"},
{"\n\u8bf7\u65ad\u5f00 USB\uff0c\u786e\u8ba4\u7535\u91cf\u5145\u8db3\u540e\u5173\u673a\u518d\u5f00\u673a\uff0c\u7b49\u5f85 Upgrade \u5230 100%\u3002","\nDisconnect USB, check battery charge, power off and on, then wait for Upgrade to reach 100%."},
{"\u5347\u7ea7\u671f\u95f4\u4e0d\u8981\u65ad\u7535\u6216\u62d4\u5361\u3002\u5b8c\u6210\u540e\u91cd\u65b0\u5f00\u673a\u5e76\u63a5\u56de USB\uff0c\u7a0b\u5e8f\u4f1a\u81ea\u52a8\u7ee7\u7eed\u3002","Do not interrupt power or remove the card during upgrade. Reboot and reconnect USB when finished; the tool will continue."},
{"\u7b49\u5f85\u76f8\u673a\u5347\u7ea7\u540e\u63a5\u56de\u2026","Waiting for the camera to reconnect after upgrade..."},
{"\u672a\u77e5\u64cd\u4f5c","Unknown action"},
{"\u8bf7\u5148\u63d2\u5165 SD \u5361\u5e76\u8fde\u63a5 USB\u3002","Insert the SD card and connect USB."},
{"\u5df2\u8fde\u63a5\u76f8\u673a\uff0c\u6b63\u5728\u53cc\u4efd\u5907\u4efd\u2026","Camera connected. Reading two complete backups..."},
{"\u5907\u4efd\u5df2\u4fdd\u5b58\uff1a","Backup saved: "},
{"\u5907\u4efd\u5b8c\u6210\uff0c\u9996\u6b21\u5907\u4efd\u5df2\u4fdd\u7559\uff1a","Backup complete. First backup preserved: "},
{"\u76ee\u6807\uff1a","Target: "},
{"\u4e0a\u6b21\u5347\u7ea7\u5df2\u9a8c\u8bc1\uff0c\u5347\u7ea7\u6587\u4ef6\u5df2\u6e05\u7406\u3002","Previous upgrade verified; its upgrade file was removed."},
{"\u5df2\u64a4\u56de\u6b64\u524d\u5c1a\u672a\u6267\u884c\u7684\u5347\u7ea7\u6587\u4ef6\u3002","The previous unexecuted upgrade file was withdrawn."},
{"\u5df2\u5b89\u88c5\u6b64\u7248\u672c\uff0c\u65e0\u9700\u91cd\u590d\u5347\u7ea7\u3002","This version is already installed; no upgrade is needed."},
{"\u5347\u7ea7\u6587\u4ef6\u5df2\u51c6\u5907\u5e76\u8bfb\u56de\u6821\u9a8c\u3002","Upgrade file staged and readback verified."},
{"\u5df2\u91cd\u65b0\u8fde\u63a5\uff0c\u6b63\u5728\u9a8c\u8bc1\u5b9e\u9645\u56fa\u4ef6\u2026","Reconnected. Verifying the actual firmware..."},
{"\u6062\u590d\u6210\u529f\uff0c\u5b9e\u9645\u56fa\u4ef6\u4e00\u81f4\uff0c\u5347\u7ea7\u6587\u4ef6\u5df2\u6e05\u7406\u3002","Restore succeeded. Actual firmware matches; upgrade file removed."},
{"\u5347\u7ea7\u6210\u529f\uff0c\u5b9e\u9645\u56fa\u4ef6\u4e00\u81f4\uff0c\u5347\u7ea7\u6587\u4ef6\u5df2\u6e05\u7406\u3002","Upgrade succeeded. Actual firmware matches; upgrade file removed."},
{"\u66f4\u591a\u50cf\u7d20\u6ee4\u955c \u00b7 CHARMERA","More Pixel Filters | CHARMERA"},
{"\u5907\u4efd\u4fdd\u5b58\u5f53\u524d\u5b8c\u6574\u56fa\u4ef6\uff1b\u6062\u590d\u4f7f\u7528\u9996\u6b21\u5907\u4efd\u3002","Backup saves the current full firmware; restore uses the first preserved backup."},
{"\n0 \u9000\u51fa\n1 \u4e00\u952e\u5b89\u88c5\uff08\u81ea\u52a8\u5907\u4efd\uff09\n2 \u5907\u4efd\u539f\u56fa\u4ef6\n3 \u6062\u590d\u539f\u56fa\u4ef6","\n0 Exit\n1 Install (automatic backup)\n2 Back up current firmware\n3 Restore first backup"},
{"\u8bf7\u9009\u62e9 [0-3]\uff1a","Choose [0-3/L]: "},
{"\u8bf7\u8f93\u5165 0\u30011\u30012 \u6216 3\u3002","Enter 0, 1, 2, 3, or L."},
{"\n\u672a\u5b8c\u6210\uff1a","\nNot completed: "}};
    static I18n() {
        English["刷写可能导致相机变砖或数据丢失，后果由你自行承担，本项目及作者不负责。"]="Flashing may brick the camera or cause data loss. You accept these risks; the project and authors are not responsible.";
        English["输入小写 yes 继续，其他输入取消："]="Type lowercase yes to continue; anything else cancels: ";
        English["已取消，未准备新的升级文件。"]="Cancelled. No new upgrade file was staged.";
        English["正在下载并校验备用恢复固件…"]="Downloading and verifying the recovery firmware...";
        English["备用恢复固件已保存："]="Recovery firmware saved: ";
        English["备用固件保留调试桥、没有新增滤镜，不是纯原厂固件；仅在 SD 升级入口仍可启动时用于恢复。"]="Recovery firmware retains the debug bridge, has no added filters, and is not unmodified stock firmware. Recovery requires a working SD updater.";
        English["下载的备用固件校验失败，未准备升级文件。"]="Recovery download verification failed. No upgrade file was staged.";
        English["下载文件位置错误"]="Invalid download destination";
        English["仅适用于 KODAK CHARMERA。不会读取或备份刷前固件；USB 标识不能确认硬件批次兼容。"]="KODAK CHARMERA only. Pre-flash firmware is not read or backed up; the USB identity cannot establish hardware revision compatibility.";
        English["恢复公共备用固件（保留调试桥，无新增滤镜）"]="Restore the shared recovery firmware (debug bridge retained, no added filters)";
        English["未完成的升级记录与相机盘符不匹配"]="Pending upgrade record does not match the camera volume";
        English["未开放固件读取；升级后无法验证，请保留恢复包和升级记录。"]="Firmware reads are unavailable after upgrading. Keep the recovery package and upgrade record.";
        English["安装前下载备用恢复固件；恢复优先使用已有本机备份。"]="Download recovery firmware before installing; restore prefers an existing local backup.";
        English["\n0 退出\n1 一键安装 / 更新\n2 下载备用恢复固件\n3 恢复固件"]="\n0 Exit\n1 Install / update\n2 Download recovery firmware\n3 Restore firmware";
        English["安装顺序：调试桥 → 双份备份 → 像素滤镜。"]="Installation order: debug bridge -> double backup -> pixel filters.";
        English["\n0 退出\n1 一键安装（刷桥 → 备份 → 滤镜）\n2 下载备用恢复固件\n3 恢复固件"]="\n0 Exit\n1 Install (bridge -> backup -> filters)\n2 Download recovery firmware\n3 Restore firmware";
        English["首次刷桥会覆盖现有固件，目前无法备份刷桥前的原厂固件。仅适用于 KODAK CHARMERA，不能保证所有硬件批次兼容。"]="The first bridge flash overwrites the existing firmware. Pre-bridge stock firmware cannot currently be backed up. KODAK CHARMERA only; compatibility with every hardware revision is not guaranteed.";
        English["正在下载并校验初始调试桥…"]="Downloading and verifying the initial debug bridge...";
        English["初始 USB 调试桥（无新增滤镜）"]="Initial USB debug bridge (no added filters)";
        English["调试桥未生效，已停止；不会继续刷入滤镜。"]="The debug bridge is not active. Stopped without staging the filter firmware.";
        English["刷桥后的双份备份已校验并保留；这不是刷桥前的原厂备份。"]="Two matching post-bridge backups have been verified and preserved. They are not a backup of the pre-bridge stock firmware.";
        English["刷桥到 100% 后：关机取卡 → 不插卡开机等待 5 秒 → 保持开机插回 SD 卡 → 接回 USB，中途不要再关机。"]="After the bridge upgrade reaches 100%: power off and remove the card -> power on without a card and wait 5 seconds -> insert the card while the camera stays on -> reconnect USB without powering off again.";
        English["首次桥文件会再次触发升级；请按上述顺序接回，让工具验证备份后删除它。"]="The initial bridge file would trigger another upgrade. Reconnect in the order above so the tool can verify the backup and remove it.";
        English["请选择的操作需要先完成调试桥安装和备份。"]="Complete debug bridge installation and backup before continuing.";
        English["升级期间不要断电或拔卡。"]="Do not interrupt power or remove the card during the upgrade.";
    }
    public static string T(string key) { return Zh?key:English[key]; }
}

public interface ITransport : IDisposable { byte[] Command(byte[] cdb, int size, byte[] incoming); }

public sealed class UsbCommandException : InvalidOperationException {
    public readonly int Win32Error,ScsiStatus,ExpectedLength,ActualLength;
    public readonly byte[] Cdb,Sense;
    public UsbCommandException(byte[] cdb,int error,int status,int expected,int actual,byte[] sense)
        : base(String.Format(I18n.T("USB 命令失败：Win32={0}，SCSI={1}，长度={2}"),error,status,actual)+
            " [CDB="+Util.Hex(cdb)+", expected="+expected+", sense="+Util.Hex(sense??new byte[0])+"]") {
        Cdb=(byte[])cdb.Clone();Sense=sense==null?new byte[0]:(byte[])sense.Clone();
        Win32Error=error;ScsiStatus=status;ExpectedLength=expected;ActualLength=actual;
    }
    public bool ReadRejected { get { return Win32Error==0 && ScsiStatus==2 && ActualLength==0 && Cdb.Length==16 && Cdb[0]==0xfd && Cdb[1]==0x28; } }
}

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
        Util.Require(System.Text.RegularExpressions.Regex.IsMatch(drive, @"^[A-Za-z]:$"), I18n.T("盘符格式错误"));
        Opens++;
        handle=CreateFile(@"\\.\"+drive, 0xc0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if(handle.IsInvalid) { int e=Marshal.GetLastWin32Error();handle.Dispose();throw new Win32Exception(e,I18n.T("无法打开相机盘符")); }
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
            if(!ok || output.spt.ScsiStatus!=0 || output.spt.DataTransferLength!=size)
                throw new UsbCommandException(cdb,error,output.spt.ScsiStatus,size,(int)output.spt.DataTransferLength,output.sense);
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
        Require(address%4==0 && target%4==0 && delta>=-(1L<<25) && delta<(1L<<25),I18n.T("ARM 跳转地址越界"));
        return 0xeb000000|((uint)(delta>>2)&0xffffff);
    }
    public static void SaveNew(string path,byte[] raw) {
        using(var f=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)) { f.Write(raw,0,raw.Length);f.Flush(true); }
    }
    public static void SaveSame(string path,byte[] raw) {
        if(File.Exists(path))Require(Same(File.ReadAllBytes(path),raw),I18n.T("文件已存在且内容不同，未覆盖：")+path);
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
            Util.Require(Encoding.ASCII.GetString(inquiry,8,28)=="GENPLUS USB-MSDC DISK A 1.00",I18n.T("相机 USB 标识不匹配"));
            if(bridge) {
                Util.Require(Util.Same(Send(Cdb(0xf0,0xf0,0),2,null),Encoding.ASCII.GetBytes("GP")),I18n.T("调试桥握手失败"));
                Util.Require(Read(0)==0xe59ff018 && Read(0x2a9a0)==0xe3510001,I18n.T("未检测到支持的调试桥固件"));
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
        Util.Require(inquiry||read||write||f0,I18n.T("拒绝未列入白名单的 USB 命令"));
    }
    public byte[] Send(byte[] c,int size,byte[] incoming) { ValidateCommand(c,size,incoming);return io.Command(c,size,incoming); }
    public uint Read(uint address) {
        Util.Require(address%4==0 && address<=0x2000000-4,I18n.T("RAM 读取地址越界"));
        byte[] b=Send(Cdb(0xfd,0x28,address),4,null);
        return ((uint)b[0]<<24)|((uint)b[1]<<16)|((uint)b[2]<<8)|b[3];
    }
    public byte[] Words(uint address,int bytes) {
        Util.Require(bytes>=0 && bytes%4==0 && (ulong)address+(uint)bytes<=0x2000000,I18n.T("RAM 读取长度越界"));
        byte[] b=new byte[bytes];for(int i=0;i<bytes;i+=4)Util.Put(b,i,Read(address+(uint)i));return b;
    }
    public void Permit(IEnumerable<uint> addresses) {
        allowed=new HashSet<uint>(addresses);
        Util.Require(allowed.All(a=>a%4==0 && a<0x2000000),I18n.T("RAM 写入范围错误"));
    }
    public void Write(uint address,uint value,uint expected) {
        Util.Require(allowed.Contains(address),I18n.T("拒绝范围外 RAM 写入"));
        Util.Require(Read(address)==expected,I18n.T("RAM 原值不匹配：")+address.ToString("x"));
        byte[] b={(byte)(value>>24),(byte)(value>>16),(byte)(value>>8),(byte)value};
        Send(Cdb(0xfd,0x2a,address),4,b);
        Util.Require(Read(address)==value,I18n.T("RAM 写入读回不一致"));
    }
    public void Dispose() { io.Dispose(); }
}

public sealed class Package {
    public string id,name,filename,from_sha256,to_sha256,file_sha256,source_path;
    public string[] from_sha256s;
}
public sealed class Bundle {
    public Dictionary<string,string[]> verified_variants;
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
    public bool source_unverified;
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
    public Func<string,string> WaitBridge;
    public Func<bool> ConfirmUpgrade;
    public Func<string,byte[]> Download;
    public Func<Package> GetRecovery;
    public Func<Package> GetBridge;
    public App(string source,string data) {
        bundle=json.Deserialize<Bundle>(source);Data=Path.GetFullPath(data);image=Convert.FromBase64String(bundle.image);
        Validate(bundle.package);
        Open=(drive,bridge)=>new Session(new NativeTransport(drive),bridge);
        Find=Detect;ReadBackup=Backup;Wait=Reconnect;ConfirmUpgrade=ConfirmFlash;
        Download=url=> { ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;using(var client=new WebClient())return client.DownloadData(url); };
        GetRecovery=DownloadRecovery;
        GetBridge=DownloadBridge;WaitBridge=ReconnectBridge;
    }
    public static string Inflate(string encoded) {
        using(var m=new MemoryStream(Convert.FromBase64String(encoded)))
        using(var g=new GZipStream(m,CompressionMode.Decompress))
        using(var r=new StreamReader(g,Encoding.UTF8))return r.ReadToEnd();
    }
    public T ReadJson<T>(string path) { return json.Deserialize<T>(File.ReadAllText(path,Encoding.UTF8)); }
    public void SaveJson(string path,object value) { Util.SaveNew(path,new UTF8Encoding(false).GetBytes(json.Serialize(value))); }
    public string PendingPath { get { return Path.Combine(Data,"pending-upgrade.json"); } }
    public IEnumerable<string> Targets(Package p) {
        string[] variants;
        return bundle.verified_variants!=null && bundle.verified_variants.TryGetValue(p.to_sha256,out variants)?new[]{p.to_sha256}.Concat(variants):new[]{p.to_sha256};
    }
    public HashSet<string> Supported() { return new HashSet<string>(Sources(bundle.package).Concat(Targets(bundle.package)).Concat(bundle.verified_variants==null?Enumerable.Empty<string>():bundle.verified_variants.Values.SelectMany(x=>x))); }
    public string[] Sources(Package p) { return p.from_sha256s??new[]{p.from_sha256}; }
    public byte[] Validate(Package p) {
        var match=System.Text.RegularExpressions.Regex.Match(p.filename??"",@"^JH_5408(\d{12})_([0-9A-F]{8})\.bin$");
        Util.Require(match.Success,I18n.T("升级文件名格式错误"));
        byte[] raw;
        if(p.source_path!=null) {
            string path=Path.GetFullPath(p.source_path),recovery=Path.GetFullPath(Path.Combine(Data,"recovery"))+Path.DirectorySeparatorChar;
            Util.Require(path.StartsWith(recovery,StringComparison.OrdinalIgnoreCase) && Path.GetFileName(path)==p.filename && Supported().Contains(p.to_sha256),I18n.T("恢复文件位置或版本错误"));
            raw=File.ReadAllBytes(path);
        } else { Util.Require(p.filename==bundle.package.filename,I18n.T("未知内置升级包"));raw=image; }
        Util.Require(raw.Length==0x1e0000 && Encoding.ASCII.GetString(raw,0,4)=="SPII",I18n.T("升级文件长度或文件头错误"));
        Util.Require(Util.Hash(raw)==p.file_sha256,I18n.T("升级包哈希不匹配"));
        byte[] full=new byte[0x200000];Array.Copy(raw,full,raw.Length);for(int i=raw.Length;i<full.Length;i++)full[i]=255;
        Util.Require(Util.Hash(full)==p.to_sha256,I18n.T("升级内容与完整目标固件不匹配"));
        Util.Require(Util.Sum(raw)==Convert.ToUInt32(match.Groups[2].Value,16),I18n.T("升级校验和错误"));
        string stamp=Encoding.ASCII.GetString(raw,0x218c4,12);
        // Only the original, byte-pinned bridge uses an external timestamp to avoid a stock-version skip.
        bool initialBridge=p.id=="usb-debug-bridge-bootstrap" && p.filename=="JH_5408202611020010_0F065D54.bin" &&
            p.file_sha256=="af8d0870607bc681ac1f5e858bb827a96255db41bbe9afb3578af33cf6e5cc0d" &&
            p.to_sha256=="af780ac2dc4ca3a146d6bbdb5670c5f2584f41aa20535d16ad1762cdde1703e9" && stamp=="202505201029";
        Util.Require(stamp==match.Groups[1].Value || initialBridge,I18n.T("升级时间戳不一致"));
        return raw;
    }
    public string Detect() {
        List<string> found=new List<string>();
        foreach(var d in DriveInfo.GetDrives()) {
            if(d.Name[0]<'D'||d.Name[0]>'Z'||d.DriveType!=DriveType.Removable)continue;
            string drive=d.Name.Substring(0,2);
            try { using(var r=Open(drive,false))found.Add(drive); } catch(Win32Exception) {} catch(IOException) {} catch(InvalidOperationException) {}
        }
        Util.Require(found.Count==1,found.Count==0?I18n.T("请插入 SD 卡并连接相机。"):I18n.T("检测到多台相机，请只保留一台。"));
        return found[0];
    }
    public void CheckBridge(Session r) {
        foreach(var seg in bundle.segments) {
            uint address=Convert.ToUInt32(seg.Key,16);byte[] raw=Util.Bytes(seg.Value);
            Util.Require(Util.Same(r.Words(address,raw.Length),raw),I18n.T("固件读取例程不匹配，已停止操作"));
        }
    }
    byte[] Original { get { return Util.Bytes(bundle.f001); } }
    byte[] Cookie { get { return Util.Bytes(bundle.cookie); } }
    public Layout MakeLayout(uint arena) {
        Util.Require(arena%4==0 && arena>=0x1ae750 && arena<=0x800000-0x4000,I18n.T("RAM 工作区越界"));
        Layout l=new Layout { arena=arena,helper=arena+0x3a00,buf=(arena+0x13f)&~31U,meta=arena+0x280,code=Util.Bytes(bundle.reader) };
        Util.Put(l.code,0x24,Util.Branch(l.helper+0x24,0x119c));Util.Put(l.code,0x3c,l.meta);
        Util.Put(l.code,0x44,l.buf);Util.Put(l.code,0x48,l.buf);
        l.patches=new Dictionary<uint,uint> { {Session.Entry+4,Util.Branch(Session.Entry+4,l.helper)},
            {Session.Entry+12,0xe1a00000},{Session.Entry+16,0xe3a01c01},{Session.Entry+32,0xe2411c01} };
        l.old=l.patches.ToDictionary(x=>x.Key,x=>Util.Word(Original,(int)(x.Key-Session.Entry)));
        Util.Require(l.code.Length==76 && l.helper+l.code.Length<=arena+0x4000 && l.buf+272<l.meta,I18n.T("读取辅助代码范围错误"));
        return l;
    }
    uint Arena(Session r) {
        string path=Path.Combine(Data,"ram-arena.json");
        if(File.Exists(path)) {
            var old=ReadJson<Dictionary<string,object>>(path);uint a=Convert.ToUInt32(old["address"]);
            if(a>=0x1ae750 && a<=0x800000-0x4000 && Util.Same(r.Words(a,16),Cookie))return a;
        }
        byte[] saved=r.Words(Session.Entry,44);Util.Require(Util.Same(saved,Original),I18n.T("F001 已被修改"));
        uint lower=r.Read(0x10b048),upper=r.Read(0x10b04c);
        Util.Require(lower>=0x1ae750 && lower<upper && upper<=0x2000000,I18n.T("相机堆边界异常"));
        r.Permit(new[]{Session.Entry+4,Session.Entry+8,Session.Entry+12});
        uint address=0;byte[] alloc=Util.Bytes(bundle.allocation);
        try {
            foreach(int i in new[]{4,8,12})r.Write(Session.Entry+(uint)i,Util.Word(alloc,i),Util.Word(saved,i));
            r.Send(Session.Cdb(0xf0,1,0),1,null);address=r.Read(Session.Entry+4);
            Util.Require(address>=lower && (ulong)address+0x4000<=upper && address%4==0 && address<=0x800000-0x4000,I18n.T("RAM 分配失败或越界"));
        } finally {
            foreach(int i in new[]{12,8,4}) { uint a=Session.Entry+(uint)i,old=Util.Word(saved,i),cur=r.Read(a);if(cur!=old)r.Write(a,old,cur); }
            Util.Require(Util.Same(r.Words(Session.Entry,44),saved) && r.Send(Session.Cdb(0xf0,1,0),1,null)[0]==0,I18n.T("F001 恢复失败"));
        }
        r.Permit(Enumerable.Range(0,4).Select(i=>address+(uint)i*4));
        for(int i=0;i<16;i+=4)r.Write(address+(uint)i,Util.Word(Cookie,i),r.Read(address+(uint)i));
        Util.Require(Util.Same(r.Words(address,16),Cookie),I18n.T("工作区标记检查失败"));
        string tmp=path+".new-"+Guid.NewGuid().ToString("N");SaveJson(tmp,new{address=address});
        if(File.Exists(path))File.Delete(path);File.Move(tmp,path);return address;
    }
    void Guards(Session r,Layout l) {
        Util.Require(r.Words(l.buf-16,16).All(x=>x==165) && r.Words(l.buf+256,16).All(x=>x==90),I18n.T("RAM 缓冲区哨兵被修改"));
    }
    byte[] Page(Session r,Layout l,uint offset,bool fast) {
        Util.Require(offset%256==0 && offset<=0x1fff00,I18n.T("SPI 读取偏移越界"));
        r.Write(l.meta,offset,r.Read(l.meta));
        if(!fast) {
            try { r.Write(Session.Entry+4,l.patches[Session.Entry+4],l.old[Session.Entry+4]);r.Send(Session.Cdb(0xf0,1,0),1,null); }
            finally { uint cur=r.Read(Session.Entry+4);if(cur!=l.old[Session.Entry+4])r.Write(Session.Entry+4,l.old[Session.Entry+4],cur); }
            Util.Require(r.Read(l.meta+4)==0,I18n.T("SPI 读取失败"));return r.Words(l.buf,256);
        }
        byte[] raw=r.Send(Session.Cdb(0xf0,1,0),256,null);Util.Require(r.Read(l.meta+4)==0,I18n.T("SPI 读取失败"));return raw;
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
            Util.Require(Util.Same(r.Words(l.arena,16),Cookie),I18n.T("工作区不属于当前开机"));
            foreach(var p in l.old)Util.Require(r.Read(p.Key)==p.Value,I18n.T("F001 已被修改"));
            for(int i=0;i<l.code.Length;i+=4)r.Write(l.helper+(uint)i,Util.Word(l.code,i),r.Read(l.helper+(uint)i));
            Util.Require(Util.Same(r.Words(l.helper,l.code.Length),l.code),I18n.T("辅助代码读回不一致"));
            for(uint a=l.buf-16;a<l.buf;a+=4)r.Write(a,0xa5a5a5a5,r.Read(a));
            for(uint a=l.buf+256;a<l.buf+272;a+=4)r.Write(a,0x5a5a5a5a,r.Read(a));
            string hash=null;List<uint> changed=new List<uint>();
            try {
                byte[] header=Page(r,l,0,false),bridge=Page(r,l,0x2ab00,false);
                Util.Require(Util.Same(header,Util.Bytes(bundle.header)) && Util.Same(bridge,Util.Bytes(bundle.bridge_page)),I18n.T("物理 Flash 识别页不匹配"));Guards(r,l);
                foreach(uint a in new[]{Session.Entry+12,Session.Entry+16,Session.Entry+32,Session.Entry+4}) { changed.Add(a);r.Write(a,l.patches[a],l.old[a]); }
                Util.Require(Util.Same(Page(r,l,0,true),header) && Util.Same(Page(r,l,0x2ab00,true),bridge),I18n.T("快速读取响应不匹配"));
                for(int pass=1;pass<=2;pass++) {
                    byte[] raw=new byte[0x200000];DateTime last=DateTime.UtcNow;
                    for(uint offset=0;offset<raw.Length;offset+=256) {
                        Array.Copy(Page(r,l,offset,true),0,raw,offset,256);
                        if((DateTime.UtcNow-last).TotalSeconds>5) { Console.WriteLine(I18n.T("  备份 {0}/2：{1}%"),pass,(offset+256)*100/raw.Length);last=DateTime.UtcNow; }
                    }
                    Guards(r,l);string now=Util.Hash(raw);
                    Util.Require(hash==null || hash==now,I18n.T("两次完整 Flash 读取不一致，已停止"));hash=now;
                    Util.SaveNew(Path.Combine(dest,"current-postbridge-pass"+pass+".bin"),raw);
                    Console.WriteLine(I18n.T("  备份 {0}/2：100%"),pass);
                }
            } finally {
                Exception restoration=null;
                foreach(uint a in changed.AsEnumerable().Reverse()) {
                    try { uint cur=r.Read(a);if(cur!=l.old[a])r.Write(a,l.old[a],cur); }
                    catch(Exception e) { restoration=e; }
                }
                if(restoration!=null)throw new InvalidOperationException(I18n.T("临时 RAM 入口恢复失败；请重启相机后重试。"),restoration);
                foreach(var p in l.old)Util.Require(r.Read(p.Key)==p.Value,I18n.T("临时 RAM 入口未恢复"));
                Util.Require(r.Send(Session.Cdb(0xf0,1,0),1,null)[0]==0,I18n.T("F001 响应未恢复"));Guards(r,l);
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
            Util.Hash(a)==record.sha256 && Util.Same(a,b) && Supported().Contains(record.sha256),I18n.T("备份内容、双份一致性或版本检查失败"));return a;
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
        Util.Require(record!=null,I18n.T("没有可用的首次备份；请先选择 2 备份"));Directory.CreateDirectory(dir);
        foreach(int pass in new[]{1,2})Util.SaveSame(Path.Combine(dir,"current-postbridge-pass"+pass+".bin"),raw);
        record=json.Deserialize<BackupRecord>(json.Serialize(record));record.directory=dir;record.source_directory=source;
        record.kind="first preserved local backup; not necessarily factory firmware";SaveJson(index,record);return record;
    }
    public Package Recovery(BackupRecord current) {
        var original=Remember(null);byte[] full=VerifyPair(original.directory,original);
        Util.Require(Supported().Contains(current.sha256),I18n.T("当前版本不支持恢复"));
        Util.Require(full.Skip(0x1e0000).All(x=>x==255),I18n.T("备份尾部包含数据，不能用 SD 升级器完整恢复"));
        byte[] raw=Util.Slice(full,0,0x1e0000);string stamp=Encoding.ASCII.GetString(raw,0x218c4,12);
        Util.Require(System.Text.RegularExpressions.Regex.IsMatch(stamp,@"^\d{12}$"),I18n.T("恢复固件时间戳错误"));
        string name="JH_5408"+stamp+"_"+Util.Sum(raw).ToString("X8")+".bin",dir=Path.Combine(Data,"recovery");Directory.CreateDirectory(dir);
        string path=Path.Combine(dir,name);Util.SaveSame(path,raw);
        Package p=new Package { id="restore-original",name=I18n.T("恢复首次备份固件"),filename=name,source_path=path,from_sha256=current.sha256,
            to_sha256=original.sha256,file_sha256=Util.Hash(raw) };Validate(p);return p;
    }
    public static Package SharedRecovery() {
        return new Package { id="shared-bridge-recovery",name=I18n.T("恢复公共备用固件（保留调试桥，无新增滤镜）"),
            filename="JH_5408202505201029_0F065D54.bin",
            file_sha256="af8d0870607bc681ac1f5e858bb827a96255db41bbe9afb3578af33cf6e5cc0d",
            to_sha256="af780ac2dc4ca3a146d6bbdb5670c5f2584f41aa20535d16ad1762cdde1703e9" };
    }
    public static Package InitialBridge() {
        Package p=SharedRecovery();p.id="usb-debug-bridge-bootstrap";
        p.name=I18n.T("初始 USB 调试桥（无新增滤镜）");p.filename="JH_5408202611020010_0F065D54.bin";return p;
    }
    public Package DownloadVerified(Package p,string url) {
        string dir=Path.Combine(Data,"recovery");Directory.CreateDirectory(dir);
        Util.Require(Path.GetFileName(p.filename)==p.filename && System.Text.RegularExpressions.Regex.IsMatch(p.filename??"",@"^JH_5408\d{12}_[0-9A-F]{8}\.bin$"),I18n.T("下载文件位置错误"));
        string path=Path.Combine(dir,p.filename);p.source_path=path;
        if(File.Exists(path)) { Validate(p);return p; }
        byte[] raw=Download(url);
        Util.Require(raw!=null && raw.Length==0x1e0000 && Util.Hash(raw)==p.file_sha256,I18n.T("下载的备用固件校验失败，未准备升级文件。"));
        // Validate through a temporary file in the recovery directory before publishing it locally.
        string checkDir=Path.Combine(dir,Guid.NewGuid().ToString("N"));Directory.CreateDirectory(checkDir);
        string checkPath=Path.Combine(checkDir,p.filename);
        try {
            Util.SaveNew(checkPath,raw);p.source_path=checkPath;Validate(p);
            File.Move(checkPath,path);p.source_path=path;Validate(p);return p;
        } finally {
            p.source_path=path;
            if(File.Exists(checkPath))File.Delete(checkPath);
            Directory.Delete(checkDir);
        }
    }
    public Package DownloadRecovery() {
        Console.WriteLine(I18n.T("正在下载并校验备用恢复固件…"));Package p=SharedRecovery();
        p=DownloadVerified(p,"https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/firmware/recovery/"+p.filename);
        Console.WriteLine(I18n.T("备用恢复固件已保存：")+p.source_path);return p;
    }
    public Package DownloadBridge() {
        Console.WriteLine(I18n.T("正在下载并校验初始调试桥…"));Package p=InitialBridge();
        return DownloadVerified(p,"https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/firmware/bridge/"+p.filename);
    }
    public string StageFiles(string drive,Package p,string current) {
        Util.Require(Sources(p).Contains(current),I18n.T("当前固件与升级包不匹配"));return CopyUpgrade(drive,p);
    }
    string CopyUpgrade(string drive,Package p) {
        byte[] raw=Validate(p);string root=Util.Root(drive);
        Util.Require(Directory.GetFiles(root,"JH_*.bin").Length==0,I18n.T("SD 根目录已有升级文件，请先处理"));
        string target=Path.Combine(root,p.filename),temp=Path.Combine(root,"charmera-upgrade.tmp");
        bool created=false;
        try {
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) { created=true;f.Write(raw,0,raw.Length);f.Flush(true); }
            Util.Require(Util.Hash(File.ReadAllBytes(temp))==p.file_sha256,I18n.T("SD 卡写回校验失败"));File.Move(temp,target);created=false;
            Util.Require(Util.Hash(File.ReadAllBytes(target))==p.file_sha256,I18n.T("SD 卡最终文件校验失败"));return target;
        } finally { if(created && File.Exists(temp))File.Delete(temp); }
    }
    public void Stage(string drive,Package p,BackupRecord record) {
        Util.Require(!File.Exists(PendingPath),I18n.T("已有未完成升级记录"));
        Util.Require(record.drive==drive && record.two_reads_identical,I18n.T("需要当前相机的双份备份"));
        using(var r=Open(drive,true))CheckBridge(r);
        string target=StageFiles(drive,p,record.sha256);
        SaveJson(PendingPath,new Pending { drive=drive,package=p,backup_directory=record.directory,filename=Path.GetFileName(target) });
    }
    string OwnedFile(string drive,Pending pending) {
        Util.Require(System.Text.RegularExpressions.Regex.IsMatch(pending.filename??"",@"^JH_5408\d{12}_[0-9A-F]{8}\.bin$"),I18n.T("待升级文件名错误"));
        string path=Path.Combine(Util.Root(drive),pending.filename);
        if(File.Exists(path))Util.Require(Util.Hash(File.ReadAllBytes(path))==pending.package.file_sha256,I18n.T("升级文件已变化，未删除"));return path;
    }
    public void Cancel(string drive) {
        Pending pending=ReadJson<Pending>(PendingPath);string path=OwnedFile(drive,pending);if(File.Exists(path))File.Delete(path);
        string dir=Path.Combine(Data,"cancelled-upgrades");Directory.CreateDirectory(dir);File.Move(PendingPath,Path.Combine(dir,Guid.NewGuid().ToString("N")+".json"));
    }
    public BackupRecord Complete(string drive,BackupRecord record) {
        Pending pending=ReadJson<Pending>(PendingPath);
        Util.Require(record.drive==drive && record.two_reads_identical && Targets(pending.package).Contains(record.sha256),I18n.T("实际固件与目标不一致，保留升级文件和备份"));
        string path=OwnedFile(drive,pending);if(File.Exists(path))File.Delete(path);
        File.Move(PendingPath,Path.Combine(record.directory,"completed-upgrade.json"));return record;
    }
    public string Reconnect(string drive) {
        Console.WriteLine(I18n.T("\n请断开 USB，确认电量充足后关机再开机，等待 Upgrade 到 100%。"));
        Console.WriteLine(I18n.T("升级期间不要断电或拔卡。完成后重新开机并接回 USB，程序会自动继续。"));
        return WaitConnection(drive);
    }
    public string ReconnectBridge(string drive) {
        Console.WriteLine(I18n.T("\n请断开 USB，确认电量充足后关机再开机，等待 Upgrade 到 100%。"));
        Console.WriteLine(I18n.T("升级期间不要断电或拔卡。"));
        Console.WriteLine(I18n.T("刷桥到 100% 后：关机取卡 → 不插卡开机等待 5 秒 → 保持开机插回 SD 卡 → 接回 USB，中途不要再关机。"));
        Console.WriteLine(I18n.T("首次桥文件会再次触发升级；请按上述顺序接回，让工具验证备份后删除它。"));
        return WaitConnection(drive);
    }
    string WaitConnection(string drive) {
        while(true) { try { using(var r=Open(drive,false)) {} } catch(Win32Exception) { break; } catch(IOException) { break; } catch(InvalidOperationException) { break; }Thread.Sleep(1000); }
        Console.WriteLine(I18n.T("等待相机升级后接回…"));
        while(true) { try { return Find(); } catch(Win32Exception) {} catch(IOException) {} catch(InvalidOperationException) {}Thread.Sleep(1000); }
    }
    public bool ConfirmFlash() {
        Console.WriteLine(I18n.T("刷写可能导致相机变砖或数据丢失，后果由你自行承担，本项目及作者不负责。"));
        Console.Write(I18n.T("输入小写 yes 继续，其他输入取消："));
        if(String.Equals((Console.ReadLine()??"").Trim(),"yes",StringComparison.Ordinal))return true;
        Console.WriteLine(I18n.T("已取消，未准备新的升级文件。"));return false;
    }
    bool CanReadBridge(string drive) {
        try { using(var r=Open(drive,true))CheckBridge(r);return true; }
        catch(UsbCommandException e) { if(e.ReadRejected)return false;throw; }
    }
    BackupRecord CheckedBackup(string drive) {
        Console.WriteLine(I18n.T("已连接相机，正在双份备份…"));BackupRecord record=ReadBackup(drive);
        VerifyPair(record.directory,record);Console.WriteLine(I18n.T("备份已保存：")+record.directory);return record;
    }
    BackupRecord VerifyUpgrade(string drive) {
        try { BackupRecord record=ReadBackup(drive);VerifyPair(record.directory,record);return Complete(drive,record); }
        catch(UsbCommandException e) {
            if(e.ReadRejected)throw new InvalidOperationException(I18n.T("未开放固件读取；升级后无法验证，请保留恢复包和升级记录。"),e);
            throw;
        }
    }
    public void RunAction(string action) {
        Util.Require(action=="install"||action=="download"||action=="restore",I18n.T("未知操作"));Directory.CreateDirectory(Data);
        Package spare=GetRecovery();
        if(action=="download") { Console.WriteLine(I18n.T("备用固件保留调试桥、没有新增滤镜，不是纯原厂固件；仅在 SD 升级入口仍可启动时用于恢复。"));return; }
        Console.WriteLine(I18n.T("请先插入 SD 卡并连接 USB。"));string drive=Find();
        using(var r=Open(drive,false)) {}
        bool hadOriginal=File.Exists(Path.Combine(Data,"original-firmware","record.json"));
        bool readable=CanReadBridge(drive);BackupRecord record=null;
        // A pending bridge is completed and removed before any filter file can be staged.
        if(File.Exists(PendingPath)) {
            Pending pending=ReadJson<Pending>(PendingPath);
            Util.Require(pending.drive==null || pending.drive==drive,I18n.T("未完成的升级记录与相机盘符不匹配"));
            Validate(pending.package);OwnedFile(drive,pending);
            if(pending.package.id=="usb-debug-bridge-bootstrap") {
                if(!readable) {
                    Console.WriteLine(I18n.T("首次刷桥会覆盖现有固件，目前无法备份刷桥前的原厂固件。仅适用于 KODAK CHARMERA，不能保证所有硬件批次兼容。"));
                    if(!ConfirmUpgrade()) { Cancel(drive);return; }
                    if(!File.Exists(OwnedFile(drive,pending)))CopyUpgrade(drive,pending.package);
                    drive=WaitBridge(drive);readable=CanReadBridge(drive);
                }
                Util.Require(readable,I18n.T("调试桥未生效，已停止；不会继续刷入滤镜。"));
                record=CheckedBackup(drive);Complete(drive,record);Remember(record);
                Console.WriteLine(I18n.T("刷桥后的双份备份已校验并保留；这不是刷桥前的原厂备份。"));
            } else if(!readable) {
                // Withdraw an older direct-install file before installing the bridge.
                Cancel(drive);Console.WriteLine(I18n.T("已撤回此前尚未执行的升级文件。"));
            }
        }
        if(!readable) {
            Package bridge=GetBridge();Validate(bridge);
            Console.WriteLine(I18n.T("首次刷桥会覆盖现有固件，目前无法备份刷桥前的原厂固件。仅适用于 KODAK CHARMERA，不能保证所有硬件批次兼容。"));
            if(!ConfirmUpgrade())return;
            using(var r=Open(drive,false)) {}
            string bridgeFile=CopyUpgrade(drive,bridge);
            SaveJson(PendingPath,new Pending { drive=drive,package=bridge,filename=Path.GetFileName(bridgeFile),source_unverified=true });
            drive=WaitBridge(drive);
            Util.Require(CanReadBridge(drive),I18n.T("调试桥未生效，已停止；不会继续刷入滤镜。"));
            record=CheckedBackup(drive);Complete(drive,record);Remember(record);
            Console.WriteLine(I18n.T("刷桥后的双份备份已校验并保留；这不是刷桥前的原厂备份。"));
        }
        if(record==null)record=CheckedBackup(drive);
        Remember(record);
        Package package=action=="restore"?(hadOriginal?Recovery(record):spare):bundle.package;
        if(action=="restore" && package.id!="restore-original")package.from_sha256=record.sha256;
        Validate(package);Console.WriteLine(I18n.T("目标：")+(action=="restore"?package.name:"More Pixel Filters | H 400x300 / L 200x150"));
        if(File.Exists(PendingPath)) {
            Pending pending=ReadJson<Pending>(PendingPath);
            if(Targets(pending.package).Contains(record.sha256)) {
                Complete(drive,record);Console.WriteLine(I18n.T("上次升级已验证，升级文件已清理。"));
            } else if(package.to_sha256!=pending.package.to_sha256) {
                Cancel(drive);Console.WriteLine(I18n.T("已撤回此前尚未执行的升级文件。"));
            }
        }
        if(Targets(package).Contains(record.sha256)) { Console.WriteLine(I18n.T("已安装此版本，无需重复升级。"));return; }
        Util.Require(Sources(package).Contains(record.sha256),I18n.T("当前固件与升级包不匹配"));
        if(action=="restore" && package.id=="shared-bridge-recovery")Console.WriteLine(I18n.T("备用固件保留调试桥、没有新增滤镜，不是纯原厂固件；仅在 SD 升级入口仍可启动时用于恢复。"));
        if(!ConfirmUpgrade()) { if(File.Exists(PendingPath))Cancel(drive);return; }
        if(!File.Exists(PendingPath)) {
            Stage(drive,package,record);
        } else {
            string target=OwnedFile(drive,ReadJson<Pending>(PendingPath));
            if(!File.Exists(target))StageFiles(drive,package,record.sha256);
        }
        Console.WriteLine(I18n.T("升级文件已准备并读回校验。"));
        drive=Wait(drive);Console.WriteLine(I18n.T("已重新连接，正在验证实际固件…"));VerifyUpgrade(drive);
        Console.WriteLine(action=="restore"?I18n.T("恢复成功，实际固件一致，升级文件已清理。"):I18n.T("升级成功，实际固件一致，升级文件已清理。"));
    }
    public void Menu() {
        Console.WriteLine(I18n.T("更多像素滤镜 · CHARMERA"));Console.WriteLine(I18n.T("安装顺序：调试桥 → 双份备份 → 像素滤镜。"));
        while(true) {
            Console.WriteLine(I18n.T("\n0 退出\n1 一键安装（刷桥 → 备份 → 滤镜）\n2 下载备用恢复固件\n3 恢复固件"));
            Console.WriteLine("L Language / \u8bed\u8a00");
            Console.Write(I18n.T("请选择 [0-3]："));
            string choice=Console.ReadLine();if(choice==null||choice.Trim()=="0")return;choice=choice.Trim();
            if(choice.Equals("L",StringComparison.OrdinalIgnoreCase)) { I18n.Zh=!I18n.Zh;continue; }
            if(choice!="1"&&choice!="2"&&choice!="3") { Console.WriteLine(I18n.T("请输入 0、1、2 或 3。"));continue; }
            try { RunAction(choice=="1"?"install":choice=="2"?"download":"restore"); }
            catch(Exception e) {
                Directory.CreateDirectory(Data);File.WriteAllText(Path.Combine(Data,"last-error.txt"),e.ToString(),new UTF8Encoding(false));
                Console.WriteLine(I18n.T("\n未完成：")+e.Message);
            }
        }
    }
}
}
