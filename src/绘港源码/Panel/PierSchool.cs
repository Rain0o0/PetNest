using System.Text.Json;
using PetNest.Tides;

namespace PetNest.Harbor;

// 课表、随堂题、三道研习与岗位试做共用存档编号，查看解析不会触发技能升级。
internal static class PierSchool
{
    internal sealed record Lesson(string Id,string Skill,int Level,string Title,string Concept,string Objective,string Application,
        string Seminar,Exercise Practice,Proof[] Variants);
    sealed record Courses(Lesson[] Lessons);
    static readonly Lesson[] All=Read();

    static Lesson[] Read()
    {
        using var stream=typeof(PierSchool).Assembly.GetManifestResourceStream("PierCourses.json")!;
        return JsonSerializer.Deserialize<Courses>(stream,new JsonSerializerOptions(JsonSerializerDefaults.Web))!.Lessons;
    }

    internal static IEnumerable<KeyValuePair<string,CourseNote>> Notes=>
        All.Select(c=>KeyValuePair.Create(c.Id,new CourseNote(c.Title,c.Objective,c.Application)));

    internal static IEnumerable<Seminar> Labs=>
        All.Select(c=>new Seminar(c.Skill,c.Level,c.Seminar,c.Concept,i=>c.Variants[i]));

    internal static IEnumerable<KeyValuePair<string,Exercise>> Exercises()
    {
        foreach(var c in All) yield return KeyValuePair.Create(c.Id,c.Practice);
        foreach(var entry in PierWork.Names.Values)
        {
            var t=entry.Trial;
            yield return KeyValuePair.Create(entry.Id,new Exercise(t[0],t[1],t[2],t[3],t[4],t[5]));
        }
    }
}
