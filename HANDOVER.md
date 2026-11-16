# WowPacketParser 3.80.2 交接文档

## 项目目标
解析国服经典服 3.80.2.69137 的 `.pkt` 抓包文件，生成可读的解析文本。

## 技术架构
- **引擎识别**: 3.80.2 使用 MoP (5.5.x) 引擎
- **独立模块**: `WowPacketParserModule.V3_80_2_69137` 完全独立的 handler 模块
- **Opcode 表**: `WowPacketParser\Enums\Version\V3_80_2_69137\Opcodes.cs`
  - 基础层 = V5_5_3 全表 +0x0C0000 偏移
  - 覆盖层 = 实测确认的真实 opcode（S2C 任务/对象/对话段）
  - 额外层 = 国服特有 opcode
- **UpdateFields**: 映射到 V5_5_3_64802 的字段字典

## 当前解析率（2026-08-18 第三轮修复后）
| 抓包文件 | 解析率 | 错误数 | 说明 |
|----------|--------|--------|------|
| 08-14_08-17-39 (24876 包) | **93.4%** | 554 (2.2%) | 主游戏段，修复前 88.6%/1553 错误 |
| 08-15_03-31-39 (11036 包) | **92.0%** | 199 (1.8%) | 修复前 85.7%/762 |
| 08-18_01-51-24 (8252 包) | **91.7%** | 147 (1.8%) | 新抓包，修复前 86.7%/313 |
| 08-14_15-50-38 (6044 包) | **91.2%** | 128 (2.1%) | 修复前 84.1%/433 |
| 08-14_12-22-22 (2106 包) | **83.6%** | 71 (3.4%) | 修复前 75.0%/128 |

## 第三轮修复（2026-08-18）— 本轮核心突破
1. **【重大】UpdateFields handler 映射修正**: `GetUpdateFieldDictionaryBuild(V3_80_2_69137)` 从 V3_4_0_45166 改为 **V5_5_3_64802**
   - 根因：handler (UpdateFieldsHandler553) 注册 key 为 V5_5_3_64802，但字典映射查 V3_4_0_45166 → GetHandler() 返回 null → Create 阶段 NullReferenceException
   - 效果：消除 NRE，UPDATE_OBJECT 错误从 1446 → 459
2. **【重大】EntityFragmentID 枚举修正**: `ReadEntityFragments` 从 `WowCSEntityFragments1100` 改为 **`WowCSEntityFragments1127`**
   - 根因：国服 3.80.2 fragment 值域为 1127 风格（Tag_GameObject=206、Tag_Container=201、CGObject=2），旧代码用 1100 读取（Tag_Container=2）导致 206 触发 ArgumentOutOfRangeException，整个 UPDATE_OBJECT 包中断
   - 效果：EntityFragmentID 输出从错误（Tag_Container/206）变为正确（CGObject/Tag_GameObject）
3. **【重大】Opcode 映射修正**: 0x640016 从 `SMSG_QUEST_GIVER_REQUEST_ITEMS` 改为 **`SMSG_QUERY_QUEST_INFO_RESPONSE`**
   - 根因：V5_5_3 任务段 0x4F00xx → 国服 0x6400xx 末字节一一对应（0x4F0016=QUERY_RESPONSE→0x640016），真正的 REQUEST_ITEMS 是 **0x640013**
   - 证据：0x640016 载荷以 QuestID 开头 + RewardChoiceItem + 目标数据 + 文本，与 C2S 0x3E0135 一一对应（各 2 次）
4. **SMSG_DB_REPLY handler 新增**: V3_8 模块 HotfixHandler 添加 DB_REPLY（TableHash+RecordID+Timestamp+Status(2bits)+Allow+Size+Data），185 个包从"无结构"转正
5. **QUERY_QUEST_INFO_RESPONSE 结构修正**（0x640016）:
   - HasData 从 1 bit 改为 **1 字节**（0x80=有数据）
   - Artifact 字段顺序：XPDifficulty + **CategoryID** + XPMultiplier（标准为 XPDifficulty+XPMultiplier+CategoryID）
   - ItemDropQuantity 从 4 组改为 **5 组**（RewardItems 段 68 字节）
   - **Sound 字段顺序**：CompleteSoundKitID + AreaGroupID + AcceptedSoundKitID（标准为 Accepted+Complete+Area），实测 890/878/0 全部合理
   - **目标前缀 +8 字节**：ConditionalQuestCompletionLogCount 后 2 个额外 int32（目标段前固定区 32B 而非 24B）
   - **目标结构 +9 字节**：每个目标 43 字节 = V5_5 标准 33B + 2 个额外 int32(8B) + desc bits(1B) + 对齐(1B)
   - 效果：RewardChoiceItemID(3270/3273/3272)、目标(380388/1504/8 与 380389/1505/5)、LogTitle/LogDescription/QuestDescription 全部正确解析
   - 参照 3.4.4.61581 抓包（D:\WoWSourcedCode\Sniff\3.4.5\ymir_classic_wotlk_3.4.4.61581\dumps）验证标准结构差异
