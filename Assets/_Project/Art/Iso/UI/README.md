# 灰港流浪手记 · Iso UI Kit (v1.0)

原创手绘像素 UI 套件，用于替换旧的扁平程序化 UGUI。美术方向：**磨损的野外手记 / 冷钢 / 琥珀灯光** —— 冷蓝黑钢板、划痕与铆钉、皮革与木条、缝线、旧纸与墨线、暖琥珀高光与红印章。

- **位置**：`Assets/_Project/Art/Iso/UI/`
- **逻辑画布**：960×540（16:9）
- **规格**：全部 RGBA PNG；1:1 像素；无抗锯齿、无平滑渐变；图标/光标带 1px `#10161d` 墨线描边
- **清单**：`manifest.json`（每个资源的 key、path、type、width/height、dimensions、9-slice border `[left, bottom, right, top]`、用途说明）
- **QA**：`Tools/ArtGen/IsoUi/preview.png` 及 `qa_*.png`
- **生成器**：`Tools/ArtGen/IsoUi/`（Python + Pillow，可重复生成）
- 本任务**没有**运行 Unity、**没有**修改 C# 或上述两个目录以外的任何文件；旧的 `Assets/Resources/Icons/` 保持原样。

## 1. 资源总览

| 组 | 数量 | 文件 |
|---|---|---|
| 9-slice 面板/按钮/标签/条 | 13 + divider | `ui_panel_dark`, `ui_panel_paper`, `ui_panel_inset`, `ui_tooltip`, `ui_keycap`, `ui_hud_plate`, `ui_bar_track`, `ui_button_idle/hover/pressed/disabled`, `ui_tab_idle/active`, `ui_divider`（横向 9-slice，border `[16,0,16,0]`） |
| 其他界面件 | 5 | `ui_bar_fill`, `ui_slot_idle/hover/selected`, `ui_corner_ornament` |
| HUD / 功能图标 | 27 | `icon_*`（32×32；`icon_moodle_bg` 为 48×48） |
| 物品图标 | 58 | `ico_<ConfigSource id>.png`（29 个竖切片必需 + 29 个其余 items.json 条目） |
| 头像 | 2 | `portrait_hero.png`, `portrait_laozhou.png`（96×96） |
| 标题 / 徽记 / 地图 | 3 | `logo_concrete_winter.png`（480×180）, `logo_mark.png`（64×64）, `ui_map_paper.png`（640×400） |
| 光标 | 2 | `cursor_arrow.png`, `cursor_hand.png`（16×16，热点左上角 0,0） |
| 合计 | **111 PNG** + manifest + README | |

完整清单（含每个 key、尺寸、border、备注）以 `manifest.json` 为准。

## 2. 9-slice 规格

`border` 顺序 = `[left, bottom, right, top]`，与 Unity Sprite Editor 的 L / B / R / T 一一对应。

