using System.IO;
using System.Text;
using System.Windows.Threading;
using PetNest.Desktop;
using PetNest.Harbor;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    internal static int BackupTest(string folder)
    {
        _=PreviewApplication();
        using var instance=new Screen(folder);
        instance.CaseCheck();
        return 0;
    }
    internal void CaseCheck()
    {
        var dispatcher=Dispatcher.CurrentDispatcher;
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
        void Run(string method,params object[] args)
        {
            var task=(Task)typeof(Studio).GetMethod(method,Private)!.Invoke(panel,args)!;
            var until=DateTime.UtcNow.AddSeconds(12);
            while(!task.IsCompleted && DateTime.UtcNow<until)
            {
                dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(()=>{}));
                Thread.Sleep(3);
            }
            Require(task.IsCompleted,method+" timeout");
            task.GetAwaiter().GetResult();
        }
        Go(5);Settle();Hit("chat.connect");Require(Has("connection.type.Ollama"),"chat connection link");
        Go(6);Settle();Hit("look.manage");Require(Has("look.make"),"missing animation entry");
        Go(7);Settle();Hit("model.quick");Require(Has("connection.type.Ollama"),"missing model entry");
        Go(9);Settle();
        var current=HarborPanel.Ledger(panel);
        current.Data.Practice.Add("code.1");
        current.Study("code.3",true,true);
        current.Record("fish.5",10,true);
        current.DisplayFish(5);
        current.Tides.Provision=current.Tides.Circuit=true;
        string path=Path.Combine(folder,"with.petlife"),legacy=Path.Combine(folder,"old.petlife");
        Run("ExportTo",path);
        var payload=File.ReadAllBytes(path);
        Require(current.Tides.Provision && current.Tides.Circuit,"capture changed settings");
        var shelf=new LifeShelf(folder);
        var first=shelf.Save(payload);
        string Destination()
        {
            string target=Path.Combine(folder,Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(target);
            return Path.Combine(target,"harbor.sqlite3");
        }
        foreach(byte[] packet in new[]{payload,shelf.Read(first)})
        {
            var next=Destination();
            HarborPanel.SettleLife(packet,next,pet.Book);
            var ledger=new Notebook(Path.GetDirectoryName(next)!,false);
            Require(ledger.Warning==null && ledger.Data.Practice.Contains("code.1") && ledger.Tides.Studies.Contains("code.3") &&
                ledger.Tides.FishSketch==5 && !ledger.Tides.Circuit && !ledger.Tides.Provision,"lost record or autorun");
            using var data=new Store(next);
            Require(data.ExportLife(false).Length>80,"no core");
        }
        Hit("backup.books");
        Require(Content.Contains("不附手册"),"backup toggle");
        Run("ExportTo",legacy);
        byte[] original=File.ReadAllBytes(legacy);
        string dest=Destination();
        HarborPanel.SettleLife(original,dest,pet.Book);
        Require(original.AsSpan().SequenceEqual(save.ExportLife(false)) && File.Exists(dest) && !File.Exists(Path.Combine(Path.GetDirectoryName(dest)!,"tide-notebook.json")),"legacy changed");
        var valid=TravelCase.Capture(current);
        byte[] broken=(byte[])payload.Clone();broken[^2]^=1;
        int counts=0;
        void RejectBad(byte[] input)
        {
            var d=Destination();
            try{HarborPanel.SettleLife(input,d,pet.Book);}
            catch(InvalidDataException){Require(!Directory.EnumerateFiles(Path.GetDirectoryName(d)!).Any(),"partial import");counts++;return;}
            throw new Exception("unexpected import");
        }
        RejectBad(broken);
        RejectBad(payload[..100]);
        RejectBad(TravelCase.Pack(new byte[120],valid));
        foreach(string invalid in new[]{"[]","null","{\"Format\":0}","{\"Format\":1,\"Format\":1}","{\"Prefs\":12}","{\"Runs\":{\"waves\":null}}","{\"Reels\":{\"-1\":23}}"})
            RejectBad(TravelCase.Pack(original,(valid.Harbor,Encoding.UTF8.GetBytes(invalid))));
        var protectedTarget=Destination();
        var existing=Path.Combine(Path.GetDirectoryName(protectedTarget)!,"tide-notebook.json");
        File.WriteAllText(existing,"kept");
        try {HarborPanel.SettleLife(payload,protectedTarget,pet.Book);throw new Exception("overwrote an existing file");}
        catch(IOException) { Require(File.ReadAllText(existing)=="kept" && !File.Exists(protectedTarget),"replaced prior book"); }
        Console.WriteLine($"PASS: actual UI .petlife + snapshot reopen both books, no auto settings; old format identical, corrupt={counts}, no overwrite; appearance & offline model links");
        CheckHidden();
    }
}
