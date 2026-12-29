using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Harbor.Check;

internal sealed partial class Screen
{
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Startup
    {
        public int Size;
        public nint Reserved;
        public string? Desktop;
        public nint Title;
        public int X,Y,Width,Height,XCount,YCount,Fill,Flags;
        public short Show,ReservedBytes;
        public nint Buffer,Input,Output,Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ProcessHandles
    {
        public nint Process,Thread;
        public uint ProcessId,ThreadId;
    }

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateProcessW(string application,StringBuilder command,nint processAttributes,
        nint threadAttributes,bool inheritHandles,uint flags,nint environment,string workingDirectory,
        ref Startup startup,out ProcessHandles handles);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool CloseHandle(nint handle);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern uint WaitForSingleObject(nint handle,uint ms);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetExitCodeProcess(nint handle,out uint code);

    // 让 WPF、输入法及窗口都在独立进程的专用桌面初始化。父进程不切换显示桌面。
    internal static int IsolatedProcess(string mode,string path)
    {
        var name="PetNestCheck_"+Guid.NewGuid().ToString("N");
        var desk=CreateDesktopW(name,0,0,0,0x1FF,0);
        if(desk==0) throw new Win32Exception(Marshal.GetLastWin32Error(),"CreateDesktopW");
        var folder=Directory.CreateDirectory(Path.GetFullPath(path)).FullName;
        var handles=new ProcessHandles();
        try
        {
            string host=Environment.ProcessPath!;
            var command=new StringBuilder().Append('"').Append(host).Append('"');
            if(string.Equals(Path.GetFileNameWithoutExtension(host),"dotnet",StringComparison.OrdinalIgnoreCase))
                command.Append(" \"").Append(Assembly.GetExecutingAssembly().Location).Append('"');
            command.Append(' ').Append(mode).Append(" \"").Append(Path.TrimEndingDirectorySeparator(folder)).Append("\" ").Append(name);
            var info=new Startup{Size=Marshal.SizeOf<Startup>(),Desktop=name};
            if(!CreateProcessW(host,command,0,0,false,0x08000000,0,Environment.CurrentDirectory,ref info,out handles))
                throw new Win32Exception(Marshal.GetLastWin32Error(),"CreateProcess on test desktop");
            uint budget=mode=="folio-frames" || mode.StartsWith("folio-workshop",StringComparison.Ordinal)?600000u:60000u;
            Require(WaitForSingleObject(handles.Process,budget)==0,"private fixture exit timeout");
            if(!GetExitCodeProcess(handles.Process,out uint result)) throw new Win32Exception(Marshal.GetLastWin32Error());
            foreach(var (file,destination) in new[]{("native.stdout",Console.Out),("native.stderr",Console.Error)})
            {
                var output=Path.Combine(folder,file);
                if(File.Exists(output)) destination.Write(File.ReadAllText(output));
                else throw new InvalidOperationException("private desktop not initialized: "+result);
            }
            Require(result==0,"fixture process exit "+result);
            Console.WriteLine("PASS isolated STA: verified private desktop, test process exit=0");
            return 0;
        }
        finally
        {
            if(handles.Thread!=0) CloseHandle(handles.Thread);
            if(handles.Process!=0) CloseHandle(handles.Process);
            if(!CloseDesktop(desk)) throw new Win32Exception(Marshal.GetLastWin32Error(),"CloseDesktop");
        }
    }

    internal static void VerifyDesktop(string[] args)
    {
        var name=new StringBuilder(256);
        Require(args.Length==3 && args[2].StartsWith("PetNestCheck_") && Guid.TryParseExact(args[2][13..],"N",out _) &&
            GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out _) &&
            name.ToString()==args[2],"stop: not on dedicated test desktop");
        StreamWriter Output(string file)=>new(new FileStream(Path.Combine(args[1],file),FileMode.CreateNew,FileAccess.Write,FileShare.Read),new UTF8Encoding(false)){AutoFlush=true};
        Console.SetOut(Output("native.stdout"));
        Console.SetError(Output("native.stderr"));
    }
}