| 文件 | 尺寸 | border (L,B,R,T) | 说明 |
|---|---|---|---|
| `ui_panel_dark.png` | 64×64 | 16,16,16,16 | 冷钢/皮革底板：L 形护角钢板 + 琥珀铆钉、双层倒角、9px 处 2px 琥珀缝线；中心纹理周期 16，可拉伸或平铺 |
| `ui_panel_paper.png` | 64×64 | 16,16,16,16 | 做旧账本纸：透明毛边/撕裂边、双墨线框、四角墨角 + 琥珀纸钉、右上红印章“灰港”；纸纹周期 16 |
| `ui_panel_inset.png` | 32×32 | 8,8,8,8 | 列表/网格凹槽；中心周期 8 |
| `ui_tooltip.png` | 32×32 | 8,8,8,8 | 深色提示卡：琥珀角钉、顶部火色短缝线；中心周期 8 |
| `ui_keycap.png` | 24×24 | 6,6,6,6 | 凸起键帽（顶面留给键名字形）；侧面在底部 border 内 |
| `ui_hud_plate.png` | 32×16 | 6,6,6,6 | 半透明 HUD 暗条（面板 alpha≈205/255） |
| `ui_bar_track.png` | 32×12 | 4,4,4,4 | 状态条凹槽；内部放 `ui_bar_fill`（左右 4px、上下 2px 内边距） |
| `ui_button_idle.png` | 64×40 | 12,12,12,12 | 厚实钢板按钮；缝线在 8px 内缩，铆钉在四角 |
| `ui_button_hover.png` | 64×40 | 12,12,12,12 | 琥珀受光倒角、火色缝线、暖色抖动面、亮铆钉 |
| `ui_button_pressed.png` | 64×40 | 12,12,12,12 | 内凹倒角：左上深阴影、右下受光；铆钉右下移 1px（可再把文字下移 1px） |
| `ui_button_disabled.png` | 64×40 | 12,12,12,12 | 灰化钢倒角/钢铆钉/灰缝线，烘焙 alpha≈0.63；不要再叠 tint |
| `ui_tab_idle.png` | 56×32 | 10,10,10,10 | 未激活标签：钢面、钢铆钉、暗琥珀短缝线；底边 4 行开放，融入下方底板 |
| `ui_tab_active.png` | 56×32 | 10,10,10,10 | 激活标签：琥珀亮边、火色缝线、暖抖动、琥珀铆钉、底缝琥珀光带 |
| `ui_divider.png` | 64×8 | 16,0,16,0 | 横向分隔线：钢线 + 琥珀分位点 + 中央灯形菱形；横向 9-slice 或居中 Simple |

非 9-slice 界面件：
- `ui_bar_fill.png` 32×8：中性白/灰填充，运行时用 `Image.color` 染色；含轻微像素明暗与高光。
- `ui_slot_idle/hover/selected.png` 48×48：固定格子（不切片）。`selected` 是琥珀双层框 + 7px 火色角标 + 边中光点，1× 下也清晰可辨。
- `ui_corner_ornament.png` 16×16：钢 L 护角 + 琥珀铆钉 + 缝线尾，可叠在任意面板四角（翻转复用）。

**9-slice 合成在 QA 里用平铺验证**：`preview.png` 第 01 节里的窗口/按钮/纸面板/提示卡/凹槽/状态条都是用真实切片 + 平铺中心/边拼出来的，不是脚本另画的假界面。

## 3. 图标

### HUD / 功能图标（32×32，透明底，1px 墨线）
`icon_health` 缝线红心+雪白医疗十字 · `icon_hunger` 冒热气的铁碗汤 · `icon_cold` 六角雪花+琥珀芯 · `icon_temp` 水银温度计 · `icon_sanity` 琥珀虹膜之眼+钢眉 · `icon_stamina` 琥珀闪电 · `icon_clock` 怀表 · `icon_weather_snow` 雪云 · `icon_weather_rain` 雨云 · `icon_location` 红色地图钉 · `icon_bag` 皮革背包 · `icon_map` 折页地图（红 X 与琥珀路线）· `icon_journal` 皮革手记（琥珀搭扣）· `icon_gear` 钢齿轮+琥珀毂 · `icon_axe` 红色破拆斧 · `icon_mask` 裂开的白小丑面具 · `icon_light` 油灯 · `icon_search` 放大镜（镜片里是地图碎片）· `icon_fire` 篝火 · `icon_sleep` Zzz · `icon_door` 半开的木板门与冷光 · `icon_close` 雪白 X · `icon_coin` 方孔铜钱 · `icon_arrow_right` 琥珀箭头 · `icon_check` 绿色对勾 · `icon_moon` 月牙与星 · `icon_moodle_bg` 48×48 铆钉圆徽（中空，可中心叠 32×32 图标）。

