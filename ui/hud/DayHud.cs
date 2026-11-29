using Godot;
using Pegasus.Day;

namespace Pegasus.UI;

/// <summary>
/// The daytime HUD, instanced once in every day place: header, stats, key hints,
/// the interact prompt, the activity confirm panel and the shop panel. The stats and hints
/// step aside while a panel is open, since the stats sit bottom right where the panels do.
/// </summary>
public partial class DayHud : CanvasLayer
{
    public DayHeader Header => GetNode<DayHeader>("Header");

    public void Offer(ActivityData activity) => GetNode<ActivityPanel>("ActivityPanel").Offer(activity);

    public void OpenShop(ShopData shop) => GetNode<ShopPanel>("ShopPanel").Open(shop);

    public override void _Process(double delta)
    {
        var panelOpen = GetNode<Control>("ActivityPanel").Visible || GetNode<Control>("ShopPanel").Visible;
        GetNode<Control>("Stats").Visible = !panelOpen;
        GetNode<Control>("Hints").Visible = !panelOpen;
    }
}