6. **FormatFloat NaN 防御**: `Substring(0,20)` 对 NaN/Infinity 短字符串越界 → 加 Math.Min 防护
7. **PlayerChoice 对齐上游**: `ForceDontShowChoicesAsList` 属性上游已重命名为 `HasPowerChoice`（commit 656c350eb 同步改 V5_5_0_61735/V9_0_1_36216），V3_8 对齐

## 修改的文件列表（第三轮）
- `WowPacketParser\Enums\Version\UpdateFields.cs` - V3_8 UpdateFields 字典映射 → V5_5_3_64802
- `WowPacketParserModule.V3_80_2_69137\Parsers\UpdateHandler.cs` - ReadEntityFragments 用 1127 枚举
- `WowPacketParser\Enums\Version\V3_80_2_69137\Opcodes.cs` - 0x640016 → QUERY_RESPONSE、0x640013 → REQUEST_ITEMS
- `WowPacketParserModule.V3_80_2_69137\Parsers\HotfixHandler.cs` - 新增 SMSG_DB_REPLY
- `WowPacketParserModule.V3_80_2_69137\Parsers\QuestHandler.cs` - QUERY_RESPONSE 结构修正（HasData 1B/Artifact 顺序/ItemDropQuantity 5 组）、PlayerChoice HasPowerChoice
- `WowPacketParser\Misc\PacketReads.cs` - FormatFloat NaN 防御

## 待解决问题（剩余错误 ~147-554/文件）
1. **SMSG_UPDATE_OBJECT movement 块结构差异（最大头）**: MovementForceCount 读到 1078530011（=float 3.167 速度值），说明 movement 块内字段错位。疑点：
   - MovementFlag3/StepUpStartElevation/AdvFlying 系列/MovementForce 系统可能是 5.5.0 PTR 实验字段，国服 3.80.2（正式 MoP 引擎）未必全部存在
   - 已实验去掉 MovementFlags3 无效，需要进一步对比国服 movement 块实测字节（MoverGUID 后逐字段）
   - 参考 V5_4_8_18291（正式 MoP）movement 结构：无 Flags3/AdvFlying/MovementForce
2. **QUERY_QUEST_INFO_RESPONSE 目标段 1 字节偏移**: VisualEffects 循环读到中文文本字节（文本长度 bits 数与标准不同，目标段前偏移 1 字节）
3. **CMSG_QUERY_QUESTS_COMPLETED (0x45000F) 等 C2S 包**: 结构差异
4. **未识别 C2S opcode**: 0x450010、0x3E0060、0x3E0008、0x3F0068 等（国服 C2S 段重排，V5_5_3 无对应），可加吸收 handler 减少"无结构"计数

## 已验证的国服结构事实（重要参考）
- 任务段 S2C：0x6400xx = V5_5_3 0x4F00xx 末字节一一对应
- EntityFragmentID：1127 风格值域（不是 1100）
- QUERY_RESPONSE HasData：1 字节（不是 bit）
- DB_REPLY：V9 风格结构
- **SMSG_LOG_XP_GAIN（第四轮 8d1c4e42 修复）**：guid 后 8 字节恒定前缀（18507488 + 140749825，全包恒定），真实 Amount 在其后（偏移 +13），最后 GroupBonus(float)。实测 144 个包全部同构。修正前 Amount 错位读到 18507488。
- **C2S 任务段（第五轮 17f0c3931 修复，实测验证）**：
  - 0x3F0026 = CMSG_QUEST_GIVER_ACCEPT_QUEST（8 实例载荷=QuestGiverGUID+QuestID+bit；V5_5_3 派生值 JOIN_RATED_BG 错误，需跳过派生再覆盖）
  - 0x3E0135 = CMSG_QUERY_QUEST_INFO（载荷=QuestID(4B)+2B 尾部共 6B；旧映射 0x3E0114 实为 guid 查询）
  - 0x640011 = SMSG_QUEST_GIVER_STATUS_MULTIPLE（开头 Count 非 QuestID，勿误判）
  - 0x630027 = SMSG_QUERY_PLAYER_NAMES_RESPONSE（玩家名+种族职业，Count+Result+PlayerGuid 结构）
  - 任务查询请求在 ConnIdx 1、响应回包可能在 ConnIdx 0（跨连接回包），确认 QuestID 必须看 C2S 请求载荷