### 物品图标（32×32，透明底，1px 墨线）
文件名为 `ico_<id>.png`，`id` 与 `ConfigSource/items.json` 完全一致，共 58 个。
- **必需（竖切片 29 个）**：`fuel_twig`, `fuel_cardboard`, `fuel_stump_log`, `mat_newspaper`, `food_steamed_bun`, `food_water`, `food_bakery_bread`, `food_canned_spam`, `food_warm_bread`, `food_convenience_ramen`, `food_hot_spam`, `food_boiled_water`, `food_raw_noodles`, `food_cheap_liquor`, `tool_fire_axe`, `tool_lighter`, `tool_flashlight`, `tool_wire_hook`, `tool_radio`, `med_gauze`, `med_vaseline`, `mat_wire`, `mat_cloth`, `mat_wood_plank`, `scrap_plastic_bottle`, `scrap_tin_can`, `scrap_iron`, `scrap_copper_wire`, `mat_old_quilt`。
- **额外覆盖（29 个）**：`fuel_furniture_wood`, `fuel_coal_cinder`, `food_noodles_vinegar`, `food_trash_leftovers`, `food_vinegar`, `food_hot_soup`, `food_roasted_sweet_potato`, `food_cigarette_butt`, `med_antipyretic`, `med_antidiarrheal`, `med_alcohol`, `scrap_appliance`, `mat_plastic_sheet`, `mat_foam_pad`, `mat_nails`, `mat_sewing_kit`, `mat_cotton`, `mat_oil_barrel`, `mat_chimney_pipe`, `mat_iron_pot`, `mat_whetstone`, `mat_lock`, `mat_string`, `tool_oil_lamp`, `quest_memory_bear`, `quest_memory_mask`, `quest_memory_axe`, `quest_memory_lawsuit`, `quest_memory_wolf_note`。

## 4. 头像、Logo、地图、光标

- **`portrait_hero.png` 96×96**：主角半身像——磨损绿外套、裂开的白小丑面具（红鼻/红笑/蓝色泪滴/额头红印记）、肩后红色破拆斧、兜帽碎发、胡茬/缝线/补丁、肩头积雪与呼出的冷气；背景是冷钢圆形徽章底（四角透明）。
- **`portrait_laozhou.png` 96×96**：老周——粗花呢平顶帽与帽檐、砖红奶白条纹针织围巾、做旧羊羔毛领、风化面容（灰眉、皱纹、胡茬、疤）、手卷香烟与烟丝、冷气；同款徽章底。
- 两张头像底部为半身裁切（flush）；建议在 96×96 或整数倍相框内使用。
- **`logo_concrete_winter.png` 480×180**：中文“水泥寒冬”（雪盖磨损钢字 + 墨线 + 深阴影）、英文 `CONCRETE WINTER`、做旧红色“灰港”印章、琥珀标语“灰港四十五日”与菱形点缀、雪晶与飘雪；透明底，暗底/纸底都可读。
- **`logo_mark.png` 64×64**：磨损钢徽章 + 白色小丑面具 + 红色斧 + 雪晶，四角琥珀铆钉。
- **`ui_map_paper.png` 640×400**：做旧地图纸（透明毛边、折痕、污渍边），预绘：左上“灰港”题签、右上红色“冬”印章、右下罗盘、左下比例尺、手绘双墨线框与刻度。**中心留给运行时绘制**：建议在 `x=120..540, y=76..344` 内画路线/图标/文字；折痕在 `x=213/427, y=200` 处穿过。
- **`cursor_arrow.png` / `cursor_hand.png` 16×16**：透明底 + 完整 1px 墨线；热点左上 `(0,0)`（箭头可见尖点在 `(1,1)`，手指在 `(6,2)`，需要更精确可自行改）。

## 5. Unity 导入建议

