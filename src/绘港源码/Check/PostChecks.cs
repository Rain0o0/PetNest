using System.IO;
using System.Windows.Automation;
using PetNest.Harbor;
namespace Harbor.Check;

internal sealed partial class Screen
{
    internal void PostChecks()
    {
        Go(4); Hit("journal.album");
        var book=HarborPanel.Ledger(panel);
        int day=DateOnly.FromDateTime(clock.Now.Date).DayNumber;
        var pictures=new HashSet<string>();
        var notes=new HashSet<string>();
        foreach(var t in Ticket.Album)
        {
            book.Frank(t,2);
            Require(book.Seal(t)<0,"unearned stamp");
            var r=new Round(t);
            while(!r.Won) Require(r.Move(r.Hint().Cell),"test round");
            book.Finish(r,day);
            book.Frank(t,-1);
            book.Frank(t,3);
            Require(book.Seal(t)<0,"unknown stamp");
        }
        Go(4);
        foreach(var t in Ticket.Album)
        {
            Hit("card."+t.Key);
            var print=All<PostalPrint>(body).Single();
            Require(!print.Reverse && print.Mark<0 && Content.Contains(t.Story.Answer),"reward "+t.Key);
            Hit("post.art");
            Require(print.Reverse && notes.Add(print.Note) && AutomationProperties.GetName(Button("post.art")).Contains(print.Note),"letter "+t.Key);
            Hit("post.ink."+((t.Chapter+1)%3));
            Hit("post.ink."+t.Chapter);
            Require(print.Mark==t.Chapter && book.Seal(t)==t.Chapter,"postage");
            if(t.Key=="tower.2") Picture("ink");
            Hit("post.flip");
            Require(!print.Reverse && Content.Contains(t.Story.Answer),"return");
            var file="print-"+t.Key;
            Picture(file);
            Require(pictures.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(folder,file+".png"))))),"duplicate picture");
            if(t.Key=="green.1")
            {
                Theme();
                Hit("post.art");
                Picture("dark-ink",622,560);
                Hit("post.flip");
                Picture("dark-print");
                Theme();
            }
            Hit("album.back");
        }
        Picture("collect",970,1020);
        var old=new Notebook(folder,false);
        Require(old.Warning==null && old.Count==18 && Ticket.Album.All(t=>old.Seal(t)==t.Chapter),"album restart");
        old.Frank(Ticket.Daily(day),1);
        Require(old.Data.Seals.Count==18,"day ticket");
        Console.WriteLine($"PASS postal cards: {pictures.Count} front views, {notes.Count} unique postscripts, 36 postmark presses; saved, reopened, chapter & daily guards, light/dark, native windows=0");
    }
}