## 编译与测试
```powershell
cd D:\WoWSourcedCode\Tools\WowPacketParser
dotnet build -c Release
& ".\WowPacketParser\bin\Release\WowPacketParser.exe" "path\to\file.pkt"
```
- 启用错误日志：bin/Release/WowPacketParser.dll.config 中 LogPacketErrors=true

## 5.5.4.70579（国服 MoP 2026）抓包支持（2026-10-27）
- 样本：`G:\SniffTools\dumps\dump_5.5.4.70579_2026-10-27_04-36-44.pkt`（PKT v3.1，sniffer 0x15 ymir，16977 包）
- **解析率演进**：23.2%（enum 错位 bug）→ 80.8%（重建模块 DLL）→ 82.5% / 错误 140（GravityModifier 修复）→ **82.571% / 错误 128**（GameObject 掩码 22 bit 修复）
- 三个关键修复：
  1. **【最重要，通用教训】模块 DLL 陈旧导致 enum 错位**：`Opcode.cs` 是无显式值的顺序枚举，任何成员增删平移后续所有值。模块 DLL 内 `[Parser(Opcode.X)]` 的枚举 int 值在编译期固化；10-21 merge `2d6b9dc65` 改了 Opcode.cs，模块 DLL 未重建 → 旧 SMSG_UPDATE_TALENT_DATA 值恰好等于新 SMSG_UPDATE_OBJECT 值(0x5C0000) → 990 个 UPDATE_OBJECT 包全部路由到 talent 解析器。修复 = `dotnet build WowPacketParser.slnx -c Release` 重建全部。**教训：改动 Opcode.cs 后必须重建整个 solution，不能只编主项目。**
  2. **【70579/70522 结构差异】移动块新增 GravityModifier**：`ReadMovementUpdateBlock`（UpdateHandler.cs）中 MoveIndex 之后有 `GravityModifier(float)`，3.80.2.69137 无此字段。漏读 4 字节导致速度段/AdvFlying 段/MovementForce 整体漂移（WalkSpeed 全读成 0、MovementForceCount 读到 25 亿）。已按 `Build == V5_5_4_70579 || Build == V3_80_2_70522` 条件添加。
     - 注意：CMSG 移动 ACK（ReadMovementStats 路径）**没有** GravityModifier，不要给那里加（加了反而 +1100 错误，已验证回退）。
     - 定位方法：Python 手工逐位复刻 WPP 解析，发现真实速度序列 2.5/7.0/4.5/4.71875 在 WPP 读取位 +26 字节处，间隙开头 `00 00 80 3f` = 1.0f 即 GravityModifier。
  3. **PKT v3.1 包头格式**（ymir 0x15）：每包 = direction(4) + cIndex(4) + tick(4) + additionalSize(4) + length(4) + additional + opcode(4) + payload(length-4)。length 为大端？—— 实测 `struct.unpack('>I')` 读第一个包 0x45=69 正确；additionalSize>0 时 additional 内含 unixMilliseconds(double)+comment。
- 剩余 128 个错误（0.75%）：SMSG_DISMOUNT 24（未读完，尾部字段缺）、UPDATE_OBJECT 11（updatefields 尾部字段表差异，深水区）、CMSG_TIME_SYNC_RESPONSE 11、SMSG_CONNECT_TO 4、SMSG_LOAD_EQUIPMENT_SET 4、CMSG_MOVE_WATER_WALK_ACK 4、其余零星 1-3 个。