- Texture Type：`Sprite (2D and UI)`；Sprite Mode：`Single`；Filter Mode：`Point (no filter)`；Compression：`None`；Generate Mip Maps：关；sRGB：开；Max Size：2048。
- 9-slice：把 `manifest.json` 里的 `border` 填入 Sprite Editor 的 Borders（L/B/R/T）；UGUI `Image` 用 `Type = Sliced`（拉伸中心）或 `Type = Tiled`（平铺周期中心）。Mesh Type 建议 `Full Rect`。
- 逻辑画布 960×540：Canvas Scaler 用 Constant Pixel Size 或 Scale With Screen Size（Reference 960×540，Match 0.5），并尽量整数倍缩放。
- 文字：使用 `Tools/Fonts/ark-12-proportional` 的 12px 像素字体，以 12/24px 整数倍使用。暗底用 Snow `#dbe5e8`，纸底用 Ink `#241f18`，悬停字可用 Fire `#ffe7a0`。
- 光标：`Cursor Mode = Force Software`，hotspot `(0,0)`。
- 状态条：`ui_bar_track` 9-slice，内部 `ui_bar_fill` 以 `Image.color` 染色；fill 的像素是中性灰白。

## 6. 调色板

核心 15 色（`manifest.json → palette`）：
`#10161d` `#1b2732` `#2c3c49` `#4a5c67` `#7d8c95` `#dbe5e8` `#d7c8a8` `#b9a684` `#8f7d5e` `#241f18` `#e08a2e` `#ffbb5c` `#ffe7a0` `#b23d2b` `#536b50`。

由核心色混合/邻近得到的派生材质色（皮革、木、皮肤、铜、锈、冷水、铜绿等）只少量使用，全部定义在 `Tools/ArtGen/IsoUi/pixel_kit.py`。
面板中心可平铺；图标与文字区域保持干净可读。

## 7. 与旧 UI 的衔接（不改 C#）

旧代码 `UiIconRegistry` 从 `Resources/Icons/` 读取 `ui_*` 与 `ico_*`。新套件放在本目录，**物品图标沿用 `ico_<id>.png` 命名**，因此物品查找可直接指向这里；旧的 HUD 名字对应关系见 `manifest.json → migrationHints.oldNameToNewKey`，例如：

`ui_health → icon_health`，`ui_hunger → icon_hunger`，`ui_temp → icon_temp`，`ui_sanity → icon_sanity`，`ui_cash → icon_coin`，`ui_journal → icon_journal`，`ui_bag → icon_bag`，`ui_axe → icon_axe`，`ui_light → icon_light`，`ui_mask_on/off → icon_mask`，`ui_build → icon_gear`，`ui_hero_portrait → portrait_hero`。

这只是给后续 UI 整合用的提示；本次美术任务没有改任何 C#、Loader 或 Resources。

## 8. 重新生成 / QA

```powershell
python Tools/ArtGen/IsoUi/build_all.py
```

会重新写出本目录全部 111 个 PNG + `manifest.json`，并在 `Tools/ArtGen/IsoUi/` 生成 `preview.png`、`qa_icons.png`、`qa_items_dark.png`、`qa_items_paper.png`、`qa_portraits.png`。脚本会校验：必需 key 是否齐全、RGBA、尺寸、9-slice border 是否放得下、58 个物品 id 是否全部覆盖。详细说明见 `Tools/ArtGen/IsoUi/README.md`。

> 说明：Unity 导入时会在本目录生成 `*.png.meta`（由项目的 Iso 导入管线 `IsoArtImportSettings.cs` 等设置 Point/无压缩/9-slice）。生成器本身不创建 `.meta`，也不会动它们；本任务没有运行 Unity。目录中现有的 `.meta` 是同期其他流程导入时自动生成的。`ui_divider` 的 border 是非对称的 `[16,0,16,0]`；若导入器只支持统一 border，可把它当 Simple 使用或在 Sprite Editor 中手填 X=16, Y=0, Z=16, W=0。

## 9. 完整度

- 任务要求的 A–I 全部交付；必需 29 个物品图标之外，额外补齐了 `ConfigSource/items.json` 的其余 29 个条目（共 58/58）。
- 没有缺失项，也没有用占位图。
- `Tools/ArtGen/IsoUi/` 保留了全部生成脚本与 QA 图；没有运行 Unity，没有修改 C#。
