using System.IO;
using PetNest.Application;
using PetNest.Domain;
using PetNest.Harbor;
using PetNest.Infrastructure;

namespace Harbor.Check;

internal sealed partial class Screen
{
    /// <summary>用两个发行版各自的程序库读写临时档；不复制或迁移本机玩家档案。</summary>
    internal static int QuietUpgrade(string mode,string path)
    {
        string area=Path.GetFullPath(path);
        string marker=Path.Combine(area,"synthetic-data-only");
        Require(Path.GetFileName(area)=="quiet-upgrade","unexpected fixture name");
        bool seed=mode=="quiet-seed", returning=mode=="quiet-reopen";
        if(seed)
        {
            Require(!Directory.Exists(area),"seed must be fresh");
            Directory.CreateDirectory(area);
            File.WriteAllText(marker,"PetNest 0.36 → Beta 0.4.0 test");
        }
        Require(File.ReadAllText(marker)=="PetNest 0.36 → Beta 0.4.0 test","unrecognized profile");
        var book=Handbook.Load();
        Console.WriteLine("synthetic "+mode+" catalog "+book.Revision);
        static void Finish(Companion pet)
        {
            pet.SkipPreview(TimeSpan.FromMilliseconds(pet.Current!.Plan.Duration+250));
            Require(pet.Current==null,"unfinished");
        }
        foreach(string key in new[]{"audit","music.3","library"})
        {
            string db=Path.Combine(area,key+".sqlite3");
            Require(File.Exists(db)!=seed,"wrong database phase");
            var clock=new Clock();
            if(!seed) clock.Skip(TimeSpan.FromHours(returning ? 5 : 3));
            using var disk=new Store(db);
            var pet=new Companion(book,disk,clock);
            if(key=="library")
            {
                if(seed)
                {
                    pet.Start(book.Courses["code.1"]);Finish(pet);
                    pet.Start(book.Jobs["archive"]);Finish(pet);
                    foreach(string command in new[]{"accept","advance","advance","advance"})
                        pet.Quest(pet.Neighbourhood().Single(s=>s.Person.Id==key),command);
                }
                var original=pet.Recent().Where(r=>r.Category=="quest").ToArray();
                Require(original.Length==4 && original.Count(r=>r.Detail.Contains(" · 依据 "))==2 &&
                    original.Any(r=>r.Detail.Contains("给捡回书签的读者寄封感谢信")) && pet.Neighbourhood().Single(s=>s.Person.Id==key).Status=="done" &&
                    pet.State.Minor==2400,"old story records changed");
                if(mode=="quiet-upgrade")
                {
                    var shown=original.Select(HarborPanel.ReceiptDetails).ToArray();
                    Require(shown.All(d=>!d.Contains(" · 依据 ") && !d.Contains("不联网")) &&
                        shown.Any(d=>d.Contains("捡回书签的读者")),"legacy tale rendered incorrectly");
                }
                Console.WriteLine("library: four original receipts, two references, letter and wallet intact");
                continue;
            }
            bool job=key=="audit";
            string skill=job?"money":"music";
            var plan=job?book.Jobs[key]:book.Courses[key];
            if(seed)
            {
                for(int i=1;i<=2;i++){ pet.Start(book.Courses[skill+"."+i]);Finish(pet); }
                pet.Start(plan);
                pet.SkipPreview(TimeSpan.FromSeconds(12));pet.Pause();
                Require(pet.Current is { Paused:true, Elapsed:12000 } && pet.State.Minor==0,"seed: "+key);
                Console.WriteLine(key+": paused at 12s");
                continue;
            }
            if(!returning)
            {
                Require(pet.Current is {Paused:true,Elapsed:12000} run && run.Plan.Id==key && run.Plan.Outcome==plan.Outcome,"old snapshot: "+key);
                if(job) {pet.Resume();Finish(pet);}
                else pet.Stop(pet.Current!.Key);
                long before=pet.State.Minor;
                pet.Start(plan);
                Require(pet.Current!.Plan.Outcome==plan.Outcome,"saved plan differs");
                long pay=pet.Current.Plan.Pay*100L;
                Finish(pet);
                Require(pet.State.Minor==before+pay && (job?before==pay:pet.State.Skills[skill]==3),"completion: "+key);
                string exported=Path.Combine(area,key+"-import.sqlite3");
                Store.ImportLife(disk.ExportLife(false),exported,book);
                using var imported=new Store(exported);
                var copy=new Companion(book,imported,clock);
                Require(copy.State.Minor==pet.State.Minor && copy.State.Skills[skill]==pet.State.Skills[skill] &&
                    copy.Current==null && pet.Unread>0 && copy.Unread==0 &&
                    copy.Recent().SequenceEqual(pet.Recent()),"backup journal changed or old notices replayed: "+key);
                File.WriteAllText(Path.Combine(area,key+".state"),pet.State.Minor+":"+pet.State.Skills[skill]+":"+pet.Unread);
                Console.WriteLine(key+": old snapshot retained, new plan started and completed, backup restored, history intact, no repeated notices");
            }
            else
            {
                Require(pet.Current==null && File.ReadAllText(Path.Combine(area,key+".state"))==
                    pet.State.Minor+":"+pet.State.Skills[skill]+":"+pet.Unread,"backward read: "+key);
                if(job)
                {
                    pet.Start(plan);
                    Require(pet.Current!.Plan.Outcome==plan.Outcome,"previous content unavailable");
                    pet.Pause();pet.Stop(pet.Current.Key);
                }
                Console.WriteLine(key+": compatible with previous edition");
            }
        }
        Console.WriteLine("PASS "+mode+": three synthetic SQLite profiles");
        return 0;
    }
}