## 3.80.2.70522（国服经典服后续 build）抓包支持（2026-10-27）
- 样本：`G:\SniffTools\dumps\dump_3.80.2.70522_2026-10-22_06-08-44.pkt`（PKT v3.1，7176 包）
- **解析率演进**：加载失败（TypeInitializationException，build 未注册）→ 88.726% / 错误 189（注册点补齐）→ 90.008% / 97（GravityModifier）→ **90.691% / 错误 48（0.669%）**（GameObject 掩码修复）
- **注册点（7 处，全部 case 映射到 V3_80_2_69137，不建新模块）**：
  1. `Enums/ClientVersionBuild.cs`：`V3_80_2_70522 = 70522`
  2. `Misc/ClientVersion.cs` `GetVersionDefiningBuild`：case → `V3_80_2_69137`
  3. `Misc/ClientVersion.cs` `IsMoPClassicClientVersionBuild`：加 case（决定 Branch=MoP，ParserAttribute 的 MoP 条件注册才生效）
  4. `Misc/ClientVersion.cs` `VersionString`：`"3.80.2.70522"`
  5. `Enums/Version/Opcodes.cs` `GetOpcodeDefiningBuild`：case → `V3_80_2_69137`（opcode 表 switch 走 defining build，无需单独加）
  6. `Enums/Version/UpdateFields.cs` `GetUpdateFieldDictionaryBuild`：case → `V3_80_2_69137`（不加就在这里抛 TypeInitializationException）
  7. GravityModifier / GameObject 掩码条件（见下）
  - `SetVersion` 的 LoadDefaultHandlers 跳过条件无需改：HasFallback 走 IsMoPClassicClientVersionBuild → false 整段跳过。
- **70522 实测结构差异（两处，均已按 build 条件化）**：
  1. 移动块 MoveIndex 后有 `GravityModifier(float)`（同 70579）。不加 → 93 个 UPDATE_OBJECT 漂移（WalkSpeed 全 0、MovementForces 计数爆表）。
  2. `ReadUpdateGameObjectData`（UpdateFieldsHandler553.cs）变更掩码 **22 bit**（69137 为 21 bit，与 5.5.x 国际服一致）。少读 1 bit → StateWorldEffectIDs 的 32 bit 计数错位成天文数字（`Enumerable.Range` 负数异常），49 个错误的根源；因后续有 ResetBitReader 吸收，只在 StateWorldEffectIDs 路径暴露。
- 剩余 48 个错误：20 异常 + 28 未读完。最大单桶 CMSG_AREA_TRIGGER 10（读完 ID+2bit 后还剩 7 字节，尾部字段未知；70579 同样有此问题剩 9 字节）、SMSG_DISMOUNT 4、UPDATE_OBJECT 仅剩 2 个异常（updatefields 深水区）。
- 回归验证：70579 同步受益（UPDATE_OBJECT 23 → 11，总错误 140 → 128）。
- 提取 pkt payload 的 Python 模式（用于手工定位结构差异）：见会话 2026-10-27，核心是逐 bit 复刻 WPP bit reader（MSB-first）+ ReadPackedGuid128（双 mask byte）。

---

## 1.60.1.70790（STR 正式版）抓包支持（2026-11-05）

- 样本：`E:/1.Forever/SniffTools/ymir_forever_1.60.1.70790/dumps/dump_1.60.1.70790_2026-11-05_08-32-14.pkt`
  （PKT V3.1、sniffer 0x17、locale zhCN、75317 包、尾部残余 0；世界包明文，抓包器标定生效）
- **结果演进**：注册 build 后 `862 错误 / 98.663%` → 修正 opcode 段偏移 `20 错误 / 99.549%`
  → 补齐 glue/客户端包 handler `0 错误 / 99.845%` → 兜底无结构包 **`0 错误 / 99.932%`**。
  最终：`Parsed 75266 (99.932%) successfully, 0 (0.000%) with errors, skipped 51, without structure 0`。
  `Packet not fully read` = 0、异常 = 0、`_errors.txt` 已无 "Packets with errors" 段。

### 1. 根因（最重要）：70790 的 0x47 server 主段从 index 0x0100 起整体 +1

正式版在 `0x4700FF` 与 `0x470100` 之间插入了一个新的 server opcode，其后所有 index 顺延 1。
用 70532 与 70790 两份 dump 逐 opcode 比对「众数载荷长度」自动求偏移：**830 包投 +1、
129 包投 0，且投 0 的全部落在 0x4700xx**；逐字节铁证：

| 70532 | 载荷 | 70790 | 载荷 | 含义 |
|---|---|---|---|---|
| `0x4701F2` | 8B `00 00 00 00` | `0x4701F3` | 8B 同值 | SMSG_ACTIVE_SCHEDULED_WORLD_STATE_INFO |
| `0x4701F3` | 13B `ID+Value+Hidden` | `0x4701F4` | 13B 逐字节同构 | SMSG_UPDATE_WORLD_STATE |
| `0x47018C` | 54B | `0x47018D` | 53B 前 12B 同构 | SMSG_CRITERIA_UPDATE |
| `0x470162` | | `0x470163` | | SMSG_AI_REACTION |

