using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;
using CoreParsers = WowPacketParser.Parsing.Parsers;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class MiscHandler
    {
        // WoW Forever 1.60.1 CMSG_ENABLE_NAGLE：4 字节单调递增的毫秒计数
        // （如 0x01865AA4 = 25580708，间隔约 22s 的两包相差 23578）。core 的旧 handler
        // 只在 RemovedInVersion(V4_3_4_15595) 时读取，对 Forever 分支不读导致 not fully read。
        [Parser(Opcode.CMSG_ENABLE_NAGLE)]
        public static void HandleEnableNagle(Packet packet)
        {
            packet.ReadUInt32("Time");
        }

        // WoW Forever 1.60.1 CMSG_LOGOUT_CANCEL：1 字节（观测值 0x00），core 旧 handler 读 0 字节
        [Parser(Opcode.CMSG_LOGOUT_CANCEL)]
        public static void HandleLogoutCancel(Packet packet)
        {
            packet.ReadByte("Unk");
        }

        // WoW Forever 1.60.1 CMSG_SET_ACTION_BUTTON：10 字节。
        // 服务端 SpellPackets.cpp SetActionButton::Read 权威结构：
        //   `_worldPacket >> Action`（u64）`_worldPacket >> index`（u16）
        // 拆解见 MiscHandler.cpp：ACTION_BUTTON_ACTION = X & 0x00FFFFFFFFFFFFFF，
        // ACTION_BUTTON_TYPE = (X & 0xFF00000000000000) >> 56。
        // 上游 core 的 V5_1_0+ handler 用 StartBitStream 按 8 字节位流读，对 Forever 错位。
        [Parser(Opcode.CMSG_SET_ACTION_BUTTON)]
        public static void HandleSetActionButton(Packet packet)
        {
            var action = packet.ReadUInt64("Action");
            packet.ReadUInt16("ActionBarIndex");

            packet.AddValue("ActionID", action & 0x00FFFFFFFFFFFFFF);
            packet.AddValue("Type", (ActionButtonType)((action & 0xFF00000000000000) >> 56));
        }

        // WoW Forever 1.60.1 SMSG_WORLD_SERVER_INFO：11 字节固定长度。
        // Layout: [uint32 DifficultyID][PackedGuid128 HouseGUID][PackedGuid128 HouseOwnerAccountGUID]
        //         [PackedGuid128 HouseCosmeticOwnerGUID][uint8 Flags]
        // V9 handler 多读第 4 个 PackedGuid128（NeighborhoodGUID）而在最后一个 mask 字节 EOF；
        // Forever 只有 3 个 guid，随后是 1 字节标志（观测值 0x20 / 0x00）。
        [Parser(Opcode.SMSG_WORLD_SERVER_INFO)]
        public static void HandleWorldServerInfo(Packet packet)
        {
            CoreParsers.MovementHandler.CurrentDifficultyID = packet.ReadUInt32<DifficultyId>("DifficultyID");
            packet.ReadPackedGuid128("HouseGUID");
            packet.ReadPackedGuid128("HouseOwnerAccountGUID");
            packet.ReadPackedGuid128("HouseCosmeticOwnerGUID");
            packet.ReadByte("Flags");
        }

        // WoW Forever 1.60.1 CMSG_BATTLE_PAY_CONFIRM_PURCHASE_RESPONSE：空包（Length 0）。
        // V6 handler 读 Bit + Int32 + Int64，对空包直接 EOF。
        [Parser(Opcode.CMSG_BATTLE_PAY_CONFIRM_PURCHASE_RESPONSE)]
        public static void HandleBattlePayConfirmPurchaseResponse(Packet packet)
        {
        }

        // WoW Forever 1.60.1 EuropaTicket 节流状态：16 字节。
        // 载荷字节序为 [PerMilliseconds][TryCount][LastResetTimeBeforeNow][MaxTries]
        // （观测值 60000, 0, 1309/1693/39921 随抓包时间增长, 1），与 V6 的字段顺序不同。
        private static void ReadForeverThrottleState(Packet packet, params object[] idx)
        {
            packet.ReadUInt32("PerMilliseconds", idx);
            packet.ReadUInt32("TryCount", idx);
            packet.ReadUInt32("LastResetTimeBeforeNow", idx);
            packet.ReadUInt32("MaxTries", idx);
        }

        // 70790 / 70862 glue 状态包：805 字节固定布局（70790 3 样本 + 70862 3 样本逐字节一致，
        // 仅 RemainingTimerunningSeasonSeconds / 节流 LastResetTime 等时间值不同）。
        //
        // 完整布局（按 6 个样本核对，字段消费量精确闭合 805 字节）：
        //   [43 bit] 25 bool + RealmHiddenAlertLength(11) + 7 bool（bit36=EuropaTicket, bit37=LaunchETA）
        //   [23 个标量 @0x06..0x61] u32 TokenPoll / u32 KioskSessionMinutes / i32 TokenBalance /
        //     i32 MaxCharactersPerRealm / u32 LiveRegionCopyCount / i32 ActiveBoost / i32 TrialBoost /
        //     i32 MinExpansion / i32 MaxExpansion / i32 ContentSetID(137) /
        //     u32 DisabledGameModesCount / u32 GameRuleValuesCount / u32 AvailableGameModeIDCount /
        //     i32 ActiveTimerunningSeasonID / i32 RemainingSeasonSeconds / i32 ConversionMinCharAge /
        //     i32 ConversionMaxSeasonID / i16 MaxGuidLookups / i16 NameLookupInterval /
        //     u32 NotFoundCacheTime / u32 DebugTimeEventCount / i32 MostRecentTimeEventID /
        //     i32 Unk32 / u32 EventRealmQueues
        //   [EuropaTicket 配置 @0x62] 4 bit 布尔（1 字节）+ 节流状态1 (4×u32) + 节流状态2 (3×u32)
        //     —— 实测第二个状态只有 3 个 u32（无 MaxTries），紧跟后续数组，6 个样本一致
        //   [LaunchETA] 仅当 bit37 置位时出现（本抓包 0）
        //   [RealmHiddenAlert 字符串] 长度 = 11 bit 字段（本抓包 0）
        //   [DisabledGameModes] 2 × (u8 GameMode + i32 ContentSetID + i32 GameModeRecordID) = 18B
        //   [GameRules] 53 × (i32 Rule + i32 Value + f32 ValueF) = 636B
        //   [AvailableGameModeID] 6 × i32 = 24B
        //   [DebugTimeEvent] 0 项（u32 TimeEvent + 7bit 文本长度 + 字符串）
        // 校验：0x06 + 92 + 1 + 16 + 12 + 18 + 636 + 24 = 805。
        private static void HandleFeatureSystemStatusGlueScreenRelease(Packet packet)
        {
            // 43 bit 位段：与 legacy handler 同样的 25+11+7 切分，逐个命名便于 UI 开关核对
            packet.ReadBit("BpayStoreAvailable");
            packet.ReadBit("CharUndeleteEnabled");
            packet.ReadBit("CommerceServerEnabled");
            packet.ReadBit("PaidCharacterTransfersBetweenBnetAccountsEnabled");
            packet.ReadBit("VeteranTokenRedeemWillKick");
            packet.ReadBit("WorldTokenRedeemWillKick");
            packet.ReadBit("ExpansionPreorderInStore");
            packet.ReadBit("KioskModeEnabled");
            packet.ReadBit("CompetitiveModeEnabled");
            packet.ReadBit("BoostEnabled");
            packet.ReadBit("TrialBoostEnabled");
            packet.ReadBit("RedeemForBalanceAvailable");
            packet.ReadBit("LiveRegionCharacterListEnabled");
            packet.ReadBit("LiveRegionCharacterCopyEnabled");
            packet.ReadBit("LiveRegionAccountCopyEnabled");
            packet.ReadBit("LiveRegionKeyBindingsCopyEnabled");
            packet.ReadBit("BrowserCrashReporterEnabled");
            packet.ReadBit("IsEmployeeAccount");
            packet.ReadBit("UseBleep");
            packet.ReadBit("NameReservationOnly");
            packet.ReadBit("TimerunningEnabled");
            packet.ReadBit("ScriptsDisallowedForBeta");
            packet.ReadBit("PlayerIdentityOptionsEnabled");
            packet.ReadBit("AccountExportEnabled");
            packet.ReadBit("AccountLockedPostExport");

            var realmHiddenAlertLen = (int)packet.ReadBits("RealmHiddenAlertLength", 11);

            var europaTicket = packet.ReadBit("IsEuropaTicketSystemStatusEnabled");
            var launchEta = packet.ReadBit("IsLaunchETA");
            packet.ReadBit("NavBarEnabled");
            packet.ReadBit("CharacterSelectListModeRealmless");
            packet.ReadBit("WowTokenLimitedMode");
            packet.ReadBit("GlobalUserGeneratedContentMuteEnabled");
            packet.ReadBit("AccountUserGeneratedContentIsRisky");

            packet.ResetBitReader();

            packet.ReadUInt32("TokenPollTimeSeconds");
            packet.ReadUInt32("KioskSessionMinutes");
            packet.ReadInt32("TokenBalanceAmount");
            packet.ReadInt32("MaxCharactersPerRealm");
            var liveRegionCopyCount = packet.ReadUInt32("LiveRegionCharacterCopySourceRegionsCount");
            packet.ReadInt32("ActiveCharacterUpgradeBoostType");
            packet.ReadInt32("ActiveClassTrialBoostType");
            packet.ReadInt32("MinimumExpansionLevel");
            packet.ReadInt32("MaximumExpansionLevel");
            packet.ReadInt32("ContentSetID");
            var disabledGameModesCount = packet.ReadUInt32("DisabledGameModesCount");
            var gameRuleValuesCount = packet.ReadUInt32("GameRuleValuesCount");
            var availableGameModeIDCount = packet.ReadUInt32("AvailableGameModeIDCount");
            packet.ReadInt32("ActiveTimerunningSeasonID");
            packet.ReadInt32("RemainingTimerunningSeasonSeconds");
            packet.ReadInt32("TimerunningConversionMinCharacterAge");
            packet.ReadInt32("TimerunningConversionMaxSeasonID");
            packet.ReadInt16("MaxPlayerGuidLookupsPerRequest");
            packet.ReadInt16("NameLookupTelemetryInterval");
            packet.ReadUInt32("NotFoundCacheTimeSeconds");
            var debugTimeEventCount = packet.ReadUInt32("DebugTimeEventCount");
            packet.ReadInt32("MostRecentTimeEventID");
            packet.ReadInt32("Unk32");
            packet.ReadUInt32("EventRealmQueues");

            if (europaTicket)
            {
                packet.ResetBitReader();
                packet.ReadBit("TicketsEnabled");
                packet.ReadBit("BugsEnabled");
                packet.ReadBit("ComplaintsEnabled");
                packet.ReadBit("SuggestionsEnabled");
                packet.ResetBitReader();
                // 节流状态1：PerMilliseconds / TryCount / LastResetTimeBeforeNow / MaxTries
                ReadForeverThrottleState(packet, "ThrottleState");
                // 节流状态2：实测只有 3 个 u32（无 MaxTries），与后续数组字节严格对齐
                packet.ReadUInt32("PerMilliseconds", "ExpensiveThrottleState");
                packet.ReadUInt32("TryCount", "ExpensiveThrottleState");
                packet.ReadUInt32("LastResetTimeBeforeNow", "ExpensiveThrottleState");
            }

            if (launchEta)
                packet.ReadInt32("LaunchETA");

            if (realmHiddenAlertLen > 0)
                packet.ReadWoWString("RealmHiddenAlert", realmHiddenAlertLen);

            for (var i = 0; i < liveRegionCopyCount; ++i)
                packet.ReadUInt32("LiveRegionCharacterCopySourceRegion", i);

            for (var i = 0; i < disabledGameModesCount; ++i)
            {
                packet.ReadByte("GameMode", i);
                packet.ReadInt32("ContentSetID", i);
                packet.ReadInt32("GameModeRecordID", i);
            }

            for (var i = 0; i < gameRuleValuesCount; ++i)
            {
                packet.ReadInt32E<GameRule>("Rule", i);
                packet.ReadInt32("Value", i);
                packet.ReadSingle("ValueF", i);
            }

            for (var i = 0; i < availableGameModeIDCount; ++i)
                packet.ReadInt32("AvailableGameModeID", i);

            for (var i = 0; i < debugTimeEventCount; ++i)
            {
                packet.ReadUInt32("TimeEvent", i);
                packet.ResetBitReader();
                var textLen = (int)packet.ReadBits("TextLength", 7, i);
                packet.ReadWoWString("Text", textLen, i);
            }
        }

        // WoW Forever 1.60.1 SMSG_FEATURE_SYSTEM_STATUS_GLUE_SCREEN：745 字节固定布局（3/3 载荷逐字节验证）。
        // Layout: [43bit 位段: 25 bool + realmHiddenAlertLen(11) + 7 bool]
        //         [标量区 92B @0x06-0x61][europa 配置 33B @0x62-0x82][2×9B DisabledGameModes @0x83-0x94]
        //         [48×12B GameRules @0x95-0x2D4][5×i32 AvailableGameModeID @0x2D5-0x2E8]
        // 字节级锚点（与官方 12.1.0 解析输出对照）：TokenPoll=300 @0x06、MaxCharactersPerRealm=70 @0x12、
        // ContentSetID=137 @0x2A（89 00 00 00，0x1E-0x29 为 i32+i32+i16+i16 全零 12B，边界由 137 锚定）、
        // DisabledGameModesCount/GameRuleValuesCount/AvailableGameModeIDCount=2/48/5 @0x2E/@0x32/@0x36
        // （恰好等于尾部 2×9B / 48×12B / 5×4B 数组）、RemainingTimerunningSeasonSeconds @0x3E（动态 32287）、
        // TimerunningConversionMinCharacterAge=86400 @0x42、TimerunningConversionMaxSeasonID=-1 @0x46、
        // i16×2=(32,32) @0x4A、NotFoundCacheTimeSeconds=10 @0x4E、EventRealmQueues=2672 @0x5E；
        // DisabledGameModes 条目 (3,13,0)(2,5,0) 与 AvailableGameModeID[0]=8
        // 同 12.1.0 官方输出精确一致。europa 配置 = 4 bool 字节 + 2×16B 节流状态，位于 EventRealmQueues 之后
        // （12.1.0+ 布局位置）。V12 handler 的 i64 RedeemForBalanceAmount/位段布局对 Forever 均错位，故此处全量自定义。
        [Parser(Opcode.SMSG_FEATURE_SYSTEM_STATUS_GLUE_SCREEN)]
        public static void HandleFeatureSystemStatusGlueScreen(Packet packet)
        {
            if (ClientVersion.AddedInVersion(ClientVersionBuild.V1_60_1_70790))
            {
                HandleFeatureSystemStatusGlueScreenRelease(packet);
                return;
            }

            packet.ReadBit("BpayStoreAvailable");
            packet.ReadBit("CharUndeleteEnabled");
            packet.ReadBit("CommerceServerEnabled");
            packet.ReadBit("PaidCharacterTransfersBetweenBnetAccountsEnabled");
            packet.ReadBit("VeteranTokenRedeemWillKick");
            packet.ReadBit("WorldTokenRedeemWillKick");
            packet.ReadBit("ExpansionPreorderInStore");
            packet.ReadBit("KioskModeEnabled");

            packet.ReadBit("CompetitiveModeEnabled");
            packet.ReadBit("BoostEnabled");
            packet.ReadBit("TrialBoostEnabled");
            packet.ReadBit("RedeemForBalanceAvailable");
            packet.ReadBit("LiveRegionCharacterListEnabled");
            packet.ReadBit("LiveRegionCharacterCopyEnabled");
            packet.ReadBit("LiveRegionAccountCopyEnabled");
            packet.ReadBit("LiveRegionKeyBindingsCopyEnabled");

            packet.ReadBit("BrowserCrashReporterEnabled");
            packet.ReadBit("IsEmployeeAccount");
            packet.ReadBit("UseBleep");
            packet.ReadBit("NameReservationOnly");
            packet.ReadBit("TimerunningEnabled");
            packet.ReadBit("ScriptsDisallowedForBeta");
            packet.ReadBit("PlayerIdentityOptionsEnabled");
            packet.ReadBit("AccountExportEnabled");
            packet.ReadBit("AccountLockedPostExport");

            var realmHiddenAlertLen = (int)packet.ReadBits("RealmHiddenAlertLength", 11);

            var europaTicket = packet.ReadBit("IsEuropaTicketSystemStatusEnabled");
            var launchEta = packet.ReadBit("IsLaunchETA");
            packet.ReadBit("NavBarEnabled");
            packet.ReadBit("CharacterSelectListModeRealmless");
            packet.ReadBit("WowTokenLimitedMode");
            packet.ReadBit("GlobalUserGeneratedContentMuteEnabled");
            packet.ReadBit("AccountUserGeneratedContentIsRisky");

            packet.ResetBitReader();

            packet.ReadUInt32("TokenPollTimeSeconds");
            packet.ReadUInt32("KioskSessionMinutes");
            packet.ReadInt32("TokenBalanceAmount"); // Forever 为 i32（V3_80_2 是 i64）
            packet.ReadInt32("MaxCharactersPerRealm");
            var regionCount = packet.ReadUInt32("LiveRegionCharacterCopySourceRegionsCount");
            for (var i = 0; i < regionCount; ++i)
                packet.ReadUInt32("LiveRegionCharacterCopySourceRegion", i); // Forever 紧跟计数内联
            packet.ReadInt32("ActiveCharacterUpgradeBoostType");
            packet.ReadInt32("ActiveClassTrialBoostType");
            packet.ReadInt16("MinimumExpansionLevel");
            packet.ReadInt16("MaximumExpansionLevel"); // 0x28，锚定 ContentSetID 真位 0x2A
            packet.ReadInt32("ContentSetID"); // 观测值 137
            var disabledGameModesCount = packet.ReadUInt32("DisabledGameModesCount");
            var gameRuleValuesCount = packet.ReadUInt32("GameRuleValuesCount");
            var availableGameModeIDCount = packet.ReadUInt32("AvailableGameModeIDCount");
            packet.ReadInt32("ActiveTimerunningSeasonID");
            packet.ReadInt32("RemainingTimerunningSeasonSeconds"); // i32 @0x3E，观测 0 / 32287（动态低位，同 V3_80_2 宽度）
            packet.ReadInt32("TimerunningConversionMinCharacterAge");
            packet.ReadInt32("TimerunningConversionMaxSeasonID");
            packet.ReadInt16("MaxPlayerGuidLookupsPerRequest");
            packet.ReadInt16("NameLookupTelemetryInterval");
            packet.ReadUInt32("NotFoundCacheTimeSeconds");
            var debugTimeEventCount = packet.ReadUInt32("DebugTimeEventCount");
            packet.ReadInt32("MostRecentTimeEventID");
            packet.ReadInt32("Unk32");
            packet.ReadUInt32("EventRealmQueues"); // u32 @0x5E，观测 2672

            if (europaTicket)
            {
                packet.ResetBitReader();
                packet.ReadBit("TicketsEnabled");
                packet.ReadBit("BugsEnabled");
                packet.ReadBit("ComplaintsEnabled");
                packet.ReadBit("SuggestionsEnabled");
                packet.ResetBitReader();
                ReadForeverThrottleState(packet, "ThrottleState");
                ReadForeverThrottleState(packet, "ExpensiveThrottleState");
            }

            if (launchEta)
                packet.ReadInt32("LaunchETA");

            packet.ReadWoWString("RealmHiddenAlert", realmHiddenAlertLen);

            for (var i = 0; i < disabledGameModesCount; ++i)
            {
                packet.ReadByte("GameMode", i);
                packet.ReadInt32("ContentSetID", i);
                packet.ReadInt32("GameModeRecordID", i);
            }

            for (var i = 0; i < gameRuleValuesCount; ++i)
            {
                packet.ReadInt32E<GameRule>("Rule", i);
                packet.ReadInt32("Value", i);
                packet.ReadSingle("ValueF", i); // Forever 无条件携带（观测恒 0）
            }

            for (var i = 0; i < availableGameModeIDCount; ++i)
                packet.ReadInt32("AvailableGameModeID", i);

            for (var i = 0; i < debugTimeEventCount; ++i)
            {
                packet.ReadUInt32("TimeEvent", i);
                packet.ResetBitReader();
                var textLen = (int)packet.ReadBits("TextLength", 7, i);
                packet.ReadWoWString("Text", textLen, i);
            }
        }

        // WoW Forever 1.60.1 SMSG_FEATURE_SYSTEM_STATUS：859 字节固定布局（1/1 载荷逐字节验证）。
        // 与官方 12.1.0 解析输出（dump_12.1.0.70575_parsed.txt）逐字段对照定型：
        // [标量区] ComplaintStatus u8 @0x00=2、CfgRealmID u32 @0x01、CfgRealmRecID i32 @0x05、
        //          RAFSystem 5×u32 @0x09（全 0）、CommercePricePollTimeSeconds u32=300 @0x1D；
        //          Forever 无 KioskSessionDurationMinutes（12.1.0 在 CommercePricePoll 之后）——
        //          QuickJoinConfig 的 22 个 float 与 12.1.0 官方输出逐值相等（ToastDuration=7 起，
        //          ThrottleDfBestPriority=80 止），锚定 QuickJoin 起点 @0x21（0x21 处 float 7.0 即
        //          ToastDuration，非 KioskSessionDurationMinutes）
        // [QuickJoinConfig] 22×float @0x21-0x78 + ToastsDisabled bit @0x79（观测 False）
        // [RedeemForBalanceAmount i64 @0x7A]=0（V12/V3_80_2 均为 i64）、ClubsPresenceDelay u32 @0x82=0、
        //          ClubPresenceUnsubscribeDelay u32=60000 @0x86（同 12.1.0）
        // [Squelch] IsSquelched bit @0x8A + PackedGuid128 BnetAccountID + GuildGUID，共 9B @0x8A-0x93
        //          （BnetAccountID 高位字节 0x78、GuildGUID 空，同 12.1.0 形态）
        // [AgeVerificationRestrictionState i32 @0x94]=0、ContentSetID i32=137 @0x98、
        //          DisabledGameModesCount=2 @0x9C、GameRulesCount=48 @0xA0、
        //          ActiveTimerunningSeasonID=0 @0xA4、RemainingTimerunningSeasonSeconds=32765 @0xA8、
        //          MaxPlayerGuidLookupsPerRequest/NameLookupTelemetryInterval i16×2=(32,32) @0xAC、
        //          NotFoundCacheTimeSeconds=10 @0xB0、RealmPvpTypeOverride=0 @0xB4、
        //          聊天节流 7×i32=[10,1,1,1,20,1,20] @0xB8（与 12.1.0 逐值一致）、性能 3×float=0 @0xD4
        // [DisabledGameModes] 2×9B @0xE0-0xF1：(GameMode=3,ContentSetID=13,0)(2,5,0)
        // [GameRules] 48×12B @0xF2-0x331（Rule i32/Value i32/ValueF float，同 12.1.0 结构）
        // [尾部位段 8B @0x332-0x339 = e1 31 e4 64 48 00 44 00] 39 bool + Unknown1027StrLen(10bit)=0
        //          + 8 bool（57bit，末字节 7bit 对齐填充）：
        //          · 前 39 bool 名单 = 12.1.0 清单去掉 KioskModeEnabled/BrowserCrashReporterEnabled，
        //            经同服 GLUE_SCREEN 位段交叉验证 10/10 吻合（BpayStoreAvailable/CharUndeleteEnabled/
        //            CommerceServerEnabled/VeteranTokenRedeemWillKick/WorldTokenRedeemWillKick/
        //            CompetitiveModeEnabled/RedeemForBalanceAvailable/ScriptsDisallowedForBeta/
        //            TimerunningEnabled/PlayerIdentityOptionsEnabled 全部同值）；
        //            HasEuropaTicketSystemStatus=1（有 europa 块）/HasSessionAlert=0（无 SessionAlert 块）结构自证；
        //            中段个别名字可能存在 ±1 位偏差（单包无从再细分）
        //          · 后 8 bool 值与 12.1.0 官方逐位一致（IsAccountCurrencyTransferEnabled=True …
        //            NetEaseChatTelemetryEnabled/LobbyMatchmakerQueueFromMainlineEnabled/
        //            CanSendLobbyMatchmakerPartyCustomizations=False、AddonProfilingEnabled=True、
        //            GlobalUserGeneratedContentMuteEnabled/AccountUserGeneratedContentIsRisky/
        //            FriendsDisabled=False）
        // [EuropaTicketSystemStatus 33B @0x33A-0x35A] bool 字节 0x70（Tickets=0,Bugs=1,Complaints=1,
        //          Suggestions=1）+ ThrottleState/ExpensiveThrottleState 各 16B，字段序为 V6 序
        //          [MaxTries][PerMilliseconds][TryCount][LastResetTimeBeforeNow]
        //          （观测 (10,60000,0,40960)/(1,60000,0,40960)；MaxTries=10/1 与 12.1.0 相同、
        //          两块 LastResetTimeBeforeNow 同值亦与 12.1.0 形态一致）——与 GLUE_SCREEN 的
        //          ReadForeverThrottleState（PerMilliseconds 序）不同，两 opcode 序不一致系实测结论
        // [Unknown1027 字符串] 长度 0（@bit39-48 全零），无字节 → 0x332+8+1+32=0x35B=859B 精确闭合
        [Parser(Opcode.SMSG_FEATURE_SYSTEM_STATUS)]
        public static void HandleFeatureSystemStatus(Packet packet)
        {
            packet.ReadByte("ComplaintStatus");
            packet.ReadUInt32("CfgRealmID");
            packet.ReadInt32("CfgRealmRecID");

            packet.ReadUInt32("MaxRecruits", "RAFSystem");
            packet.ReadUInt32("MaxRecruitMonths", "RAFSystem");
            packet.ReadUInt32("MaxRecruitmentUses", "RAFSystem");
            packet.ReadUInt32("DaysInCycle", "RAFSystem");
            packet.ReadUInt32("RewardsVersion", "RAFSystem");

            packet.ReadUInt32("CommercePricePollTimeSeconds");
            // Forever 无 KioskSessionDurationMinutes 字段

            packet.ResetBitReader();
            packet.ReadSingle("ToastDuration", "QuickJoinConfig");
            packet.ReadSingle("DelayDuration", "QuickJoinConfig");
            packet.ReadSingle("QueueMultiplier", "QuickJoinConfig");
            packet.ReadSingle("PlayerMultiplier", "QuickJoinConfig");
            packet.ReadSingle("PlayerFriendValue", "QuickJoinConfig");
            packet.ReadSingle("PlayerGuildValue", "QuickJoinConfig");
            packet.ReadSingle("ThrottleInitialThreshold", "QuickJoinConfig");
            packet.ReadSingle("ThrottleDecayTime", "QuickJoinConfig");
            packet.ReadSingle("ThrottlePrioritySpike", "QuickJoinConfig");
            packet.ReadSingle("ThrottleMinThreshold", "QuickJoinConfig");
            packet.ReadSingle("ThrottlePvPPriorityNormal", "QuickJoinConfig");
            packet.ReadSingle("ThrottlePvPPriorityLow", "QuickJoinConfig");
            packet.ReadSingle("ThrottlePvPHonorThreshold", "QuickJoinConfig");
            packet.ReadSingle("ThrottleLfgListPriorityDefault", "QuickJoinConfig");
            packet.ReadSingle("ThrottleLfgListPriorityAbove", "QuickJoinConfig");
            packet.ReadSingle("ThrottleLfgListPriorityBelow", "QuickJoinConfig");
            packet.ReadSingle("ThrottleLfgListIlvlScalingAbove", "QuickJoinConfig");
            packet.ReadSingle("ThrottleLfgListIlvlScalingBelow", "QuickJoinConfig");
            packet.ReadSingle("ThrottleRfPriorityAbove", "QuickJoinConfig");
            packet.ReadSingle("ThrottleRfIlvlScalingAbove", "QuickJoinConfig");
            packet.ReadSingle("ThrottleDfMaxItemLevel", "QuickJoinConfig");
            packet.ReadSingle("ThrottleDfBestPriority", "QuickJoinConfig");
            packet.ReadBit("ToastsDisabled", "QuickJoinConfig");

            packet.ReadInt64("RedeemForBalanceAmount");
            packet.ReadUInt32("ClubsPresenceDelay");
            packet.ReadUInt32("ClubPresenceUnsubscribeDelay");

            // Squelch = 9B：bit + 2×PackedGuid128（同 V8 ReadVoiceChatManagerSettings 形态）
            packet.ResetBitReader();
            packet.ReadBit("IsSquelched", "Squelch");
            packet.ReadPackedGuid128("BnetAccountID", "Squelch");
            packet.ReadPackedGuid128("GuildGUID", "Squelch");

            packet.ReadInt32("AgeVerificationRestrictionState");
            packet.ReadInt32("ContentSetID");
            var disabledGameModesCount = packet.ReadUInt32("DisabledGameModesCount");
            var gameRuleValuesCount = packet.ReadUInt32("GameRulesCount");
            packet.ReadInt32("ActiveTimerunningSeasonID");
            packet.ReadInt32("RemainingTimerunningSeasonSeconds");
            packet.ReadInt16("MaxPlayerGuidLookupsPerRequest");
            packet.ReadInt16("NameLookupTelemetryInterval");
            packet.ReadUInt32("NotFoundCacheTimeSeconds");
            packet.ReadUInt32("RealmPvpTypeOverride");

            packet.ReadInt32("AddonChatThrottle.MaxTries");
            packet.ReadInt32("AddonChatThrottle.TriesRestoredPerSecond");
            packet.ReadInt32("AddonChatThrottle.UsedTriesPerMessage");
            packet.ReadInt32("GuildChatThrottle.UsedTriesPerMessage");
            packet.ReadInt32("GuildChatThrottle.TriesRestoredPerSecond");
            packet.ReadInt32("GroupChatThrottle.UsedTriesPerMessage");
            packet.ReadInt32("GroupChatThrottle.TriesRestoredPerSecond");

            packet.ReadSingle("AddonPerformanceMsgWarning");
            packet.ReadSingle("AddonPerformanceMsgError");
            packet.ReadSingle("AddonPerformanceMsgOverall");

            for (var i = 0; i < disabledGameModesCount; ++i)
            {
                packet.ReadByte("GameMode", "DisabledGameModes", i);
                packet.ReadInt32("ContentSetID", "DisabledGameModes", i);
                packet.ReadInt32("GameModeRecordID", "DisabledGameModes", i);
            }

            for (var i = 0; i < gameRuleValuesCount; ++i)
            {
                packet.ReadInt32E<GameRule>("Rule", "GameRules", i);
                packet.ReadInt32("Value", "GameRules", i);
                packet.ReadSingle("ValueF", "GameRules", i);
            }

            // 尾部位段：39 bool + 10bit 字符串长 + 8 bool（57bit，末字节 7bit 填充）
            packet.ResetBitReader();
            packet.ReadBit("VoiceEnabled");
            packet.ReadBit("HasEuropaTicketSystemStatus");
            packet.ReadBit("BpayStoreAvailable");
            packet.ReadBit("ItemRestorationButtonEnabled");
            packet.ReadBit("HasSessionAlert");
            packet.ReadBit("Enabled", "RAFSystem");
            packet.ReadBit("RecruitingEnabled", "RAFSystem");
            packet.ReadBit("CharUndeleteEnabled");

            packet.ReadBit("RestrictedAccount");
            packet.ReadBit("CommerceServerEnabled");
            packet.ReadBit("TutorialEnabled");
            packet.ReadBit("VeteranTokenRedeemWillKick");
            packet.ReadBit("WorldTokenRedeemWillKick");
            packet.ReadBit("CompetitiveModeEnabled");
            packet.ReadBit("RedeemForBalanceAvailable");
            packet.ReadBit("WarModeEnabled");

            packet.ReadBit("CommunitiesEnabled");
            packet.ReadBit("BnetGroupsEnabled");
            packet.ReadBit("CharacterCommunitiesEnabled");
            packet.ReadBit("ClubPresenceAllowSubscribeAll");
            packet.ReadBit("VoiceChatParentalDisabled");
            packet.ReadBit("VoiceChatParentalMuted");
            packet.ReadBit("QuestSessionEnabled");
            packet.ReadBit("IsChatMuted");

            packet.ReadBit("ClubFinderEnabled");
            packet.ReadBit("CommunityFinderEnabled");
            packet.ReadBit("SpeakForMeAllowed");
            packet.ReadBit("DoesAccountNeedAADCPrompt");
            packet.ReadBit("IsAccountOptedInToAADC");
            packet.ReadBit("LfgRequireAuthenticatorEnabled");
            packet.ReadBit("ScriptsDisallowedForBeta");
            packet.ReadBit("TimerunningEnabled");

            packet.ReadBit("PlayerIdentityOptionsEnabled");
            packet.ReadBit("IsPlayerContentTrackingEnabled");
            packet.ReadBit("IsLFDEnabled");
            packet.ReadBit("IsLFREnabled");
            packet.ReadBit("PetHappinessEnabled");
            packet.ReadBit("GuildEventsEditsEnabled");
            packet.ReadBit("GuildTradeSkillsEnabled");

            var unknown1027StrLen = packet.ReadBits("Unknown1027StrLen", 10);

            packet.ReadBit("IsAccountCurrencyTransferEnabled");
            packet.ReadBit("NetEaseChatTelemetryEnabled");
            packet.ReadBit("LobbyMatchmakerQueueFromMainlineEnabled");
            packet.ReadBit("CanSendLobbyMatchmakerPartyCustomizations");
            packet.ReadBit("AddonProfilingEnabled");
            packet.ReadBit("GlobalUserGeneratedContentMuteEnabled");
            packet.ReadBit("AccountUserGeneratedContentIsRisky");
            packet.ReadBit("FriendsDisabled");

            // EuropaTicketSystemStatus：bool 字节 + 2×16B 节流（V6 字段序 MaxTries 在前）
            packet.ResetBitReader();
            packet.ReadBit("TicketsEnabled", "EuropaTicketSystemStatus");
            packet.ReadBit("BugsEnabled", "EuropaTicketSystemStatus");
            packet.ReadBit("ComplaintsEnabled", "EuropaTicketSystemStatus");
            packet.ReadBit("SuggestionsEnabled", "EuropaTicketSystemStatus");

            packet.ResetBitReader();
            packet.ReadUInt32("MaxTries", "EuropaTicketSystemStatus", "ThrottleState");
            packet.ReadUInt32("PerMilliseconds", "EuropaTicketSystemStatus", "ThrottleState");
            packet.ReadUInt32("TryCount", "EuropaTicketSystemStatus", "ThrottleState");
            packet.ReadUInt32("LastResetTimeBeforeNow", "EuropaTicketSystemStatus", "ThrottleState");
            packet.ReadUInt32("MaxTries", "EuropaTicketSystemStatus", "ExpensiveThrottleState");
            packet.ReadUInt32("PerMilliseconds", "EuropaTicketSystemStatus", "ExpensiveThrottleState");
            packet.ReadUInt32("TryCount", "EuropaTicketSystemStatus", "ExpensiveThrottleState");
            packet.ReadUInt32("LastResetTimeBeforeNow", "EuropaTicketSystemStatus", "ExpensiveThrottleState");

            packet.ReadWoWString("Unknown1027", unknown1027StrLen);
        }

        // WoW Forever 1.60.1 SMSG_ACTIVE_SCHEDULED_WORLD_STATE_INFO：恒定 4 字节。
        // 70532 抓包 2515 个、70862/70888 各 154 个样本全部是 4 字节且值为 0；
        // 此前 1.60.1 世代没有 handler，命中 fallback 链更早的版本后全部退化成 hexdump。
        [Parser(Opcode.SMSG_ACTIVE_SCHEDULED_WORLD_STATE_INFO)]
        public static void HandleActiveScheduledWorldStateInfo(Packet packet)
        {
            packet.ReadUInt32("UnkUInt32");
        }

        // WoW Forever 1.60.1 表外 SMSG（wire 0x470376，70888 世代因 +1 规则为 0x470377）：
        // 长度为 18 / 22 / 26（每组 +4 字节），即 (len-2)/4 个 u32 + 尾部 u16；
        // 70532 抓包 18 个样本、70888 抓包 3 个，尾部 u16 恒 0、u32 为 0~5 的小整数。
        [Parser(Opcode.SMSG_UNKNOWN_470376)]
        public static void HandleUnknown470376(Packet packet)
        {
            var count = (int)(packet.Length - 2) / 4;
            for (var i = 0; i < count; ++i)
                packet.ReadUInt32("Values", i);

            packet.ReadUInt16("UnkUInt16");
        }

        // WoW Forever 1.60.1 SMSG_LATENCY_REPORT_PING / CMSG_QUERY_PLAYER_NAMES_FOR_COMMUNITY：
        // 两者载荷结构完全相同（服务端 STATUS_UNHANDLED，无 Read/Write 可对照），
        // 实测样本逐包验证 (len - 8) 恒等于 Count × 21：
        //   70532 的 50/134/218 = 8 + 2/6/10 × 21；70888 的 71/155/239 = 8 + 3/7/11 × 21。
        //   u32 Index, u32 Count, Count × {u32 IpAddress, u32 Latency, u64 Timestamp,
        //                                 u32 UnkUInt32, u8 UnkByte}
        [Parser(Opcode.SMSG_LATENCY_REPORT_PING)]
        [Parser(Opcode.CMSG_QUERY_PLAYER_NAMES_FOR_COMMUNITY)]
        public static void HandleLatencyReportPing(Packet packet)
        {
            packet.ReadUInt32("Index");
            var count = packet.ReadUInt32("Count");

            for (var i = 0; i < count && packet.Position + 21 <= packet.Length; ++i)
            {
                packet.ReadUInt32("IpAddress", i);
                packet.ReadUInt32("Latency", i);
                packet.ReadUInt64("Timestamp", i);
                packet.ReadUInt32("UnkUInt32", i);
                packet.ReadByte("UnkByte", i);
            }
        }
    }
}
