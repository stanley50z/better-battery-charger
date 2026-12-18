using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using BetterBatteryCharger;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

var game = Environment.GetEnvironmentVariable("PROBABLY_STOLEN_DIR")!;
var managed = Path.Join(game, "Probably Stolen_Data", "Managed");
var folder = Path.Join(game, "Mods", "BetterBatteryCharger");
AssemblyLoadContext.Default.Resolving += (context, name) =>
{
    string file = Path.Join(name.Name == "BetterBatteryCharger" ? folder : managed, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};
Checks.Run(folder, managed);

// Exercise the installed binary and the game's grid logic without opening the player's save.
static class Checks
{
    private static void Check(bool ok, string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS  " + name);
    }

    public static void Run(string folder, string managed)
    {
        var manifest = ModLoader.ParseManifestForTools(folder, out string issue);
        Check(manifest?.ID == "better_battery_charger" && !ModGameVersion.NeedsWarning(manifest.GameVersions),
            $"Manifest matches {ModGameVersion.Current} {issue}");
        var dll = Path.Join(folder, manifest.Assemblies.Single());
        var references = System.IO.Directory.EnumerateFiles(managed, "*.dll", SearchOption.AllDirectories)
            .Select(Path.GetFileNameWithoutExtension);
        var scan = ModScanner.Scan(new[] { dll }, references, folder, localFolder: true);
        Check(scan.MethodsScanned > 0 && !scan.Refused && scan.Capabilities.Count == 0 &&
            scan.Pending.Count == 0 && manifest.Capabilities.Count == 0,
            $"Scanned {scan.MethodsScanned} methods, no capabilities or flags {scan.Error} {scan.FormatFindings()}");
        Check(typeof(ModEntry).Assembly.Location == dll, "Testing the installed mod");
        var scene = new Harmony("battery.tests.scene");
        Scene.Install(scene);
        var patches = new Harmony("battery.tests.mod");
        foreach (var patch in typeof(ModEntry).GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            var info = patch.GetCustomAttribute<HarmonyPatch>()?.info;
            if (info == null) continue;
            var targetMethod = AccessTools.Method(info.declaringType, info.methodName);
            if (targetMethod.Name == "HandleInnateModSprite") continue;
            var method = patch.Name == "PickBattery" ? new HarmonyMethod(patch) : Scene.WithoutRenderer(patch);
            if (patch.IsDefined(typeof(HarmonyPrefix))) patches.Patch(targetMethod, prefix: method);
            else patches.Patch(targetMethod, postfix: method);
        }
        Check(patches.GetPatchedMethods().Count() == 2, "Drag and reset patched");
        var mod = new ModEntry();
        mod.Init(manifest);
        mod.OnEnable();
        var shift = (ConfigEntry<bool>)ModConfig.Find(manifest.ID).Entries.Single();
        Check(!shift.Value && !shift.RequiresRestart, "Plain drag by default, live Shift setting");

        var inventory = Grid.New();
        var charger = Scene.Item("recharger");
        inventory.UncheckedAccept(charger);
        var grid = Scene.AttachGrid(charger);
        var cells = Enumerable.Range(0, 4).Select(i => Scene.Item("battery", 3 - i)).ToArray();
        foreach (var cell in cells) grid.UncheckedAccept(cell);
        ModEntry.RememberOrder(charger);
        grid.Contents.Reverse();
        for (int i = 0; i < 4; i++)
            Check(Scene.Drag(charger, 16 * i + 8, 15) == cells[i], $"Visible cell {i + 1} despite grid reorder");
        Check(Scene.Drag(charger, 8, 5) == charger && Scene.Drag(charger, 8, 8) == charger,
            "Cover and status light block the cell behind them");
        Check(Scene.Drag(charger, 0, 18) == charger && Scene.Drag(charger, 31, 18) == charger &&
            Scene.Drag(charger, 8, 31) == charger, "Frame, gap and bottom padding move the charger");
        Check(Scene.Drag(charger, 8, 15, KeyCode.Mouse1) == charger, "Other mouse buttons untouched");
        Check(grid.childItems.Count == 4, "Cancelled drags leave every battery in place");
        shift.Set(true);
        Check(Scene.Drag(charger, 8, 15) == charger, "Shift mode reserves plain drag for the charger");
        foreach (var key in new[] { KeyCode.LeftShift, KeyCode.RightShift })
        {
            Scene.Key = key;
            Check(Scene.Drag(charger, 24, 18) == cells[1] && Scene.Drag(charger, 16, 18) == charger,
                $"{key} selects the battery and respects gaps");
        }
        Scene.Key = KeyCode.None;
        shift.Set(false);
        var selected = Scene.Drag(charger, 40, 18);
        var target = Grid.New();
        Check(target.TryFindOneValidInventorySlot(selected, false).TryAcceptOnce() == 1 &&
            target.childItems.Single() == cells[2] && grid.childItems.Count == 3 &&
            inventory.childItems.Single() == charger, "Drop moves only the selected cell through the game's slot code");
        ModEntry.RememberOrder(charger);
        Check(Scene.Drag(charger, 56, 18) == charger && Scene.Drag(charger, 8, 18) == cells[3],
            "Empty bay and remaining cell after repaint");
        Check(Scene.Drag(charger, 8, 18, powered: false) == cells[3], "Unpowered charger has no status lights");
        foreach (var cell in grid.childItems) grid.Expel(cell);
        ModEntry.RememberOrder(charger);
        Check(Scene.Drag(charger, 8, 18) == charger, "An empty charger moves as a unit");
        grid.UncheckedAccept(cells[0]);
        ModEntry.RememberOrder(charger);
        Check(Scene.Drag(charger, 8, 18) == cells[0], "One battery after refilling");
        Scene.WithoutRenderer(AccessTools.Method(typeof(ModEntry), "OnDisable"));
        Scene.OnDisable(mod);
        Check(Scene.Drag(charger, 8, 18) == charger, "Disabling restores normal drag");
        patches.UnpatchAll(patches.Id);
        Check(Scene.Drag(charger, 8, 18) == charger, "Removing patches restores original target");
    }
}

// Replace scene-dependent calls in the test process. Keep the installed mod's selection,
// coordinate math, layer order, config and Harmony field bindings.
static class Scene
{
    internal static KeyCode Key;
    private static int count;
    private static readonly List<TreeNodeRender> layers = new();
    private static readonly Dictionary<Image, bool> visible = new(ReferenceEqualityComparer.Instance);
    private static readonly ItemMouseDragHandler handler = Blank<ItemMouseDragHandler>();
    internal static T Blank<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));

    internal static void Install(Harmony scene)
    {
        var skip = new HarmonyMethod(typeof(Scene), nameof(Empty));
        foreach (string method in new[] { "Load", "Save" })
            scene.Patch(AccessTools.Method(typeof(ModConfig), method), transpiler: skip);
        scene.Patch(AccessTools.Method(typeof(Debug), "Log", new[] { typeof(object) }), transpiler: skip);
        scene.Patch(AccessTools.Method(typeof(ItemMouseDragHandler), "OnEventReset"), transpiler: skip);
        scene.Patch(AccessTools.Method(typeof(ItemMouseDragHandler), "StartDrag"),
            transpiler: new HarmonyMethod(typeof(Scene), nameof(Start)));
        scene.Patch(AccessTools.Method(typeof(ModEntry), "PickBattery"),
            transpiler: new HarmonyMethod(typeof(Scene), nameof(Render)));
        UISettings.current = Blank<UISettings>();
        UISettings.current.gridSize = 16;
    }

    // The headless handler has no canvas, audio or active windows.
    private static IEnumerable<CodeInstruction> Empty(IEnumerable<CodeInstruction> instructions) => new[] { new CodeInstruction(OpCodes.Ret) };
    private static IEnumerable<CodeInstruction> Start(IEnumerable<CodeInstruction> instructions) => new[]
    {
        new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldc_I4_1),
        new CodeInstruction(OpCodes.Stfld, AccessTools.Field(typeof(ItemMouseDragHandler), "isDragging")),
        new CodeInstruction(OpCodes.Ret)
    };

    // Native Unity calls cannot be JIT-compiled on .NET, so copy the IL with test render calls.
    public static HarmonyMethod WithoutRenderer(MethodInfo method)
    {
        var stub = new HarmonyMethod(typeof(Scene), method.Name);
        Harmony.ReversePatch(method, stub, AccessTools.Method(typeof(Scene), nameof(Render)));
        return stub;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void OnDisable(ModEntry mod) => throw new NotImplementedException();
    private static void ShowDrag(GameItemElement ___currentItem, bool ___isDragging, Vector3 ___lastMouseClickedPosition)
        => throw new NotImplementedException();
    private static void RestoreCharger() => throw new NotImplementedException();

    private static IEnumerable<CodeInstruction> Render(IEnumerable<CodeInstruction> instructions)
    {
        foreach (var instruction in instructions)
        {
            if (instruction.operand is MethodInfo method)
            {
                var replacement = method.Name switch
                {
                    "GetKey" => nameof(Pressed),
                    "GetActiveInnateSpriteMods" => nameof(Layers),
                    "Covers" => nameof(Hit),
                    "op_Equality" => nameof(Equal),
                    "op_Inequality" => nameof(Different),
                    "InverseTransformPoint" => nameof(Local),
                    "SetCenteredPosition" => nameof(Center),
                    "set_enabled" => nameof(Enable),
                    "RestoreCharger" => nameof(RestoreCharger),
                    _ => null
                };
                if (replacement != null)
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(Scene), replacement);
                }
            }
            yield return instruction;
        }
    }

    private static bool Pressed(KeyCode key) => Key == key;
    private static bool Equal(object a, object b) => ReferenceEquals(a, b);
    private static bool Different(object a, object b) => !ReferenceEquals(a, b);
    private static Vector3 Local(Transform transform, Vector3 point) => point;
    private static void Center(GameItemElement cell, float x, float y) { }
    private static void Enable(Image image, bool value) => visible[image] = value;
    private static IEnumerable<TreeNodeRender> Layers(GameItemElement charger) => layers;

    // Synthetic layers use the charger dimensions. Atlas coordinates start at the bottom left.
    private static bool Hit(TreeNodeRender layer, Vector3 point)
    {
        int i = layers.FindIndex(node => ReferenceEquals(node, layer));
        if (i > count) return point.y == 8.5f && point.x == 8.5f + (i - count - 1) * 16;
        if (i == count) return point.y < 10;
        var local = new Vector2(point.x - 16 * i, -point.y);
        return ModEntry.TryTexel(new Rect(0, -32, 16, 32), new Rect(16, 16, 16, 32), local, out int x, out int y)
            && x is >= 18 and < 30 && y is >= 19 and < 45;
    }

    internal static GameItemElement Item(string id, int column = 0)
    {
        var item = Blank<GameItemElement>();
        item.identifier = id;
        item.unitCount = 1;
        item.state = new TagSystem();
        item.modifiedState = new TagSystem();
        item.shape = new GridShapeBuilder(1, 2).SetDataFill(1);
        item.modifiedShape = new GridShapeBuilder(item.shape).SetPosition(column, 0);
        var middle = Blank<TreeNodeRender>();
        AccessTools.Property(typeof(TreeNodeRender), "parent").SetValue(middle, Blank<TreeNodeRender>());
        AccessTools.Property(typeof(GameItemElement), "fakeMiddle").SetValue(item, middle);
        return item;
    }

    internal static Grid AttachGrid(GameItemElement charger)
    {
        var grid = Grid.New();
        var panel = Blank<MachineryPanel>();
        AccessTools.Property(typeof(MachineryPanel), "content").SetValue(panel, grid);
        var row = Blank<MachineryPanelRow>();
        AccessTools.Field(typeof(MachineryPanelRow), "panels").SetValue(row, new List<MachineryPanel> { panel });
        var window = Blank<PixelWindow>();
        AccessTools.Property(typeof(PixelWindow), "childElement").SetValue(window, row);
        AccessTools.Property(typeof(GameItem), "contentWindow").SetValue(charger, window);
        return grid;
    }

    internal static GameItemElement Drag(GameItemElement charger, int x, int y, KeyCode key = KeyCode.Mouse0, bool powered = true)
    {
        layers.Clear();
        visible.Clear();
        count = MachineHelper.GetSlot(charger, 0).childItems.Count;
        for (int i = 0; i < count + 1 + (powered ? count : 0); i++)
        {
            var node = Blank<TreeNodeRender>();
            var image = Blank<Image>();
            AccessTools.Property(typeof(TreeNodeRender), "image").SetValue(node, image);
            layers.Add(node);
            visible.Add(image, true);
        }
        var drag = Traverse.Create(handler);
        drag.Field("currentItem").SetValue(charger);
        drag.Field("lastMouseClickedKey").SetValue(key);
        drag.Field("lastMouseClickedPosition").SetValue(new Vector3(x, y, 0));
        drag.Method("StartDrag").GetValue();
        var result = (GameItemElement)handler.GetCurrentItem();
        if (visible.Values.Count(v => !v) != (result == charger ? 0 : powered ? 2 : 1)) throw new Exception("Drag visibility");
        drag.Method("OnEventReset").GetValue();
        if (visible.Values.Any(v => !v)) throw new Exception("Reset visibility");
        return result;
    }
}

// Keep native slot search and acceptance but omit parenting of Unity render nodes.
sealed class Grid : GameGridInventory
{
    private Grid() : base(4, 2) { }
    internal List<GameItem> Contents;
    internal static Grid New()
    {
        var grid = Scene.Blank<Grid>();
        grid.Contents = new();
        AccessTools.Field(typeof(GameGridInventory), "items").SetValue(grid, grid.Contents);
        grid.SetShape(4, 2);
        return grid;
    }
    public override void Validate() { }
    public override bool UncheckedAccept(GameItem item)
    {
        if (!item.AddParent(this)) return false;
        Contents.Add(item);
        return true;
    }
    public override bool Expel(GameItem item) => Contents.Remove(item) && item.RemoveParent(this);
}