**0x4700xx 段不变**（0x470041/42/0C0/0CD/064 等值同构），其它段
`0x4B / 0x4D / 0x5E / 0x60 / 0x69` 完全不变（70790 命中率 100%，
`0x60000E` MOVE_UPDATE、`0x5E0000` UPDATE_OBJECT 解析本就正确）。
⇒ 不要给整个 opcode 表做全局平移，也不要逐包去改旧 handler 硬吞错误。

### 2. 修改文件（全部带 70790 版本限定，其它 build 行为不变）

| 文件 | 内容 |
|---|---|
| `Enums/ClientVersionBuild.cs` | 新增 `V1_60_1_70790 = 70790` |
| `Misc/ClientVersion.cs` | 3 处 case（GetVersionDefiningBuild / GetFallback / IsForever）+ VersionString；**14:12 追加**：`GetVersionDefiningBuild(70790) → V1_60_1_70790`、`FallbackVersionDefiningBuild(70790) → V1_60_1_69876` |
| `WowPacketParser.slnx` | 注册 `WowPacketParserModule.V1_60_1_70790` 项目 |
| `Enums/Version/Opcodes.cs` | GetOpcodeDefiningBuild case；`GetOpcodeDictionary` 前置分支走 70790 表 |
| `Enums/Version/UpdateFields.cs` | GetUpdateFieldDictionaryBuild case |
| **`Enums/Version/V1_60_1_70790/Opcodes.cs`（新建）** | 运行时从 70338 表派生：`direction == ServerToClient && (v & 0xFFFF0000)==0x00470000 && (v & 0xFFFF)>=0x0100` 时 `+1`，其余原样 |
| **`WowPacketParserModule.V1_60_1_70790/`（14:12 新建独立模块）** | `V1_60_1_70790.csproj` + `Parsers/Release70790Handler.cs`：8 个 70790 专用短包 handler（见下）+ 39 个 glue 包的 raw 兜底（单方法多 `[Parser]`，状态从 NoStructure 转 Success）。**控制台直接显示该 DLL 名** |
| `.../V1_60_1_69876/Parsers/MiscHandler.cs` | FEATURE_SYSTEM_STATUS_GLUE_SCREEN 加 70790 分支 |
| `.../V1_60_1_69876/Parsers/QueryHandler.cs` | QUERY_CREATURE_RESPONSE 加 70790 变体分支 |

- 短包 handler（实测载荷）：`CMSG_UNDELETE_CHARACTER`(5B)、`CMSG_QUERY_NEIGHBORHOOD_INFO`(4B)、
  `CMSG_CONSUMABLE_TOKEN_REDEEM_CONFIRMATION`(4B)、`SMSG_ARENA_PREP_OPPONENT_SPECIALIZATIONS`(9B)、
  `CMSG_CHAT_CHANNEL_LIST`(2B)、`CMSG_BUY_ITEM`(41B, PackedGuid128+29B)、
  `SMSG_ACTIVE_SCHEDULED_WORLD_STATE_INFO`(4B 空包, 203 个)。
  未确认语义的尾部一律 `ReadBytes` 原样保留，不伪造字段、不吞数据。
- **FEATURE_SYSTEM_STATUS_GLUE_SCREEN**：70532 是 761B、70790 是 809B，标量区/数组计数重排；
  旧 handler 会把 `ContentSetID=137` 读成 `DisabledGameModesCount`，再按巨大计数读数组 ⇒
  `EndOfStreamException`（3 个样本全崩）。70790 分支保留 43bit 位段 + 已确证标量区，其余 raw。
- **SMSG_QUERY_CREATURE_RESPONSE 变体**：70790 出现 151B 新样本（entry 248362「寻宝者纳夫」，
  SubName「狗头人劳工」）——Name 之后紧跟独立 UTF-8 CString，不是 70532 的「Name 原样重复」或
  固定二进制尾。用 `GetStream(0)` 原始字节做前置判别（Name 尾 0 + 下一段 UTF-8 lead byte），
  只对该变体走专用分支，正确产出 Name/SubName 并完整消费；其余样本完全不受影响。

### 3. 剩余状态（不是包级错误，但也不是「零告警」）

