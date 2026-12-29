using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PetNest.Application;
using PetNest.Desktop;
using PetNest.Domain;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    [DllImport("user32.dll",EntryPoint="PrivateExtractIconsW",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern uint ExtractMark(string file,int index,int x,int y,out nint ico,out uint id,uint count,uint flags);
    [DllImport("user32.dll",EntryPoint="DestroyIcon")]
    static extern bool ReleaseMark(nint icon);
    [DllImport("user32.dll",EntryPoint="SendMessageW")]
    static extern nint AskMark(nint handle,uint message,nint type,nint extra);

    // 在隔离桌面通过系统提取程序图标，并读取两个未显示窗口实际提供给任务栏的大小图标。
    internal static int NativeMark(string folder)
    {
        _=PreviewApplication();
        void Inspect(nint ico,string name,int requested)
        {
            Require(ico!=0,"no HICON "+name);
            var source=Imaging.CreateBitmapSourceFromHIcon(ico,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            var image=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
            int n=image.PixelWidth;
            Require(n>=16 && n==image.PixelHeight && (requested==0 || n==requested),"incorrect icon "+name);
            var pixels=new byte[n*n*4];
            image.CopyPixels(pixels,n*4,0);
            int green=0,white=0,empty=0;
            for(int i=0;i<pixels.Length;i+=4)
            {
                if(pixels[i+3]<70) empty++;
                else if(pixels[i+1]-pixels[i+2]>36 && pixels[i]-pixels[i+2]>24) green++;
                else if(pixels[i+2]>200 && pixels[i+1]>205) white++;
            }
            Require(green>n*n/6 && empty>=n*n/20 && white>n*n/15,$"blank/unexpected icon {name} {n}x{n}: {green},{white},{empty}");
            using var output=File.Create(Path.Combine(folder,name+".png"));
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(image));
            png.Save(output);
        }
        var file=Path.Combine(folder,"PetNest.exe");
        foreach(int size in new[]{16,20,24,32,40,48,64,96,128,256})
        {
            Require(ExtractMark(file,0,size,size,out var icon,out uint id,1,0)==1 && icon!=0,"icon resource missing "+size);
            try {Inspect(icon,"exe-"+size,size);}
            finally {ReleaseMark(icon);}
        }
        using var store=new Store(":memory:");
        var pet=new Companion(Handbook.Load(),store,new Clock());
        var prefs=new Settings{Top=false,SkinKey="builtin"};
        var avatar=new PetWindow(pet,prefs,null);
        var studio=new Studio(pet,avatar,prefs,true,()=>{},folder);
        try
        {
            foreach(Window w in new Window[]{studio,avatar})
            {
                var handle=new WindowInteropHelper(w).EnsureHandle();
                Require(handle!=0 && !w.IsVisible && !w.IsActive,"native handle");
                foreach(int type in new[]{0,1}) Inspect(AskMark(handle,0x7F,type,0),w.GetType().Name+"-"+type,0);
            }
        }
        finally {studio.Exit();avatar.Close();}
        Console.WriteLine("PASS native icon sizes=10 (16–256); WM_GETICON small + big = 4, pixel checks=14, no activation.");
        return 0;
    }
}
