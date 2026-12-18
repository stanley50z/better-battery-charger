using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace BetterBatteryCharger;

// Redirect the game's existing drag so it owns the transfer, restrictions and cancellation.
[HarmonyPatch]
public sealed class ModEntry : IMod
{
    private static ModLog log;
    private static ConfigEntry<bool> requireShift;
    private static bool enabled;
    private static TreeNodeRender heldCell, heldLight;
    private static ConditionalWeakTable<GameItemElement, List<GameItem>> displayed = new();

    // The Mods menu stores this choice across saves.
    public void Init(ModManifest manifest)
    {
        log = new ModLog(manifest);
        requireShift = ModHelper.GetConfig(manifest.ID).Define("require_shift", false, "Controls",
            () => "Require Shift",
            () => "Hold either Shift key while left-dragging a battery. Without Shift, drag the whole charger.");
    }

    public void OnEnable()
    {
        enabled = true;
        log.Log($"Enabled on {ModHelper.GetGameVersion()}");
    }

    public void OnDisable()
    {
        enabled = false;
        RestoreCharger();
        displayed = new();
        log.Log("Disabled");
    }

    // GameGridInventory can sort in place during a slot search without repainting the
    // charger. Keep the exact identities in the order MachineRecharger just drew them.
    [HarmonyPostfix, HarmonyPatch(typeof(GameItemElement), nameof(GameItemElement.HandleInnateModSprite))]
    internal static void RememberOrder(GameItemElement __instance)
    {
        if (!enabled || __instance.identifier != "recharger") return;
        displayed.Remove(__instance);
        if (MachineHelper.GetBodyStorage(__instance, 0) is GameGridInventory grid)
            displayed.Add(__instance, grid.childItems);
    }

    // Use the original press location only after the game recognizes a drag. Leave clicks alone.
    [HarmonyPrefix, HarmonyPatch(typeof(ItemMouseDragHandler), "StartDrag")]
    private static void PickBattery(ref GameItemElement ___currentItem, Vector3 ___lastMouseClickedPosition,
        KeyCode ___lastMouseClickedKey)
    {
        var charger = ___currentItem;
        if (!enabled || ___lastMouseClickedKey != KeyCode.Mouse0 || charger?.identifier != "recharger")
            return;
        if (requireShift.Value && !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift))
            return;

        try
        {
            if (charger.parentInventory == null || GeneralHelper.IsDisplayOnly(charger) ||
                MachineHelper.GetBodyStorage(charger, 0) is not GameGridInventory grid)
                return;

            // MachineRecharger draws childItems in order, then the cover, then one light per
            // battery when powered. The displayed order can differ from the internal grid.
            if (!displayed.TryGetValue(charger, out var cells)) cells = grid.childItems;
            if (cells.Count == 0) return;
            var layers = charger.GetActiveInnateSpriteMods().ToArray();
            // Sample the screen pixel's center, including when the local axes are reversed.
            var press = new Vector3(Mathf.Floor(___lastMouseClickedPosition.x) + 0.5f,
                Mathf.Floor(___lastMouseClickedPosition.y) + 0.5f);
            for (int i = layers.Length - 1; i >= 0; --i)
            {
                if (!Covers(layers[i], press)) continue;
                if (i >= cells.Count || cells[i] is not GameItemElement cell || cell.parentInventory != grid) return;

                heldCell = layers[i];
                int light = cells.Count + 1 + i;
                heldLight = light < layers.Length ? layers[light] : null;
                ___currentItem = cell;
                return;
            }
        }
        catch (Exception error)
        {
            log.Error(error);
        }
    }

    // Invert the live sprite transform so rotation, flipping and UI scale follow the artwork.
    private static bool Covers(TreeNodeRender layer, Vector3 press)
    {
        var image = layer.image;
        if (!image.enabled) return false;
        var sprite = image.sprite;
        var rect = layer.rectTransform;
        var point = rect.InverseTransformPoint(press);
        if (!TryTexel(rect.rect, sprite.rect, point, out int x, out int y)) return false;

        // The stock atlas leaves alpha 1/255 or 3/255 in visually empty padding.
        return sprite.texture.GetPixel(x, y).a > 0.5f;
    }

    // Map the half-open UI rectangle to a single unfiltered pixel in the sprite atlas.
    internal static bool TryTexel(Rect bounds, Rect sprite, Vector2 point, out int x, out int y)
    {
        x = y = 0;
        if (!bounds.Contains(point)) return false;
        x = (int)sprite.x + (int)((point.x - bounds.x) * sprite.width / bounds.width);
        y = (int)sprite.y + (int)((point.y - bounds.y) * sprite.height / bounds.height);
        return true;
    }

    // The native drag ghost starts inside a hidden window. Move it to the press before
    // the game's first mouse delta, and hide only the cell and its matching light.
    [HarmonyPostfix, HarmonyPatch(typeof(ItemMouseDragHandler), "StartDrag")]
    private static void ShowDrag(GameItemElement ___currentItem, bool ___isDragging, Vector3 ___lastMouseClickedPosition)
    {
        if (heldCell == null) return;
        if (!___isDragging)
        {
            heldCell = heldLight = null;
            return;
        }
        var point = ___currentItem.fakeMiddle.parent.rectTransform.InverseTransformPoint(___lastMouseClickedPosition);
        ___currentItem.SetCenteredPosition(point.x, point.y);
        heldCell.image.enabled = false;
        if (heldLight != null) heldLight.image.enabled = false;
    }

    // Release, cancellation, focus loss and destroyed drag targets all reset the handler.
    [HarmonyPostfix, HarmonyPatch(typeof(ItemMouseDragHandler), "OnEventReset")]
    private static void RestoreCharger()
    {
        if (heldCell != null) heldCell.image.enabled = true;
        if (heldLight != null) heldLight.image.enabled = true;
        heldCell = heldLight = null;
    }
}
