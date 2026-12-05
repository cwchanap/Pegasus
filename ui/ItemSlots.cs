using Godot;
using Pegasus.Core;
using Pegasus.World;

namespace Pegasus.UI;

/// <summary>Item slot buttons (icon over name) shared by the Tab menu and the close-up inventory bar.</summary>
public static class ItemSlots
{
    /// <summary>Item data for an owned id, or a stand-in named after the id if its .tres is missing.</summary>
    public static ItemData Data(string id) => Items.Get(id) ?? new ItemData { Id = id, DisplayName = id };

    public static Button Create(ItemData item, Vector2 size)
    {
        var slot = new Button { ThemeTypeVariation = "ItemSlot", CustomMinimumSize = size };
        var col = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore };
        col.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        col.AddThemeConstantOverride("separation", 8);
        var icon = Icon(item.Icon, 40);
        icon.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        col.AddChild(icon);
        col.AddChild(new Label { Text = item.DisplayName, AutoTranslateMode = Node.AutoTranslateModeEnum.Always, HorizontalAlignment = HorizontalAlignment.Center, ThemeTypeVariation = "ItemSlotName", MouseFilter = Control.MouseFilterEnum.Ignore });
        slot.AddChild(col);
        slot.MouseEntered += slot.GrabFocus;
        return slot;
    }

    /// <summary>A square icon at <paramref name="size"/> px that ignores the mouse (empty if there is no texture).</summary>
    public static TextureRect Icon(Texture2D? texture, float size) => new()
    {
        Texture = texture,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        CustomMinimumSize = new Vector2(size, size),
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public static Panel Empty(Vector2 size) => new() { ThemeTypeVariation = "ItemSlotEmpty", CustomMinimumSize = size };
}
