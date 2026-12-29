using PetNest.Contracts;

namespace PetNest.Tides;

public static class MatchFlow
{
    // 计时赛失误按玩法退回检查点，不改计时、布局、选中项和已记下的失误数。
    public static Board AfterMiss(Board board)
    {
        int keep=board.Kind switch
        {
            "palette" or "shelf"=>board.Progress/3*3,
            "sky"=>0,
            _=>board.Progress
        };
        return keep==board.Progress?board:board with {Progress=keep};
    }
}