- **skipped 51**：WPP 未注册 opcode（以数值显示，如 `0x4400EC`），多为 0 字节 glue 心跳。
  `Opcode.cs` 是无显式值的顺序枚举，**禁止随手增删成员**（历史实弹：改了会让所有模块 DLL
  内 `[Parser]` 固化枚举值错位，990 个 UPDATE_OBJECT 包路由到 talent 解析器）。保持 NotParsed。
- **without structure 0**（已由 39 类 raw 兜底 handler 清零）。
- 🔴 **口径澄清：`0 errors` ≠ 「字段全部解析正确」**。`Updatefields not fully read` 警告
  70790 实测 **12,571 行**，另有 `Forever update-fields divergence: stopped fragment read ...`
  **1,803 行**（`EndOfStreamException` / `ArgumentOutOfRangeException`）。成因是 Forever 的
  updatefields 落到共享 `V12_1_5_70340` handler，字段边界系统性错位；
  `ReadFragmentDataForeverTolerant()` 捕获异常后保留已解析对象、报告剩余字节
  （最坏样本 `58/687`，剩 629B 未读）。WPP 只把它算 warning，包状态仍 Success。
  **这是内容级不完整**：受影响的是 `SMSG_UPDATE_OBJECT` 里对象的后半段字段，
  EntryID / DynamicFlags / Scale 等前段字段仍正常输出。
  对照 70532 历史产物：同类告警 **20,506 / 3,777**（8,876 个 UPDATE_OBJECT 包），
  70790 是 **12,571 / 1,803**（4,500 个包）—— **1.60.x 全系列共有缺口，不是 70790 回归**。
  曾怀疑 `AddedInVersion(V12_1_5_70340)` 纯数值比较把 ≥70340 的 70790 误判为 12.1.5，
  但 70532（<70340，走 1127）告警更多 ⇒ 该推断证伪，**不要改这个判断**。
  彻底清零需按 Forever 客户端反编译字段布局重写 `V12_0_0_65390` 的 updatefields handler；
  **禁止用「吞掉尾部字节」伪造清零**。
- 🔴 **14:12 已按老大要求改为独立模块**：此前 `GetVersionDefiningBuild()` 把 70790 与
  70338 / 70425 / 70532 一起映射到世代模块 `V1_60_1_69876`，控制台只显示 69876，
  无法直观确认 70790 专属逻辑是否加载。现在 70790 拥有自己的
  `WowPacketParserModule.V1_60_1_70790.dll`，控制台最后一行明确打印该模块名；
  69876 退为 `(fallback)`，通用 handler 一个不少。
  机制：`Handler.Parse` 以 `VersionDefiningBuild` 为 key 起点，按
  `FallbackVersionDefiningBuild` 逐级回退 ⇒ `70790 → 69876 → 12.x → … → 6.x`；
  `Release70790Handler` 注册到 `(V1_60_1_70790, opcode)`，优先级高于 fallback，
  与改造前 `0x4701F3` / `寻宝者纳夫` 等证据完全等价。
  **不要再把它合并回 69876**，否则控制台又看不见专属模块。

### 3.1 13:47 实测复核（最新 Debug 构建 13:34，独立目录重跑，耗时 3:29）

```
Loading module WowPacketParserModule.V1_60_1_69876.dll
[1/1 ...pkt]: Parsing 9.3MB of packets. Detected version 1.60.1.70790
[1/1 ...pkt]: Parsed 75266 (99.932%) packets successfully, 0 (0.000%) with errors,
              skipped 51 (0.068%) and without structure 0 (0.000%) (total: 75317)
```

`Packet not fully read` = 0、控制台异常 = 0、无 `_errors.txt`；两类 updatefields 告警数量
与老大 13:36 那份产物逐条一致 ⇒ 结论稳定可复现。
（此节是**独立模块改造前**的基线记录，模块行仍为 69876。）

### 3.2 14:12 独立 70790 模块改造 + 实测（Debug 全量重建，0 警告 0 错误）

改动：新建 `WowPacketParserModule.V1_60_1_70790` 项目（`AssemblyName` 与枚举同名、
输出到 `bin/Debug/Parsers/`）；`Release70790Handler.cs` 从 69876 **移动**（不是复制，
避免同 opcode 双份注册）并改 namespace；`GetVersionDefiningBuild(70790)` 返回 70790、
`FallbackVersionDefiningBuild(70790)` 返回 69876；`slnx` 注册项目。
69876 模块里 `MiscHandler` / `QueryHandler` 的 70790 版本分支保留，作为 fallback 加载仍生效。

