using Godot;
using Pegasus.Day;

namespace Pegasus.UI;

/// <summary>
/// The daytime HUD, instanced once in every day place: header, goal line, stats, key hints,
/// the interact prompt, the activity confirm panel and the shop panel. The goal line, stats and
/// hints step aside while a panel is open, so the panel has the screen to itself.
/// </summary>
public partial class DayHud : CanvasLayer
{
    public DayHeader Header => GetNode<DayHeader>("Header");

    public void Offer(ActivityData activity) => GetNode<ActivityPanel>("ActivityPanel").Offer(activity);

    public void OpenShop(ShopData shop) => GetNode<ShopPanel>("ShopPanel").Open(shop);

    public override void _Process(double delta)
    {
        var panelOpen = GetNode<Control>("ActivityPanel").Visible || GetNode<Control>("ShopPanel").Visible;
        GetNode<Control>("Goal").Visible = !panelOpen;
        GetNode<Control>("Stats").Visible = !panelOpen;
        GetNode<Control>("Hints").Visible = !panelOpen;
    }
}
