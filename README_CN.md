[![Support development](https://raw.githubusercontent.com/druidqwerty/ZedZoneBountifulForage/7df0538f579a9489f6d946da1f6d12d3f40782e9/docs/banner-zh.png)](https://boosty.to/lrgpp)

**特别应用户 `6VaN4!K96` 请求制作**

喜欢这个模组吗？欢迎在 [Boosty](https://boosty.to/lrgpp) 支持开发。

[English (README.md)](README.md) · [Русский (README_RU.md)](README_RU.md) · [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3846246207)

# ZED ZONE: Bountiful Forage (`v1.0.1`) — 浆果与灌木合理采集

适用于 **ZED ZONE** 的 BepInEx 6 IL2CPP 代码模组，让野外采集浆果灌木、野生草药与普通灌木更符合常理：每次采集默认随机产出 **`3–7`** 个（支持 `1–30` 自定义），同时**永久保护辐射果实 (`ID 1000`) 始终保持原版 `1` 个**。

## 主要功能

- **浆果灌木（酸果蔓 ID `21`、蓝莓 ID `22`）：** 默认随机获得 **`3–7`** 颗浆果（原版为 `1` 颗）。
- **野生草药与苎麻（夏枯草 ID `23`、苎麻 ID `20`）：** 默认随机获得 **`3–7`** 个，可独立开关与调节范围。
- **普通灌木（灌木 ID `0`）：** 徒手采集时为木材、小木棍、植物纤维分别独立随机 `3–7` 个；可选开关同样作用于砍伐灌木，树木和其余物体 100% 保持原版。
- **辐射果实硬编码保护：** 辐射果实 (`ID 1000` / 物品 `208`) 绝不受任何预设或配置影响，永远产出 `1` 个。
- **游戏内设置菜单 (`F11`)：** 最近采集记录、5 个快捷预设（`1` / `2–4` / `3–7` / `5–10` / `8–15`）、三类独立开关与滑块、RU/EN/ZH 语言切换，无需重启即时生效。
- **侧边拾取提示数量准确显示 (`v1.0.1`)：** 修复同一帧重复提示被吞的问题，侧边拾取通知会直接显示实际入包数量（如 `x5`、`x4` 以及连续采集累计计数），且不会重复刷音效或刷屏日志。
- **配置文件：** `BepInEx/config/com.druid.zedzone.bountifulforage.cfg`（支持自定义 `MenuHotkey`）。

## 安装说明

1. 安装第三方 **[ZED ZONE Code Mod Loader](https://steamcommunity.com/sharedfiles/filedetails/?id=3834614258)** 并运行一次 `install.cmd`。
2. 在 **[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3846246207)** 订阅，或从 [GitHub Releases](https://github.com/druidqwerty/ZedZoneBountifulForage/releases) 下载压缩包并解压至 `<ZED ZONE>\Mods\BountifulForage\`。
3. 通过 Steam 启动游戏，游戏内按 **`F11`** 即可随时调整。

Mod ID: `com.druid.zedzone.bountifulforage` · Steam Workshop: `3846246207`

© 2026 druidqwerty. MIT License. Free and open source; AI-assisted code, direction and testing by druid.
