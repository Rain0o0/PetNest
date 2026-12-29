using System.Globalization;

namespace PetNest.Tides;

public static class Reminders
{
    public static bool Invalid(DateTimeOffset when,DateTimeOffset now) =>
        when<=now || when>now.AddYears(5);

    public static string Normalize(string value)
    {
        var time=value.Trim();
        return time.Length==4 && time[1]==':' && char.IsAsciiDigit(time[0]) ? "0"+time : time;
    }

    public static bool Parse(string value,out TimeOnly result) =>
        TimeOnly.TryParseExact(Normalize(value),"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out result);
}