```
Loading module WowPacketParserModule.V1_60_1_69876.dll (fallback)
Loading module WowPacketParserModule.V12_0_0_65390.dll (fallback)
...
Loading module WowPacketParserModule.V6_0_2_19033.dll (fallback)
Loading module WowPacketParserModule.V1_60_1_70790.dll
[1/1 ...pkt]: Parsing 9.3MB of packets. Detected version 1.60.1.70790
[1/1 ...pkt]: Parsed 75266 (99.932%) packets successfully, 0 (0.000%) with errors,
              skipped 51 (0.068%) and without structure 0 (0.000%) (total: 75317)
```

`tried to overwrite delegate` = 0；新产物与改造前**逐字节一致**
（2,218,007 行 / 100,440,948 字节）；`寻宝者纳夫` 1 处、`0x4701F3` 203 个、
805B glue 3 个、`Updatefields not fully read` 12,571 / `divergence` 1,803 全不变
⇒ 模块拆分零回归，且控制台可直接看到专属模块。

### 4. 回归（同一份 Release 产物）

| dump | 结果 | 与本次改动关系 |
|---|---|---|
| 70532（65501 包） | **0 错误**（`without structure 3446` 为 70532 历史固有：39 类 raw 兜底带 70790 版本限定，不作用于 70532） | 无回归 ✓；**14:12 复测主模块仍是 `V1_60_1_69876.dll`、未加载 70790 模块** |
| 70425（5334 包） | 4 错误（全为 `CMSG_MOVE_SET_ADV_FLY` / `...AIR_FRICTION_ACK`） | 历史固有，未碰移动 handler |
| 70450 | `TypeInitializationException`（UpdateFields 未注册该 build） | 历史缺口，与 70790 无关；待补注册点 |
| 70790（75317 包） | **0 错误 / 0 未读完 / 0 NoStructure** | 本次目标 ✓ |

编译：`dotnet build WowPacketParser.slnx -c Debug` / `-c Release`（14:12 两套产物均已全量重建，
0 错 0 警，输出目录 `WowPacketParser/bin/<配置>/Parsers/` 内必须存在
`WowPacketParserModule.V1_60_1_70790.dll`）。**增量构建不够**：新模块必须进 slnx。
错误明细需 `WowPacketParser.dll.config` 里 `LogPacketErrors=true`。


---

# 1.60.1.70862 支持（2026-11-07）

## 目标
解析 `G:/SniffTools/dumps/dump_1.60.1.70862_2026-11-07_17-49-47.pkt`（48082 包，zhCN，ymir PKT 3.1）。

## 结论（实测）
| 指标 | 首轮 | 最终 |
|---|---|---|
| 成功解析 | 47982 (99.792%) | **48016 (99.863%)** |
| 带错误 | 29 | **0** |
| 无结构 | 8 | **3** |
| 跳过（未映射 C2S） | 63 | 63 |

70790 回归：`dump_1.60.1.70790_2026-11-05_08-32-14.pkt` → 75266/75317 (99.932%)，0 错误，0 无结构。

## opcode 表依据
70862 与 70790 逐 opcode 载荷长度指纹对照（70790 75317 包 vs 70862 48082 包）：
* S2C 0x47 主段同样「低 16 位 >= 0x0100 整体 +1」（0x4701F3 4B 空包 / 0x4701F4 9B 世界状态 /
  0x4702B1/2B2/2C9/2D0/2DB/2ED/2FD/300/304/308/30B/30D/327/347/35B/364/373/375/377 全部同长度同分布）。
* 其余段（0x4B/0x4D/0x5E/0x60/0x66/0x67/0x69）不变。
* **C2S 0x44 组的 -2 偏移不要全局套用**：按 core `ClassicOpcodes.cpp` 的 70755 插位（0x440071/0x440072）
  做全局 -2 后 70862 反而 14 错误 / 32 无结构（该表混有 newer 编号），已回退，仅保留已证实的少数映射需求。

## 新增/修改文件
* `WowPacketParser/Enums/ClientVersionBuild.cs` — `V1_60_1_70862 = 70862`
* `WowPacketParser/Misc/ClientVersion.cs` — VersionDefiningBuild 独立模块；fallback **70862 -> 70790 -> 69876**
  （70790 模块里的正式版短包 handler 带 addedInVersion 语义，70862 自动命中）；VersionString；IsForeverClientVersionBuild
