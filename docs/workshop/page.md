# Drag Batteries from Chargers / 直接从充能器拖出电池

![The selected battery and its position in the charger.](preview.png)

**Drag out one battery.** Hold the left mouse button on the battery you want and drag it straight out of the 2×4 charger. You can leave the charger closed.\
**直接拖出一节电池。**用鼠标左键按住想拿的那节电池，直接从 2×4 充能器里拖出来，无需双击打开。

![The gold outline marks the second battery. The arrow points to a matching loose battery.](01-drag-one.png)

**Move the whole charger.** Grab the top bar, a gap between batteries or an empty slot. The same controls work when you rotate or flip the charger.\
**移动整个充能器。**拖动顶部横条、电池之间的缝隙或空槽，就能移动整个充能器。旋转或翻转后也一样。

![The upper arrow points to the casing. The lower arrow points to the exposed face of a battery.](02-grab-points.png)

## Settings / 功能设置

To keep plain dragging for the whole charger, open Mods, select Drag Batteries from Chargers and click the gear. Turn on **Require Shift** and click Apply. Hold either Shift key while dragging to take a battery. This setting is off by default and applies to all saves.\
如果想用左键拖动整个充能器，在模组菜单中选中 Drag Batteries from Chargers，点击齿轮，勾选 **Require Shift** 并点击「应用」。之后按住任一 Shift 键拖动即可取出电池。此选项默认关闭，对所有存档生效。

![With Require Shift on, left-drag moves the charger and Shift plus left-drag takes one battery.](03-require-shift.png)

## Compatibility and saves / 兼容性与存档

Enable the mod and restart the game. Charging speed and battery capacity stay the same. Disabling the mod restores the original controls and leaves moved batteries where you put them.\
启用模组后请重启游戏。充电速度和电池容量保持不变。停用后会恢复原版操作，已移动的电池会留在原位。

Automated checks passed on Probably Stolen 1.0.1.6. No dependencies, extra permissions or custom save data.\
已通过《深空当铺》1.0.1.6 自动化测试，无需前置模组或额外权限，不添加自定义存档数据。

[Source code on GitHub / 源代码 (MIT)](https://github.com/stanley50z/better-battery-charger)

## My other mods / 我的其他模组

- [Cross-Tab Hoppers / 跨页料斗](https://steamcommunity.com/sharedfiles/filedetails/?id=3854637658)\
  Move items across all tabs in a container. / 让料斗跨页取放物品。
- [Better Junker QoL / 废料客工具优化](https://steamcommunity.com/sharedfiles/filedetails/?id=3856495532)\
  Pack materials automatically and unload full packs at 20. / 自动打包材料，满 20 自动移出。
- [Better Phonebook / 电话簿优化](https://steamcommunity.com/sharedfiles/filedetails/?id=3856703445)\
  Skip the ringing and set up automatic orders. / 跳过响铃，按需开启自动订货。
- [Better Counter / 卖货优化](https://steamcommunity.com/sharedfiles/filedetails/?id=3858717094)\
  Fill the counter for a buyer in one click. / 一键为顾客上架。

---

<details>
<summary>Author notes</summary>

The cover and gallery use existing inventory screenshots. The arrows and gold outlines illustrate where to drag. They do not appear in the game. The last panel compares both gestures with Require Shift enabled.

### Change note

1.0.0 - Drag a battery out of a closed charger. Optional Shift control. 无需打开充能器即可拖出单节电池，可选按住 Shift 操作。

### Upload files

From the mods library root, use `python tools/workshop.py 3858062919` for [Drag Batteries from Chargers on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858062919). Pass a clean folder containing only `BetterBatteryCharger.dll` and [manifest.xml](../../manifest.xml) to `--content`. Keep the cover and gallery outside the download. Review the preview before adding `--submit`.

[The listing text](description.bbcode) embeds the three gallery screenshots in order. The first two follow the feature descriptions and the third follows Settings. If you replace a screenshot, update its hosted URL in the matching `[img]` tag.

Suggested tags are `Mod`, `Quality of Life` and `UI`.

</details>
