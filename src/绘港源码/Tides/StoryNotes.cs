using PetNest.Contracts;

namespace PetNest.Tides;

/// <summary>剧情记录展示给玩家时隐藏内部关联号，存档和用于查证的原始记录不变。</summary>
public static class StoryNotes
{
    const string priorPlan="没有读取资料，计时不代表学会";

    // 旧的在途课题只容许原有结尾。标题、目标、完成标准、进度和阶段仍由原校验器逐项核对。
    public static Plan ExpectedStudy(Plan expected,Plan saved)=>
        saved.Outcome==expected.Outcome+priorPlan ? expected with {Outcome=saved.Outcome} : expected;

    public static string ForDisplay(Receipt item)
    {
        var text=item.Detail;
        if(string.IsNullOrEmpty(text))return text;
        if(item.Category=="subject")
        {
            const string notice="仅为用户确认，未读取资料或授予技能等级";
            if(text.StartsWith("整理了「") && text.EndsWith("。"+priorPlan,StringComparison.Ordinal))return text[..^priorPlan.Length];
            if(text.StartsWith("完成标准：") && text.EndsWith("。"+notice,StringComparison.Ordinal))return text[..^notice.Length];
        }
        if(item.Category!="quest")return text;
        var parts=text.Split(" · ",StringSplitOptions.None);
        for(int i=0;i<parts.Length;i++)
        {
            var part=parts[i];
            if(i>0 && part.Length==11 && part.StartsWith("依据 ",StringComparison.Ordinal) && part[3..].All(char.IsAsciiHexDigit))
            {
                parts[i]="";
                continue;
            }
            parts[i]=(item.Subject,part) switch
            {
                ("library","完成一班书店编目")=>"完成一班图书编目",
                ("library",_) when part.StartsWith("寄出一封本地",StringComparison.Ordinal)=>"给捡回书签的读者寄封感谢信",
                ("tower","授权展出蓝玻璃片（物品不消耗）")=>"同意展出蓝玻璃片（不消耗）",
                ("kitchen","在店里免费试尝一勺柑橘果酱")=>"在面包房免费尝一勺柑橘果酱",
                _=>part
            };
        }
        return string.Join(" · ",parts.Where(x=>x.Length>0));
    }
}
