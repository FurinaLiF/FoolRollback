# FoolRollback · 愚者平衡回退与微调

《杀戮尖塔 2》愚者玩法模组，适用于公开测试版 **v0.114.0**。恢复部分 v0.113.1 的玩法，并对以下卡牌进行自定义调整。

| 卡牌 | 效果 |
| --- | --- |
| 召回 | 0 费、保留。使己方箭矢松脱后，从弃牌堆选一张回手。升级移除消耗。 |
| 叽 唱诵 | 0 费。 |
| 终曲 | 基础 4 费，沿用旋律减费。 |
| 啾 副歌 | 3／2 费，消耗。每张由它实际打出的「哇」或「叽」牌奖励 1 点能量并抽 1 张牌。 |
| 落花齐射 | 原绽放射击。2 费，每次 9／11 伤害，消耗手牌悲伤，每消耗一张额外命中一次。 |
| 寂灭 | 本回合下一次射击造成三倍伤害并摧毁箭矢，消耗。升级新增保留。 |
| 沉重射击 | 2 费、保留，伤害 16／20，瞄准倍率三倍／四倍。 |
| 万事无忧 | 1 费技能，获得 5 点格挡。本场战斗每由自己生成一张悲伤，再加 3 点。升级去掉消耗。 |
| 重复射击 | 每次命中 13／18 伤害。 |

补齐哀伤打击的简中说明，修正和声之盾卡面多余的右括号。和声之盾、花样射击、箭袋、怒放、全力射击、磨砺、喜悦之拳与锯齿箭矢沿用 v0.114.0。

## 安装

从 [v1.2.0 Release](https://github.com/FurinaLiF/FoolRollback/releases/tag/v1.2.0) 下载 ZIP。解压后将整个 **FoolRollback** 文件夹放进游戏根目录的 **mods**，再启用模组。手动版和工坊版只启用一份。

## 从源码构建

需 .NET 9 SDK 和 v0.114.0 游戏安装。将 GameDataDir 指向包含 sts2.dll、0Harmony.dll 和 GodotSharp.dll 的游戏数据目录。

    dotnet build -c Release -p:GameDataDir="你的游戏数据目录"

将编译出的 FoolRollback.dll 与 FoolRollback.json 放在同一个模组文件夹中。v1.2.0 已针对 v0.114.0 的程序集通过离线数值、升级、补丁挂载和本地化检查。联机和后续游戏版本的兼容性尚未验证。

Selective Fool rollback plus custom balance changes for **Slay the Spire 2 v0.114.0 public beta**. Card descriptions are available in Simplified Chinese and English.

