using System.IO;
using System.Windows;
using System.Windows.Controls;
using PetNest.Desktop;
using PetNest.Infrastructure;
using PetNest.Contracts;

namespace Harbor.Check;
internal sealed partial class Screen
{
    // 旧格式动画首帧加载、卸下和重新装入过程中，桌面装饰应始终跟随默认外形。
    internal void LampCheck()
    {
        var lamp = (Viewbox)avatar.FindName("Lamp");
        var fallback = (Viewbox)avatar.FindName("Pebble");
        var builtin = avatar.Animator.Pack;
        var legacy = new LocalPack(ExampleArt(Path.Combine(folder,"legacy")));
        Require(legacy.Ready, "legacy pack");
        var placed = (IDictionary<string,string>)pet.State.Placed;
        placed.Remove("lamp");
        avatar.RefreshPet();
        var empty = lamp.Visibility;
        placed["lamp"] = "lamp";
        avatar.RefreshPet();
        var native = lamp.Visibility;
        avatar.Animator.Replace(legacy);
        fallback.Visibility = Visibility.Collapsed;
        var first = lamp.Visibility;
        avatar.RefreshPet();
        var refresh = lamp.Visibility;
        avatar.Animator.Replace(builtin);
        var restored = lamp.Visibility;
        avatar.Animator.Replace(legacy);
        fallback.Visibility = Visibility.Collapsed;
        var again = lamp.Visibility;
        bool kept = pet.State.Placed.ContainsKey("lamp");
        placed.Remove("lamp");
        avatar.RefreshPet();
        avatar.Animator.Replace(builtin);
        var removed = lamp.Visibility;
        Console.WriteLine($"lamp: empty={empty} builtin={native} legacy={first} refresh={refresh} return={restored} reselect={again} furniture={kept} removed={removed}");
        Require(empty==Visibility.Collapsed && native==Visibility.Visible && restored==Visibility.Visible && kept && removed==Visibility.Collapsed,"room state");
        Require(first==Visibility.Collapsed && refresh==Visibility.Collapsed && again==Visibility.Collapsed,"lamp covers custom art");
    }
}
