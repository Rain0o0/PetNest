using PetNest.Contracts;

namespace PetNest.Tides;

public static class Daylight
{
    public static bool Night(int hour)=>hour is <6 or >=19;
    public static bool Glow(int hour)=>hour is 6 or >=17 and <19;
    public static string Period(int hour)=>hour switch
    {
        <6=>"凌晨", <9=>"清晨", <12=>"上午", <14=>"中午", <17=>"下午", <19=>"傍晚", <22=>"晚上", _=>"深夜"
    };
    public static string Weather(string sky,int hour)=>sky is "晴" or "星夜" ? Night(hour)?"星夜":"晴" : sky;
    public static CommunityDay Here(CommunityDay day, DateTimeOffset now) =>
        day with {Weather=Weather(day.Weather,now.Hour)};
    public static string Stamp(string sky,long arrival)=>Weather(sky,DateTimeOffset.FromUnixTimeMilliseconds(arrival).ToLocalTime().Hour);

    // 22:00–06:00 没有活动时按睡眠代谢；跨边界的时间片拆开算，不给进行中的工作减免。
    public static long Effective(long elapsed,DateTimeOffset now,Run? current)
    {
        if(elapsed<=0 || current!=null) return elapsed;
        const long Hour=3600000, Day=24*Hour;
        long slow=elapsed/Day*(8*Hour), tail=elapsed%Day;
        long end=(long)now.TimeOfDay.TotalMilliseconds+Day;
        long from=end-tail;
        for(int k=0;k<3;k++)
        {
            long boundary=k*Day;
            slow+=Math.Max(0,Math.Min(boundary+6*Hour,end)-Math.Max(boundary-2*Hour,from));
        }
        return elapsed-slow*3/4;
    }
}
