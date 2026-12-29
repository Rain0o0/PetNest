using PetNest.Contracts;

namespace PetNest.Tides;

// 新增与修改仍走账单的同一次记账事务。修改时保留旧手记，只更新下一次到期的来源。
public static class RenewalEdit
{
    public const string Change="update-reminder";
    public static string Caption(string initial,Proposal pending)=>pending.Order.Name==Change?"已更新每月提醒 · ":initial;

    public static string Statement(string initial,Proposal pending)=>pending.Order.Name==Change?
        "UPDATE renewals SET id=$0,due=$2,amount=$3 WHERE service=$1 AND (due<>$2 OR amount<>$3)":initial;
}
