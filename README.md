# FoolRollback · 愚者平衡回退与微调

《杀戮尖塔 2》愚者玩法模组，适用于公开测试版 **v0.115.0**。恢复部分 v0.113.1 的玩法，并对以下卡牌进行自定义调整。

| 卡牌 | 效果 |
| --- | --- |
| 召回 | 0 费、保留。使己方箭矢松脱后，从弃牌堆选一张回手。升级移除消耗。 |
| 叽 唱诵 | 0 费。 |
| 终曲 | 基础 4 费，沿用旋律减费。 |
| 速射 | 1 费发射牌，每段 3 点伤害，命中 3／4 次。与官方「双重射击」同时进入常规牌池。 |
| 绽放射击 | 2 费发射牌，14／18 伤害，原本给予的等量拉伸改为等量格挡。 |
| 寂灭 | 本回合下一次射击造成三倍伤害并摧毁箭矢，消耗。升级新增保留。 |
| 沉重射击 | 2 费、保留，伤害 16／20，瞄准倍率三倍／四倍。 |
| 万事无忧 | 1 费技能，获得 5 点格挡。本场战斗每由自己生成一张悲伤，再加 3 点。升级去掉消耗。 |
| 重复射击 | 每次命中 13／18 伤害。 |

补齐哀伤打击的简中说明。和声之盾、啾 副歌沿用新版效果与原版说明，乐观与双重射击进入愚者常规牌池。摇篮曲保留 0 费、20 点格挡和升级获得固有的调整。

## 可选 DIY 卡牌

在游戏主菜单打开**模组配置 → 愚者平衡回退 → 扩展内容**，开启「是否启用部分 DIY 卡牌」，重启后即可将 14 张 DIY 主卡加入愚者牌池。开关默认关闭。联机入房时，游戏会比较双方重启后实际生效的 DIY 开关。所有玩家的开关必须一致。衍生牌「胡乱射击」由「哇 拉弓」生成。

Mods 配置页由 RitsuLib 提供。没有加载 RitsuLib 时，可在**设置 → 常规**使用同一开关。[RitsuLib 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3747602295)

- 「振弦」是 1 费稀有能力。每次可用箭矢的数量变化时抽 1 张牌，升级获得固有。
- 「落花齐射」是独立 DIY 卡牌。2 费，每次 9／11 伤害，消耗手牌悲伤，每消耗一张额外命中一次。
- 「烂梗」为 0 费攻击牌，造成 4 点伤害，升级加消耗。正常抽牌后与手里随机一张悲伤交换位置。
- DIY「哇啾叽」提供 7／10 拉伸和瞄准，与原来的同名牌各有自己的 ID。
- 「生于忧患」的预见允许查看抽牌堆顶的指定张数，任选几张弃掉，其余牌保留原顺序。

部分 DIY 卡牌设计和插画来自原作者的帖子。[原作者贴吧帖](https://tieba.baidu.com/p/11266747805)

## 安装

创意工坊版请一并订阅「必需物品」里的 RitsuLib。手动版请解压 ZIP，把整个 **FoolRollback** 文件夹放进游戏根目录的 **mods**，再启用模组。手动版和工坊版只启用一份。[GitHub 版本下载](https://github.com/FurinaLiF/FoolRollback/releases/latest) · [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3847287899)

## 从源码构建

需 .NET 9 SDK 和 v0.115.0 游戏安装。将 GameDataDir 指向包含 sts2.dll、0Harmony.dll 和 GodotSharp.dll 的游戏数据目录。

    dotnet build -c Release -p:GameDataDir="你的游戏数据目录"

将编译出的 FoolRollback.dll 与 FoolRollback.json 放在同一个模组文件夹中。v1.3.5 已通过 v0.115.0 下的离线校验，覆盖卡牌数值、升级、资源和 RitsuLib 设置接入。游戏内战斗、联机和后续游戏版本的兼容性尚未验证。

Selective Fool rollback plus custom balance changes for **Slay the Spire 2 v0.115.0 public beta**. Card descriptions are available in Simplified Chinese and English.