* `WowPacketParser/Enums/Version/Opcodes.cs` — using + GetOpcodeDefiningBuild + GetOpcodeDictionary 分支
* `WowPacketParser/Enums/Version/UpdateFields.cs` — 70862 -> V1_60_1_69876 字段字典
* `WowPacketParser/Enums/Version/V1_60_1_70862/Opcodes.cs` — 独立表（S2C +1）
* `WowPacketParserModule.V1_60_1_70862/` — 新模块（csproj + Parsers/Release70862Handler.cs），slnx 已加
* `WowPacketParserModule.V1_60_1_69876/Parsers/MiscHandler.cs` — FEATURE_SYSTEM_STATUS_GLUE_SCREEN 完整解码（805B）
* `WowPacketParserModule.V1_60_1_69876/Parsers/QueryHandler.cs` — 6 字节「无此生物」短回包
* `WowPacketParserModule.Substructures/ItemHandler.cs` — Forever 也读 ItemBonusKey 的 Modifications 计数

## 已完整解码的重点 UI 包：SMSG_FEATURE_SYSTEM_STATUS_GLUE_SCREEN（805B，70790/70862 共用）
```
43 bit：25 bool + RealmHiddenAlertLength(11) + 7 bool（bit36=EuropaTicket, bit37=LaunchETA）
23 个标量：TokenPoll(300) Kiosk TokenBalance MaxCharactersPerRealm(70) LiveRegionCopyCount
  ActiveBoost(12) TrialBoost MinExpansion MaxExpansion ContentSetID(137)
  DisabledGameModesCount(2) GameRuleValuesCount(53) AvailableGameModeIDCount(6)
  ActiveTimerunningSeasonID RemainingSeasonSeconds ConversionMinCharAge(86400) ConversionMaxSeasonID(-1)
  MaxGuidLookups(32) NameLookupInterval(32) NotFoundCacheTime(10) DebugTimeEventCount MostRecentTimeEventID
  Unk32 EventRealmQueues(2800)
EuropaTicket：4 bit 布尔 + 节流状态1(4×u32) + 节流状态2(**3×u32，无 MaxTries**，实测 6 样本一致)
LaunchETA（按位） / RealmHiddenAlert 字符串
DisabledGameModes 2×(u8+i32+i32)=(3,13,0)(2,5,0) ✓；GameRules 53×(i32 Rule + i32 Value + f32) 636B ✓
AvailableGameModeID 6×i32 = 24B ✓  ⇒ 0x06+92+1+16+12+18+636+24 = 805 精确闭合
```

## 70862 新增 S2C 报文（70790 没有，此前记为无结构）
| opcode | 名称 | 长度 | 结构 |
|---|---|---|---|
| 0x470244 | SMSG_GOSSIP_POI | 57 | ID/Flags/XYZ/Icon/Importance/WMOGroupID + 6bit 名长 + 名字 |
| 0x47027F | SMSG_COMMERCE_TOKEN_GET_MARKET_PRICE_RESPONSE | 20 | u64 + 3×u32 |
| 0x4702C3 | SMSG_CATALOG_SHOP_LICENSE_DATA | 1573/56/76 | 4×u32 头 + N×u32 授权ID + 原始尾部 |
| 0x47037B | SMSG_BULK_PURCHASE_UPDATE_RESPONSE | 4 | u32 Result |
| 0x470380 | SMSG_TIERED_ENTRANCE_OPEN_RESPONSE | 4 | u32 Result |

## 已知剩余（非错误）
1. **63 个未映射 C2S**（0x4400EC/0x4400E0/0x4400CC 等）：客户端 70755+ 在 0x44 组插了两条新消息，
   数值与 70338 表整体错位；全局平移实测会引入回归，需按 core 的 `Classic.Build70755.ClientNewMessages`
   逐条确认后再映射。当前按原始 opcode 输出（NotParsed），不影响 S2C 数据解析。
2. **updatefields 诊断 11208 处**（Unit/Player 常见 100B、Item 16B 残留）：Forever 的 12.x 定制字段布局与
   WPP 的 12.1.5 handler 在部分 fragment 上仍不一致（70790 基线 12571 处，历史遗留）。已启用容错读取，
   不会抛异常、不会丢包；`Values` 更新里少数 unit 字段可能错位（create 块正常）。
3. 每日/登录短包若有新 build 变化，继续按 `Release70862Handler` 里同样的「实测字节精确读到包尾」方式补。
