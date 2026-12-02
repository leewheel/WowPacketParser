using System;
using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;
using WowPacketParser.Proto;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;
using CoreParsers = WowPacketParser.Parsing.Parsers;

namespace WowPacketParserModule.V3_80_2_69137.Parsers
{
    public static class MiscellaneousHandler
    {
        public static void ReadAreaPoiData(Packet packet, params object[] idx)
        {
            packet.ReadTime64("StartTime", idx);
            packet.ReadInt32("AreaPoiID", idx);
            packet.ReadInt32("DurationSec", idx);
            packet.ReadUInt32("WorldStateVariableID", idx);
            packet.ReadUInt32("WorldStateValue", idx);
        }

        public static void ReadWhoEntry(Packet packet, params object[] idx)
        {
            CharacterHandler.ReadPlayerGuidLookupData(packet, idx);

            packet.ReadPackedGuid128("GuildGUID", idx);

            packet.ReadUInt32("GuildVirtualRealmAddress", idx);
            packet.ReadInt32<AreaId>("AreaID", idx);

            // Classic 1.60 (WhoPackets.cpp operator<<(WhoEntry)): two more int32 after the area,
            // a {4 x uint32, int8} block and one more flag bit before the guild name.
            var isForever = ClientVersion.IsForeverClientVersionBuild(ClientVersion.Build);
            if (isForever)
            {
                packet.ReadInt32("ClassicUnkAfterArea0", idx);
                packet.ReadInt32("ClassicUnkAfterArea1", idx);
                for (var i = 0; i < 4; ++i)
                    packet.ReadUInt32("ClassicUnkBlock", idx, i);
                packet.ReadByte("ClassicUnkByte", idx);
            }

            packet.ResetBitReader();
            var guildNameLen = packet.ReadBits(7);
            packet.ReadBit("IsGM", idx);
            if (isForever)
                packet.ReadBit("ClassicUnkFlag", idx);

            packet.ReadWoWString("GuildName", guildNameLen, idx);
        }

        public static void ReadGameRuleValuePair(Packet packet, params object[] indexes)
        {
            packet.ReadInt32("Rule", indexes);
            packet.ReadInt32("Value", indexes);
            packet.ReadSingle("ValueF", indexes);
        }

        public static void ReadClientSessionAlertConfig(Packet packet, params object[] idx)
        {
            packet.ReadInt32("Delay", idx);
            packet.ReadInt32("Period", idx);
            packet.ReadInt32("DisplayTime", idx);
        }

        public static void ReadVoiceChatManagerSettings(Packet packet, params object[] idx)
        {
            packet.ResetBitReader();
            packet.ReadBit("IsSquelched", idx);
            packet.ReadPackedGuid128("BnetAccountID", idx);
            packet.ReadPackedGuid128("GuildGUID", idx);
        }

        public static void ReadCliSavedThrottleObjectState(Packet packet, params object[] idx)
        {
            packet.ReadUInt32("MaxTries", idx);
            packet.ReadUInt32("PerMilliseconds", idx);
            packet.ReadUInt32("TryCount", idx);
            packet.ReadUInt32("LastResetTimeBeforeNow", idx);
        }

        public static void ReadCliEuropaTicketConfig(Packet packet, params object[] idx)
        {
            packet.ReadBit("TicketsEnabled", idx);
            packet.ReadBit("BugsEnabled", idx);
            packet.ReadBit("ComplaintsEnabled", idx);
            packet.ReadBit("SuggestionsEnabled", idx);

            ReadCliSavedThrottleObjectState(packet, idx, "ThrottleState");
        }

        public static void ReadDebugTimeInfo(Packet packet, params object[] indexes)
        {
            packet.ReadUInt32("TimeEvent", indexes);
            packet.ResetBitReader();
            var textLen = packet.ReadBits(7);
            packet.ReadWoWString("Text", textLen);
        }

        public static void ReadElaspedTimer(Packet packet, params object[] indexes)
        {
            packet.ReadUInt64("CurrentDuration", indexes);
            packet.ReadInt32("TimerID", indexes);
        }

        [Parser(Opcode.SMSG_PONG)]
        public static void HandleServerPong(Packet packet)
        {
            // 国服 3.80.2：此包长度为0
            if (packet.Length - packet.Position >= 4)
                packet.ReadInt32("Serial");
        }

        [Parser(Opcode.SMSG_MULTIPLE_PACKETS)]
        public static void HandleMultiplePackets(Packet packet)
        {
            packet.WriteLine("{");
            int i = 0;
            while (packet.CanRead())
            {
                int opcode = 0;
                int len = 0;
                byte[] bytes = null;

                len = packet.ReadUInt16();
                opcode = packet.ReadUInt16();
                bytes = packet.ReadBytes(len);

                if (bytes == null || len == 0)
                    continue;

                if (i > 0)
                    packet.WriteLine();

                packet.Write("[{0}] ", i++);

                using (Packet newpacket = new Packet(bytes, opcode, packet.Time, packet.Direction, packet.Number, packet.Writer, packet.FileName))
                    Handler.Parse(newpacket, true);

            }
            packet.WriteLine("}");
        }

        [Parser(Opcode.SMSG_INVALIDATE_PLAYER)]
        public static void HandleReadGuid(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
        }

        [Parser(Opcode.SMSG_PLAYER_SKINNED)]
        public static void HandlePlayerSkinned(Packet packet)
        {
            packet.ReadBit("FreeRepop");
            // 国服 5.5.4.70579 / 3.80.2.70522：包实为 1716 字节大块（疑似 opcode 错位），整体按未知数据读取
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkData", (int)remaining);
        }

        [Parser(Opcode.SMSG_AREA_POI_UPDATE_RESPONSE)]
        public static void HandleAreaPOIUpdateResponse(Packet packet)
        {
            var count = packet.ReadInt32("Count");

            for (var i = 0; i < count; i++)
                ReadAreaPoiData(packet, i);
        }

        [Parser(Opcode.SMSG_CACHE_VERSION)]
        public static void HandleClientCacheVersion(Packet packet)
        {
            packet.ReadInt32("Version");
        }

        [Parser(Opcode.SMSG_WHO)]
        public static void HandleWho(Packet packet)
        {
            packet.ReadUInt32("RequestID");
            // Classic 1.60 writes a plain uint32 entry count instead of the 6 bit field
            var entriesCount = ClientVersion.IsForeverClientVersionBuild(ClientVersion.Build)
                ? packet.ReadUInt32("EntriesCount")
                : packet.ReadBits("EntriesCount", 6);

            for (var i = 0; i < entriesCount; ++i)
                ReadWhoEntry(packet, i);
        }

        [Parser(Opcode.SMSG_ZONE_UNDER_ATTACK)]
        public static void HandleZoneUpdate(Packet packet)
        {
            packet.ReadInt32<AreaId>("AreaID");
        }

        [Parser(Opcode.SMSG_INITIAL_SETUP)]
        public static void HandleInitialSetup(Packet packet)
        {
            packet.ReadByte("ServerExpansionLevel");
            packet.ReadByte("ServerExpansionTier");
        }

        [Parser(Opcode.SMSG_REQUEST_CEMETERY_LIST_RESPONSE)]
        public static void HandleRequestCemeteryListResponse(Packet packet)
        {
            packet.ReadBit("IsTriggered");

            var count = packet.ReadUInt32("Count");
            for (int i = 0; i < count; ++i)
                packet.ReadInt32("CemeteryID", i);
        }

        [Parser(Opcode.SMSG_DISPLAY_GAME_ERROR)]
        public static void HandleDisplayGameError(Packet packet)
        {
            packet.ReadUInt32("Error");
            var hasArg = packet.ReadBit("HasArg");
            var hasArg2 = packet.ReadBit("HasArg2");

            if (hasArg)
                packet.ReadUInt32("Arg");

            if (hasArg2)
                packet.ReadUInt32("Arg2");
        }

        [Parser(Opcode.SMSG_STREAMING_MOVIES)]
        public static void HandleStreamingMovie(Packet packet)
        {
            // 3.80.2 实测：15 字节（80 02 00 00 00 B8 20 02 00 90 25 B6 13 00 90），
            // 首 u32 = 0x280 不是数量，说明 3.80.2 已改结构；只有 1 个样本，按整体消费。
            while (packet.Position < packet.Length)
                packet.ReadByte("UnkTail");
        }

        [Parser(Opcode.SMSG_START_TIMER)]
        public static void HandleStartTimer(Packet packet)
        {
            packet.ReadInt64("TotalTime");
            packet.ReadUInt32E<TimerType>("Type");
            packet.ReadInt64("TimeLeft");

            var hasPlayerGUID = packet.ReadBit("HasPlayerGUID");
            if (hasPlayerGUID)
                packet.ReadPackedGuid128("PlayerGUID");
        }

        [Parser(Opcode.SMSG_WORLD_SERVER_INFO)]
        public static void HandleWorldServerInfo(Packet packet)
        {
            CoreParsers.MovementHandler.CurrentDifficultyID = packet.ReadUInt32<DifficultyId>("DifficultyID");

            packet.ReadBit("IsTournamentRealm");
            packet.ReadBit("XRealmPvpAlert");
            var hasRestrictedAccountMaxLevel = packet.ReadBit("HasRestrictedAccountMaxLevel");
            var hasRestrictedAccountMaxMoney = packet.ReadBit("HasRestrictedAccountMaxMoney");
            var hasInstanceGroupSize = packet.ReadBit("HasInstanceGroupSize");

            if (hasRestrictedAccountMaxLevel)
                packet.ReadUInt32("RestrictedAccountMaxLevel");

            if (hasRestrictedAccountMaxMoney)
                packet.ReadUInt64("RestrictedAccountMaxMoney");

            if (hasInstanceGroupSize)
                packet.ReadUInt32("InstanceGroupSize");

            // 国服 5.5.4.70579 / 3.80.2.70522：尾部多 6 字节
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_ACCOUNT_MOUNT_UPDATE)]
        public static void HandleAccountMountUpdate(Packet packet)
        {
            packet.ReadBit("IsFullUpdate");

            var mountSpellIDsCount = packet.ReadInt32("MountSpellIDsCount");

            for (int i = 0; i < mountSpellIDsCount; i++)
            {
                packet.ReadInt32("MountSpellIDs", i);

                packet.ResetBitReader();
                packet.ReadBits("Flags", 4, i);
            }
        }

        [Parser(Opcode.SMSG_ACCOUNT_HEIRLOOM_UPDATE)]
        public static void HandleAccountHeirloomUpdate(Packet packet)
        {
            packet.ReadBit("IsFullUpdate");

            packet.ReadInt32("ItemCollectionType");

            uint itemCount = packet.ReadUInt32("ItemCount");
            uint flagCount = packet.ReadUInt32("FlagsCount");

            for (uint i = 0u; i < itemCount; i++)
                packet.ReadInt32<ItemId>("ItemID", i);

            for (uint i = 0u; i < flagCount; i++)
                packet.ReadUInt32("Flags", i);
        }

        [Parser(Opcode.SMSG_SET_PLAY_HOVER_ANIM)]
        public static void HandlePlayHoverAnim(Packet packet)
        {
            packet.ReadPackedGuid128("UnitGUID");
            packet.ReadBit("PlayHoverAnim");
        }

        [Parser(Opcode.SMSG_FEATURE_SYSTEM_STATUS)]
        public static void HandleFeatureSystemStatus(Packet packet)
        {
            packet.ReadByte("ComplaintStatus");
            packet.ReadUInt32("CfgRealmID");
            packet.ReadInt32("CfgRealmRecID");

            packet.ReadUInt32("MaxRecruits", "RAFSystem");
            packet.ReadUInt32("MaxRecruitMonths", "RAFSystem");
            packet.ReadUInt32("MaxRecruitmentUses", "RAFSystem");
            // 国服 5.5.4.70579 / 3.80.2.70522：到此为止（22 字节），其余字段不存在
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
            {
                var cnRemaining = packet.Length - packet.Position;
                if (cnRemaining >= 1)
                    packet.ReadBytes("UnkTail", (int)cnRemaining);
                return;
            }
            packet.ReadUInt32("DaysInCycle", "RAFSystem");
            packet.ReadUInt32("RewardsVersion", "RAFSystem");
            packet.ReadUInt32("CommercePricePollTimeSeconds");
            packet.ReadUInt32("KioskSessionDurationMinutes");
            packet.ReadInt64("RedeemForBalanceAmount");
            packet.ReadUInt32("BpayStorePurchaseTimeout");
            packet.ReadUInt32("ClubsPresenceDelay");
            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V5_5_1_63311))
                packet.ReadUInt32("ClubPresenceUnsubscribeDelay");
            packet.ReadInt32("ContentSetID");

            var gameRuleValuesCount = packet.ReadUInt32("GameRuleValuesCount");

            packet.ReadInt32("ActiveTimerunningSeasonID");
            packet.ReadInt32("RemainingTimerunningSeasonSeconds");

            packet.ReadInt16("MaxPlayerGuidLookupsPerRequest");
            packet.ReadInt16("NameLookupTelemetryInterval");
            packet.ReadUInt32("NotFoundCacheTimeSeconds");
            packet.ReadUInt32("RealmPvpTypeOverride");
            packet.ReadInt32("MaxTries", "AddonChatThrottle");
            packet.ReadInt32("TriesRestoredPerSecond", "AddonChatThrottle");
            packet.ReadInt32("UsedTriesPerMessage", "AddonChatThrottle");
            packet.ReadSingle("AddonPerformanceMsgWarning");
            packet.ReadSingle("AddonPerformanceMsgError");
            packet.ReadSingle("AddonPerformanceMsgOverall");

            for (var i = 0; i < gameRuleValuesCount; ++i)
                ReadGameRuleValuePair(packet, "GameRuleValues");

            packet.ResetBitReader();
            packet.ReadBit("VoiceEnabled");
            var hasEuropaTicketSystemStatus = packet.ReadBit("HasEuropaTicketSystemStatus");
            packet.ReadBit("BpayStoreEnabled");
            packet.ReadBit("BpayStoreAvailable");
            packet.ReadBit("BpayStoreDisabledByParentalControls");
            packet.ReadBit("ItemRestorationButtonEnabled");
            packet.ReadBit("BrowserEnabled");
            var hasSessionAlert = packet.ReadBit("HasSessionAlert");

            packet.ReadBit("Enabled", "RAFSystem");
            packet.ReadBit("RecruitingEnabled", "RAFSystem");
            packet.ReadBit("CharUndeleteEnabled");
            packet.ReadBit("RestrictedAccount");
            packet.ReadBit("CommerceServerEnabled");
            packet.ReadBit("TutorialsEnabled");
            packet.ReadBit("VeteranTokenRedeemWillKick");
            packet.ReadBit("WorldTokenRedeemWillKick");

            packet.ReadBit("KioskModeEnabled");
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
            packet.ReadBit("BrowserCrashReporterEnabled");
            packet.ReadBit("SpeakForMeAllowed");

            packet.ReadBit("DoesAccountNeedAADCPrompt");
            packet.ReadBit("IsAccountOptedInToAADC");
            packet.ReadBit("LfgRequireAuthenticatorEnabled");
            packet.ReadBit("ScriptsDisallowedForBeta");
            packet.ReadBit("WarGamesEnabled");
            var hasRaceClassExpansionLevels = packet.ReadBit("RaceClassExpansionLevels");
            packet.ReadBit("IsPlayerContentTrackingEnabled");
            packet.ReadBit("IsSellAllJunkEnabled");

            packet.ReadBit("GroupFinderEnabled");
            packet.ReadBit("PremadeGroupEnabled");
            packet.ReadBit("LFDEnabled");
            packet.ReadBit("LFREnabled");
            packet.ReadBit("PetHappinessEnabled");
            packet.ReadBit("GuildEventsEditsEnabled");
            packet.ReadBit("GuildTradeSkillsEnabled");
            var unknown1027StrLen = packet.ReadBits(7);
            packet.ReadBit("BNSendWhisperUseV2Services");
            packet.ReadBit("BNSendGameDataUseV2Services");

            packet.ReadBit("IsAccountCurrencyTransferEnabled");
            packet.ReadBit("NetEaseRelated");
            packet.ReadBit("LobbyMatchmakerQueueFromMainlineEnabled");
            packet.ReadBit("CanSendLobbyMatchmakerPartyCustomizations");
            packet.ReadBit("AddonProfilerEnabled");
            packet.ReadBit("Unused_11_1_7_1");
            packet.ReadBit("Unused_11_1_7_2");

            {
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
            }

            if (hasSessionAlert)
                ReadClientSessionAlertConfig(packet, "SessionAlert");

            if (hasRaceClassExpansionLevels)
            {
                var count = packet.ReadUInt32();

                for (var i = 0; i < count; ++i)
                    packet.ReadByte("RaceClassExpansionLevels", i);
            }

            packet.ReadWoWString("Unknown1027", unknown1027StrLen);

            ReadVoiceChatManagerSettings(packet, "VoiceChatManagerSettings");

            if (hasEuropaTicketSystemStatus)
            {
                packet.ResetBitReader();
                ReadCliEuropaTicketConfig(packet, "EuropaTicketSystemStatus");
            }
        }

        [Parser(Opcode.SMSG_FEATURE_SYSTEM_STATUS_GLUE_SCREEN)]
        public static void HandleFeatureSystemStatusGlueScreen(Packet packet)
        {
            if (ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
            {
                HandleFeatureSystemStatusGlueScreen70522(packet);
                return;
            }

            HandleFeatureSystemStatusGlueScreenModern(packet);
        }

        // 国服 3.80.2.70522（泰坦重铸）实测布局。
        //
        // 证据：本 dump 里该 opcode 共 3 个样本，**长度恒为 265 字节**，且逐字节对比只有
        // 7 个字节随内容浮动（偏移 19/20、35/36、99、101、102），其余 258 字节完全相同，
        // 说明它是固定模板包。下面每个偏移都用这 3 个样本的原始字节逐一核对过：
        //
        //   0..6   52 bit 头部（现代版本是 51 bit）。实测第 7 个字节是 0xF0，
        //          若只读 51 bit，剩下的 5 bit 是 1 0 0 0 0（不是 FlushBits 补的零），
        //          说明第 52 bit 是真实数据位；读满 52 bit 后位游标正好落在字节 7，
        //          与下面第一个 u32 的偏移吻合。
        //   7      u32 TokenPollTimeSeconds      = 10
        //   11     u32 KioskSessionMinutes       = 300000
        //   15     i64 TokenBalanceAmount        = 0
        //   23..50 8 个 i32，见下（值 1 / 60000 / 0 / 1221 / 300 / 30 / 0 / 0）
        //   51     i32 MaxCharactersPerRealm     = 50   ← 与客户端默认值 50 吻合
        //   55     u32 LiveRegionCopySourceRegionsCount = 0
        //   59     u32 GameRuleValuesCount       = 9    ← 与包尾正好 9 条 12 字节记录吻合
        //   63..105 11 个 i32（0,1,2,109,2,9,2,0,?,86400,-1）
        //   107    i16 MaxPlayerNameQueriesPerPacket     = 32
        //   109    i16 PlayerNameQueryTelemetryInterval = 32
        //   111    u32 PlayerNameQueryInterval  = 10   ← 与 10s 默认值吻合
        //   115    u32 DebugTimeEventCount      = 0
        //   119    i32 Unused1007               = 0
        //   123    i32 Hidden_70522_0           = 0
        //   127    i32 Hidden_70522_1           = 3331（0x0D03）
        //   131    i32 Hidden_70522_2           = 0
        //   135    i32 Hidden_70522_3           = 328192（0x00050200）
        //   139    i32 Hidden_70522_4           = 0
        //   143    i16 Hidden_70522_5           = 0
        //   145    9 × GameRuleValuePair(12B)  = { Rule(i32), Value(i32), ValueF(f32=0.0) }
        //          实测步进就是 12 字节：149 起 Rule=109/93/98/173/157/23/190/154/129，
        //          Value=1/1/1/1/1/1/0/0/1，ValueF 全为 0.0。
        //   253    i32 Hidden_70522_6           = 8
        //   257    i32 Hidden_70522_7           = 13
        //   261    结束 = 265  ✓ 精确吃到包尾
        //
        // 说明：服务端参考实现（TitanReforgeSource SystemPackets.h）里 GameRuleValuePair
        // 只有 { int32 Rule; int32 Value; } 8 字节，且字段顺序/数量与实测不符 —— 这份 dump
        // 来自官方国服服务端，其布局是这个客户端自己的变体，只能按实测字节落地。
        // 未能从字节反推出语义的字段一律命名为 Hidden_70522_n 并保留原始值，不做臆测命名。
        private static void HandleFeatureSystemStatusGlueScreen70522(Packet packet)
        {
            packet.ReadBit("BpayStoreEnabled");
            packet.ReadBit("BpayStoreAvailable");
            packet.ReadBit("BpayStoreDisabledByParentalControls");
            packet.ReadBit("CharUndeleteEnabled");
            packet.ReadBit("CommerceSystemEnabled");
            packet.ReadBit("Unk14");
            packet.ReadBit("WillKickFromWorld");
            packet.ReadBit("IsExpansionPreorderInStore");

            packet.ReadBit("KioskModeEnabled");
            packet.ReadBit("IsCompetitiveModeEnabled");
            packet.ReadBit("IsBoostEnabled");
            packet.ReadBit("TrialBoostEnabled");
            packet.ReadBit("TokenBalanceEnabled");
            packet.ReadBit("PaidCharacterTransfersBetweenBnetAccountsEnabled");
            packet.ReadBit("LiveRegionCharacterListEnabled");
            packet.ReadBit("LiveRegionCharacterCopyEnabled");

            packet.ReadBit("LiveRegionAccountCopyEnabled");
            packet.ReadBit("LiveRegionKeyBindingsCopyEnabled");
            packet.ReadBit("Unknown901CheckoutRelated");
            packet.ReadBit("SoftTargetEnabled");
            packet.ReadBit("IsEuropaTicketSystemStatusEnabled");
            packet.ReadBit("IsNameReservationEnabled");
            packet.ReadBit("IsLaunchETA");
            packet.ReadBit("TimerunningEnabled");

            packet.ReadBit("Unk");
            packet.ReadBit("Unk");
            packet.ReadBit("SoMNotificationEnabled");
            packet.ReadBit("Unk");
            packet.ReadBit("ScriptsDisallowedForBeta");
            packet.ReadBit("PlayerIdentityOptionsEnabled");
            packet.ReadBit("AccountSaveDataExportEnabled");
            packet.ReadBit("AccountLockedByExport");

            uint realmHiddenAlertLen = packet.ReadBits(11);

            packet.ReadBit("BNSendWhisperUseV2Services");
            packet.ReadBit("BNSendGameDataUseV2Services");
            packet.ReadBit("CharacterSelectListModeRealmless");
            packet.ReadBit("WowTokenLimitedMode");
            packet.ReadBit("NavBarEnabled");

            packet.ReadBit("Unused_11_1_7_1");
            packet.ReadBit("Unused_11_1_7_2");
            packet.ReadBit("PandarenLevelBoostAllowed");
            // 3.80.2 实测多出来的第 52 个状态位（三样本恒为 1）
            packet.ReadBit("Unk_70522_Bit52");

            packet.ResetBitReader();

            // 52 bit 之后位游标落在字节 7，以下偏移全部按 265 字节实测对齐
            packet.ReadUInt32("TokenPollTimeSeconds");
            packet.ReadUInt32("KioskSessionMinutes");
            packet.ReadInt64("TokenBalanceAmount");

            for (int i = 0; i < 8; i++)
                packet.ReadInt32("Unk_70522_A", i);

            packet.ReadInt32("MaxCharactersPerRealm");
            var liveRegionCharacterCopySourceRegionsCount = packet.ReadUInt32("LiveRegionCharacterCopySourceRegionsCount");
            var gameRuleValuesCount = packet.ReadUInt32("GameRuleValuesCount");

            for (int i = 0; i < 11; i++)
                packet.ReadInt32("Unk_70522_B", i);

            packet.ReadInt16("MaxPlayerNameQueriesPerPacket");
            packet.ReadInt16("PlayerNameQueryTelemetryInterval");
            packet.ReadUInt32("PlayerNameQueryInterval");
            var debugTimeEventCount = packet.ReadUInt32("DebugTimeEventCount");
            packet.ReadInt32("Unused1007");

            packet.ReadInt32("Hidden_70522_0");

            for (int i = 1; i <= 4; i++)
                packet.ReadInt32("Hidden_70522_Seq", i);

            packet.ReadInt16("Hidden_70522_5");

            if (realmHiddenAlertLen != 0)
                packet.ReadDynamicString("RealmHiddenAlert", realmHiddenAlertLen);

            for (int i = 0; i < liveRegionCharacterCopySourceRegionsCount; i++)
                packet.ReadUInt32("LiveRegionCharacterCopySourceRegion", i);

            for (var i = 0; i < gameRuleValuesCount; ++i)
                ReadGameRuleValuePair(packet, "GameRuleValues");

            for (var i = 0; i < debugTimeEventCount; ++i)
                ReadDebugTimeInfo(packet, "DebugTimeEvent", i);

            packet.ReadInt32("Hidden_70522_6");
            packet.ReadInt32("Hidden_70522_7");
        }

        public static void HandleFeatureSystemStatusGlueScreenModern(Packet packet)
        {
            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V5_5_1_63311))
                packet.ReadBit("BpayStoreEnabled");
            packet.ReadBit("BpayStoreAvailable");
            packet.ReadBit("BpayStoreDisabledByParentalControls");
            packet.ReadBit("CharUndeleteEnabled");
            packet.ReadBit("CommerceSystemEnabled");
            packet.ReadBit("Unk14");
            packet.ReadBit("WillKickFromWorld");
            packet.ReadBit("IsExpansionPreorderInStore");

            packet.ReadBit("KioskModeEnabled");
            packet.ReadBit("IsCompetitiveModeEnabled");
            packet.ReadBit("IsBoostEnabled");
            packet.ReadBit("TrialBoostEnabled");
            packet.ReadBit("TokenBalanceEnabled");
            packet.ReadBit("PaidCharacterTransfersBetweenBnetAccountsEnabled");
            packet.ReadBit("LiveRegionCharacterListEnabled");
            packet.ReadBit("LiveRegionCharacterCopyEnabled");

            packet.ReadBit("LiveRegionAccountCopyEnabled");
            packet.ReadBit("LiveRegionKeyBindingsCopyEnabled");
            packet.ReadBit("Unknown901CheckoutRelated");
            packet.ReadBit("SoftTargetEnabled");
            var europaTicket = packet.ReadBit("IsEuropaTicketSystemStatusEnabled");
            packet.ReadBit("IsNameReservationEnabled");
            bool launchETA = packet.ReadBit("IsLaunchETA");
            packet.ReadBit("TimerunningEnabled");

            packet.ReadBit("Unk");
            packet.ReadBit("Unk");
            packet.ReadBit("SoMNotificationEnabled");
            packet.ReadBit("Unk");
            packet.ReadBit("ScriptsDisallowedForBeta");
            packet.ReadBit("PlayerIdentityOptionsEnabled");
            packet.ReadBit("AccountSaveDataExportEnabled");
            packet.ReadBit("AccountLockedByExport");

            uint realmHiddenAlertLen = packet.ReadBits(11);
            packet.ReadBit("BNSendWhisperUseV2Services");
            packet.ReadBit("BNSendGameDataUseV2Services");
            packet.ReadBit("CharacterSelectListModeRealmless");
            packet.ReadBit("WowTokenLimitedMode");
            packet.ReadBit("NavBarEnabled");

            packet.ReadBit("Unused_11_1_7_1");
            packet.ReadBit("Unused_11_1_7_2");
            packet.ReadBit("PandarenLevelBoostAllowed");

            packet.ResetBitReader();

            if (europaTicket)
                ReadCliEuropaTicketConfig(packet, "EuropaTicketSystemStatus");

            packet.ReadUInt32("TokenPollTimeSeconds");
            packet.ReadUInt32("KioskSessionMinutes");
            packet.ReadInt64("TokenBalanceAmount");
            packet.ReadInt32("MaxCharactersPerRealm");
            var liveRegionCharacterCopySourceRegionsCount = packet.ReadUInt32("LiveRegionCharacterCopySourceRegionsCount");
            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V5_5_1_63311))
                packet.ReadUInt32("BpayStoreProductDeliveryDelay");
            packet.ReadInt32("ActiveCharacterUpgradeBoostType");
            packet.ReadInt32("ActiveClassTrialBoostType");
            packet.ReadInt32("MinimumExpansionLevel");
            packet.ReadInt32("MaximumExpansionLevel");
            packet.ReadInt32("ActiveSeason");
            var gameRuleValuesCount = packet.ReadUInt32("GameRuleValuesCount");
            packet.ReadInt32("ActiveTimerunningSeasonID");
            packet.ReadInt32("RemainingTimerunningSeasonSeconds");
            packet.ReadInt16("MaxPlayerNameQueriesPerPacket");
            packet.ReadInt16("PlayerNameQueryTelemetryInterval");
            packet.ReadInt32("PlayerNameQueryInterval");
            var debugTimeEventsCount = packet.ReadInt32("DebugTimeEventCount");
            packet.ReadInt32("Unused1007");
            packet.ReadInt32("EventRealmQueues");

            if (launchETA)
                packet.ReadPackedTime("LaunchETA");

            packet.ReadDynamicString("RealmHiddenAlert", realmHiddenAlertLen);

            for (int i = 0; i < liveRegionCharacterCopySourceRegionsCount; i++)
                packet.ReadUInt32("LiveRegionCharacterCopySourceRegion", i);

            for (var i = 0; i < gameRuleValuesCount; ++i)
                ReadGameRuleValuePair(packet, "GameRuleValues");

            for (var i = 0; i < debugTimeEventsCount; ++i)
                ReadDebugTimeInfo(packet, "DebugTimeEvent", i);
        }

        [Parser(Opcode.SMSG_CUSTOM_LOAD_SCREEN)]
        public static void HandleCustomLoadScreen(Packet packet)
        {
            packet.ReadUInt32("TeleportSpellID");
            packet.ReadUInt32("LoadingScreenID");
            // 国服 5.5.4.70579 / 3.80.2.70522：尾部多 21 字节
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_START_ELAPSED_TIMER)]
        public static void HandleStartElapsedTimer(Packet packet)
        {
            ReadElaspedTimer(packet);
        }

        [Parser(Opcode.SMSG_STOP_ELAPSED_TIMER)]
        public static void HandleStopElapsedTimer(Packet packet)
        {
            packet.ReadInt32("TimerID");
            packet.ReadBit("KeepTimer");
        }

        [Parser(Opcode.SMSG_START_ELAPSED_TIMERS)]
        public static void HandleStartElapsedTimers(Packet packet)
        {
            var int3 = packet.ReadInt32("ElaspedTimerCounts");
            for (int i = 0; i < int3; i++)
                ReadElaspedTimer(packet, i);
        }

        [Parser(Opcode.SMSG_DISPLAY_TOAST)]
        public static void HandleDisplayToast(Packet packet)
        {
            // 3.80.2 泰坦重铸实测（65 个样本，只有 69 / 60 两种长度，34 / 31 个）：
            //   guid1(packedGuid) → Type(u8，恒 0xFF) → Quantity(u64)
            //   → DisplayToastMethod(u32，恒 1) → QuestID(u32)
            //   → 17 或 19 字节 0 → [69 版另有 guid2(packedGuid 11 字节)]
            //   → u8 0x0C → u8(0x0C/0x05) → u8 → u8 0x03 → 12 字节 0
            // 判据：69 = 9+1+8+4+4+17+11+4+... ；60 = 9+1+8+4+4+19+4+... 全部字节对得上。
            packet.ReadPackedGuid128("ToastGUID");
            packet.ReadByte("Type");
            packet.ReadUInt64("Quantity");
            packet.ReadUInt32("DisplayToastMethod");
            packet.ReadUInt32("QuestID");

            // 固定尾 15 字节：u8 0x0C + u8(A) + u8(B) + u8 0x03 + 11 字节 0
            // 剩余 = 17 字节零 + [可选 guid2(11 字节)] + 15 字节尾   （69 版）
            //      = 19 字节零 + 15 字节尾                          （60 版）
            var remain = packet.Length - packet.Position - 15;
            if (remain == 17 + 11)
            {
                for (var i = 0; i < 17; ++i)
                    packet.ReadByte("ZeroPad", i);
                packet.ReadPackedGuid128("SecondaryGUID");
            }
            else
            {
                for (var i = 0; i < remain; ++i)
                    packet.ReadByte("ZeroPad", i);
            }

            packet.ReadByte("Tail0C");
            packet.ReadByte("TailA");
            packet.ReadByte("TailB");
            packet.ReadByte("Tail03");

            for (var i = 0; i < 11; ++i)
                packet.ReadByte("TailZero", i);
        }

        [Parser(Opcode.SMSG_RANDOM_ROLL)]
        public static void HandleRandomRollResult(Packet packet)
        {
            packet.ReadPackedGuid128("Roller");
            packet.ReadPackedGuid128("RollerWowAccount");
            packet.ReadInt32("Min");
            packet.ReadInt32("Max");
            packet.ReadInt32("Result");
        }

        [Parser(Opcode.SMSG_UPDATE_EXPANSION_LEVEL)]
        public static void HandleUpdateExpansionLevel(Packet packet)
        {
            var hasActiveExpansionLevel = packet.ReadBit();
            var hasAccountExpansionLevel = packet.ReadBit();
            var hasUpgradingFromExpansionTrial = packet.ReadBit();

            if (hasUpgradingFromExpansionTrial)
                packet.ReadBit("UpgradingFromExpansionTrial");

            var availableClasses = packet.ReadInt32("AvailableClasses");

            if (hasActiveExpansionLevel)
                packet.ReadByteE<ClientType>("ActiveExpansionLevel");

            if (hasAccountExpansionLevel)
                packet.ReadByteE<ClientType>("AccountExpansionLevel");

            for (var i = 0; i < availableClasses; i++)
            {
                packet.ReadByteE<Race>("RaceID", "AvailableClasses", i);
                var classesForRace = packet.ReadUInt32();
                for (var j = 0u; j < classesForRace; ++j)
                {
                    packet.ReadByteE<Class>("ClassID", "AvailableClasses", i, "Classes", j);
                    packet.ReadByteE<ClientType>("ActiveExpansionLevel", "AvailableClasses", i, "Classes", j);
                    packet.ReadByteE<ClientType>("AccountExpansionLevel", "AvailableClasses", i, "Classes", j);
                    packet.ReadByte("MinActiveExpansionLevel", "AvailableClasses", i, "Classes", j);
                }
            }
        }

        [Parser(Opcode.SMSG_DISPLAY_PROMOTION)]
        public static void HandleDisplayPromotion(Packet packet)
        {
            packet.ReadUInt32("PromotionID");
        }

        [Parser(Opcode.SMSG_SPECIAL_MOUNT_ANIM)]
        public static void HandleSpecialMountAnim(Packet packet)
        {
            packet.ReadPackedGuid128("UnitGUID");
            var spellVisualKitIdCount = packet.ReadUInt32("SpellVisualKitIdCount");
            packet.ReadInt32("SequenceVariation");

            for (var i = 0; i < spellVisualKitIdCount; i++)
                packet.ReadUInt32("SpellVisualKitID", i);
        }

        [Parser(Opcode.SMSG_WHO_IS)]
        public static void HandleWhoIsResponse(Packet packet)
        {
            var accNameLen = packet.ReadBits(11);
            packet.ReadWoWString("AccountName", accNameLen);
        }

        [Parser(Opcode.SMSG_WEATHER)]
        public static void HandleWeatherStatus(Packet packet)
        {
            WeatherState state = packet.ReadInt32E<WeatherState>("State");
            float grade = 0f;
            Bit unk = default;
            // 国服 5.5.4.70579 / 3.80.2.70522：Intensity/Abrupt 可能不存在
            if (packet.Length - packet.Position >= 4)
            {
                grade = packet.ReadSingle("Intensity");
                unk = packet.ReadBit("Abrupt"); // Type
            }
            // 国服尾部可能有额外字节
            var weatherRemaining = packet.Length - packet.Position;
            if (weatherRemaining >= 1)
                packet.ReadBytes("UnkTail", (int)weatherRemaining);

            Storage.WeatherUpdates.Add(new WeatherUpdate
            {
                MapId = CoreParsers.MovementHandler.CurrentMapId,
                ZoneId = 0, // fixme
                State = state,
                Grade = grade,
                Unk = unk
            }, packet.TimeSpan);
        }

        [Parser(Opcode.SMSG_START_LIGHTNING_STORM)]
        [Parser(Opcode.SMSG_END_LIGHTNING_STORM)]
        public static void HandleLightningStorm(Packet packet)
        {
            packet.ReadUInt32("LightningStormId");
        }

        [Parser(Opcode.SMSG_OVERRIDE_LIGHT)]
        public static void HandleOverrideLight(Packet packet)
        {
            packet.ReadUInt32("AreaLightID");
            packet.ReadUInt32("OverrideLightID");
            packet.ReadUInt32("TransitionMilliseconds");
        }

        [Parser(Opcode.SMSG_ENABLE_BARBER_SHOP)]
        public static void HandleEnableBarberShop(Packet packet)
        {
            packet.ReadUInt32("CustomizationFeatureMask");
        }

        [Parser(Opcode.SMSG_CONFIRM_BARBERS_CHOICE)]
        public static void HandleConfirmBarbersChoice(Packet packet)
        {
            packet.ReadUInt32("Cost");
        }

        [Parser(Opcode.SMSG_BARBER_SHOP_RESULT)]
        public static void HandleBarberShopResult(Packet packet)
        {
            packet.ReadInt32E<BarberShopResult>("Result");
            packet.ReadBit("IgnoreChair");
        }

        [Parser(Opcode.SMSG_RECRUIT_A_FRIEND_FAILURE)]
        public static void HandleRaFFailure(Packet packet)
        {
            packet.ReadInt32("Reason");
            packet.ResetBitReader();
            var len = packet.ReadBits(6);
            packet.ReadWoWString("Str", len);
        }

        [Parser(Opcode.SMSG_TRIGGER_MOVIE)]
        [Parser(Opcode.SMSG_TRIGGER_CINEMATIC)]
        public static void HandleTriggerMovie(Packet packet)
        {
            packet.ReadInt32("CinematicID");
        }

        [Parser(Opcode.SMSG_DEATH_RELEASE_LOC)]
        public static void HandleDeathReleaseLoc(Packet packet)
        {
            packet.ReadInt32<MapId>("Map Id");
            packet.ReadVector3("Position");
        }

        [Parser(Opcode.SMSG_PROPOSE_LEVEL_GRANT)]
        public static void HandleGrantLevel(Packet packet)
        {
            packet.ReadPackedGuid128("GUID");
            // 国服 3.80.2 尾部有额外数据
            var remaining = packet.Length - packet.Position;
            if (remaining > 0)
                packet.ReadBytes("UnkData", (int)remaining);
        }

        [Parser(Opcode.SMSG_SET_VEHICLE_REC_ID)]
        public static void HandleSetVehicleRecID(Packet packet)
        {
            packet.ReadPackedGuid128("VehicleGUID");
            packet.ReadInt32("VehicleRecID");
        }

        [Parser(Opcode.SMSG_START_MIRROR_TIMER)]
        public static void HandleStartMirrorTimer(Packet packet)
        {
            packet.ReadByteE<MirrorTimerType>("Timer");
            packet.ReadUInt32("Value");
            packet.ReadUInt32("MaxValue");
            packet.ReadInt32("Scale");
            packet.ReadUInt32<SpellId>("SpellID");
            packet.ReadBit("Paused");
        }

        [Parser(Opcode.SMSG_PAUSE_MIRROR_TIMER)]
        public static void HandlePauseMirrorTimer(Packet packet)
        {
            packet.ReadByteE<MirrorTimerType>("Timer");
            packet.ReadBit("Paused");
        }

        [Parser(Opcode.SMSG_STOP_MIRROR_TIMER)]
        public static void HandleStopMirrorTimer(Packet packet)
        {
            packet.ReadByteE<MirrorTimerType>("Timer");
        }

        [Parser(Opcode.SMSG_SUMMON_REQUEST)]
        public static void HandleSummonRequest(Packet packet)
        {
            packet.ReadPackedGuid128("SummonerGUID");
            packet.ReadUInt32("SummonerVirtualRealmAddress");
            packet.ReadInt32<AreaId>("AreaID");
            packet.ReadByte("Reason");
            packet.ResetBitReader();
            packet.ReadBit("SkipStartingArea");
        }

        [Parser(Opcode.SMSG_REFER_A_FRIEND_EXPIRED)]
        public static void HandleReferAFriendExpired(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
        }

        [Parser(Opcode.SMSG_SET_AI_ANIM_KIT)]
        public static void SetAIAnimKitId(Packet packet)
        {
            var animKit = packet.Holder.SetAnimKit = new();
            var guid = packet.ReadPackedGuid128("Unit");
            var animKitID = packet.ReadUInt16("AnimKitID");

            if (guid.GetObjectType() == ObjectType.Unit)
                if (Storage.Objects.ContainsKey(guid))
                {
                    var timeSpan = Storage.Objects[guid].Item2 - packet.TimeSpan;
                    if (timeSpan != null && timeSpan.Value.Duration() <= TimeSpan.FromSeconds(1))
                        ((Unit)Storage.Objects[guid].Item1).AIAnimKit = animKitID;
                }

            animKit.Unit = guid;
            animKit.AnimKit = animKitID;
        }

        [Parser(Opcode.SMSG_PLAY_ONE_SHOT_ANIM_KIT)]
        public static void HandlePlayOneShotAnimKit(Packet packet)
        {
            var animKit = packet.Holder.OneShotAnimKit = new();
            animKit.Unit = packet.ReadPackedGuid128("Unit");
            animKit.AnimKit = packet.ReadUInt16("AnimKitID");
        }

        [Parser(Opcode.SMSG_SET_MOVEMENT_ANIM_KIT)]
        public static void HandleSetMovementAnimKit(Packet packet)
        {
            packet.ReadPackedGuid128("Unit");
            packet.ReadUInt16("AnimKitID");
        }

        [Parser(Opcode.SMSG_SET_MELEE_ANIM_KIT)]
        public static void SetMeleeAnimKitId(Packet packet)
        {
            var guid = packet.ReadPackedGuid128("Unit");
            var animKitID = packet.ReadUInt16("AnimKitID");

            if (guid.GetObjectType() == ObjectType.Unit)
                if (Storage.Objects.ContainsKey(guid))
                {
                    var timeSpan = Storage.Objects[guid].Item2 - packet.TimeSpan;
                    if (timeSpan != null && timeSpan.Value.Duration() <= TimeSpan.FromSeconds(1))
                        ((Unit)Storage.Objects[guid].Item1).MeleeAnimKit = animKitID;
                }
        }

        [Parser(Opcode.SMSG_SET_ANIM_TIER)]
        public static void HandleSetAnimTier(Packet packet)
        {
            packet.ReadPackedGuid128("Unit");
            packet.ReadBits("Tier", 3);
        }

        [Parser(Opcode.SMSG_DURABILITY_DAMAGE_DEATH)]
        public static void HandleDurabilityDamageDeath(Packet packet)
        {
            packet.ReadInt32("Percent");
        }

        [Parser(Opcode.SMSG_EXPLORATION_EXPERIENCE)]
        public static void HandleExplorationExperience(Packet packet)
        {
            packet.ReadUInt32<AreaId>("AreaID");
            packet.ReadUInt32("Experience");
        }

        [Parser(Opcode.SMSG_PRE_RESSURECT)]
        public static void HandlePreRessurect(Packet packet)
        {
            packet.ReadPackedGuid128("PlayerGUID");
            // 国服 3.80.2 尾部可能有额外数据
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_PLAY_SOUND)]
        public static void HandlePlaySound(Packet packet)
        {
            PacketPlaySound packetPlaySound = packet.Holder.PlaySound = new PacketPlaySound();
            var sound = packetPlaySound.Sound = (uint)packet.ReadInt32<SoundId>("SoundKitID");
            packetPlaySound.Source = packet.ReadPackedGuid128("SourceObjectGUID").ToUniversalGuid();
            packetPlaySound.BroadcastTextId = (uint)packet.ReadInt32("BroadcastTextID");

            Storage.Sounds.Add(sound, packet.TimeSpan);
        }

        [Parser(Opcode.SMSG_PLAY_MUSIC)]
        public static void HandlePlayMusic(Packet packet)
        {
            PacketPlayMusic packetMusic = packet.Holder.PlayMusic = new PacketPlayMusic();
            uint sound = packetMusic.Music = packet.ReadUInt32<SoundId>("SoundKitID");

            Storage.Sounds.Add(sound, packet.TimeSpan);
        }

        [Parser(Opcode.SMSG_PLAY_OBJECT_SOUND)]
        public static void HandlePlayObjectSound(Packet packet)
        {
            PacketPlayObjectSound packetSound = packet.Holder.PlayObjectSound = new PacketPlayObjectSound();
            uint sound = packetSound.Sound = packet.ReadUInt32<SoundId>("SoundId");
            packetSound.Source = packet.ReadPackedGuid128("SourceObjectGUID");
            packetSound.Target = packet.ReadPackedGuid128("TargetObjectGUID");
            packet.ReadVector3("Position");
            packet.ReadInt32("BroadcastTextID");

            Storage.Sounds.Add(sound, packet.TimeSpan);
        }

        [Parser(Opcode.SMSG_PLAY_SPEAKERBOT_SOUND)]
        public static void HandlePlaySpeakerbotSound(Packet packet)
        {
            packet.ReadPackedGuid128("SourceObjectGUID");
            packet.ReadUInt32("SoundId");
            // 国服 5.5.4.70579 / 3.80.2.70522：尾部有大量附加数据
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_STOP_SPEAKERBOT_SOUND)]
        public static void HandleStopSpeakerbotSound(Packet packet)
        {
            packet.ReadPackedGuid128("SourceObjectGUID");
        }

        [Parser(Opcode.SMSG_XP_GAIN_ENABLED)]
        public static void HandleXpGainEnabled(Packet packet)
        {
            packet.ReadBit("Enabled");
        }

        [Parser(Opcode.SMSG_TUTORIAL_FLAGS)]
        public static void HandleTutorialFlags(Packet packet)
        {
            for (var i = 0; i < 32; i++)
                packet.ReadByte("TutorialData", i);
        }

        [Parser(Opcode.SMSG_DISPLAY_WORLD_TEXT)]
        public static void HandleDisplayWorldText(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            packet.ReadInt32("Arg1");
            packet.ReadInt32("Arg2");
            var length = packet.ReadBits("TextLength", 12);
            packet.ReadWoWString("Text", length);
        }

        [Parser(Opcode.SMSG_ALLIED_RACE_DETAILS)]
        public static void HandleAlliedRaceDetails(Packet packet)
        {
            packet.ReadPackedGuid128("GUID");
            packet.ReadByteE<Race>("RaceID");
        }

        [Parser(Opcode.SMSG_SPLASH_SCREEN_SHOW_LATEST)]
        public static void HandleSplashScreenShowLastest(Packet packet)
        {
            packet.ReadInt32("SplashScreenID");
        }

        [Parser(Opcode.SMSG_SOCIAL_CONTRACT_REQUEST_RESPONSE)]
        public static void HandleSocialContractRequestResponse(Packet packet)
        {
            packet.ReadBit("ShowSocialContract");
        }

        [Parser(Opcode.CMSG_SET_PREFERRED_CEMETERY)]
        public static void HandleSetPreferedCemetery(Packet packet)
        {
            packet.ReadUInt32("CemeteryID");
        }

        [Parser(Opcode.CMSG_VIOLENCE_LEVEL)]
        public static void HandleSetViolenceLevel(Packet packet)
        {
            packet.ReadByte("Level");
        }

        [Parser(Opcode.CMSG_QUERY_COUNTDOWN_TIMER)]
        public static void HandleQueryCountdownTimer(Packet packet)
        {
            packet.ReadInt32("TimerType");
        }

        [Parser(Opcode.CMSG_REQUEST_VEHICLE_SWITCH_SEAT)]
        public static void HandleRequestVehicleSwitchSeat(Packet packet)
        {
            packet.ReadPackedGuid128("Vehicle");
            packet.ReadByte("SeatIndex");
        }

        [Parser(Opcode.CMSG_RIDE_VEHICLE_INTERACT)]
        public static void HandleRideVehicleInteract(Packet packet)
        {
            packet.ReadPackedGuid128("Vehicle");
        }

        [Parser(Opcode.CMSG_EJECT_PASSENGER)]
        public static void HandleEjectPassenger(Packet packet)
        {
            packet.ReadPackedGuid128("Passenger");
        }

        [Parser(Opcode.CMSG_MOUNT_SPECIAL_ANIM)]
        public static void HandleMountSpecialAnim(Packet packet)
        {
            var count = packet.ReadUInt32();
            packet.ReadInt32("SequenceVariation");

            for (var i = 0; i < count; ++i)
                packet.ReadInt32("SpellVisualKitID", i);
        }

        [Parser(Opcode.CMSG_FAR_SIGHT)]
        public static void HandleFarSight(Packet packet)
        {
            packet.ReadBit("Apply");
        }

        [Parser(Opcode.CMSG_LOW_LEVEL_RAID2)]
        [Parser(Opcode.CMSG_LOW_LEVEL_RAID1)]
        public static void HandleLowLevelRaidPackets(Packet packet)
        {
            packet.ReadBool("Allow");
        }

        [Parser(Opcode.CMSG_OVERRIDE_SCREEN_FLASH)]
        public static void HandleOverrideScreenFlash(Packet packet)
        {
            packet.ReadBit("CVar overrideScreenFlash");
        }

        [Parser(Opcode.CMSG_REPOP_REQUEST)]
        public static void HandleRepopRequest(Packet packet)
        {
            packet.ReadBool("Accept");
        }

        [Parser(Opcode.CMSG_SET_SELECTION)]
        public static void HandleSetSelection(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
        }

        [HasSniffData]
        [Parser(Opcode.CMSG_LOADING_SCREEN_NOTIFY)]
        public static void HandleClientEnterWorld(Packet packet)
        {
            var mapId = packet.ReadInt32<MapId>("MapID");
            packet.ReadBit("Showing");

            packet.AddSniffData(StoreNameType.Map, mapId, "LOAD_SCREEN");
        }

        [Parser(Opcode.CMSG_COLLECTION_ITEM_SET_FAVORITE)]
        public static void HandleCollectionItemSetFavorite(Packet packet)
        {
            packet.ReadInt32E<CollectionType>("CollectionType");
            packet.ReadUInt32("ID");
            packet.ResetBitReader();
            packet.ReadBit("IsFavorite");
        }

        [Parser(Opcode.CMSG_RANDOM_ROLL)]
        public static void HandleRandomRoll(Packet packet)
        {
            var hasPartyIndex = packet.ReadBit("HasPartyIndex");
            packet.ReadInt32("Min");
            packet.ReadInt32("Max");

            if (hasPartyIndex)
                packet.ReadByte("PartyIndex");
        }

        [Parser(Opcode.CMSG_WHO_IS)]
        public static void HandleWhoIsRequest(Packet packet)
        {
            var len = packet.ReadBits(6);
            packet.ReadWoWString("CharName", len);
        }

        [Parser(Opcode.CMSG_WHO)]
        public static void HandleWhoRequest(Packet packet)
        {
            var areaCount = packet.ReadBits(4);
            packet.ReadBit("IsFromAddon");

            packet.ReadInt32("MinLevel");
            packet.ReadInt32("MaxLevel");
            packet.ReadInt64("RaceFilter");
            packet.ReadInt32("ClassFilter");

            packet.ResetBitReader();

            var nameLen = packet.ReadBits(6);
            var virtualRealmNameLen = packet.ReadBits(9);
            var guildLen = packet.ReadBits(7);
            var guildVirtualRealmNameLen = packet.ReadBits(9);
            var wordCount = packet.ReadBits(3);

            packet.ReadBit("ShowEnemies");
            packet.ReadBit("ShowArenaPlayers");
            packet.ReadBit("ExactName");
            var hasServerInfo = packet.ReadBit("HasServerInfo");
            packet.ResetBitReader();

            for (var i = 0; i < wordCount; ++i)
            {
                var bits0 = packet.ReadBits(7);
                packet.ReadWoWString("Word", bits0, i);
                packet.ResetBitReader();
            }

            packet.ReadWoWString("Name", nameLen);
            packet.ReadWoWString("VirtualRealmName", virtualRealmNameLen);
            packet.ReadWoWString("Guild", guildLen);
            packet.ReadWoWString("GuildVirtualRealmName", guildVirtualRealmNameLen);

            // WhoRequestServerInfo
            if (hasServerInfo)
            {
                packet.ReadByte("FactionGroup");
                packet.ReadInt32("Locale");
                packet.ReadUInt32("RequesterVirtualRealmAddress");
            }

            packet.ReadUInt32("RequestID");
            packet.ReadByteE<WhoRequestOrigin>("Origin");

            for (var i = 0; i < areaCount; ++i)
                packet.ReadUInt32<AreaId>("Area", i);
        }

        [Parser(Opcode.CMSG_RESURRECT_RESPONSE)]
        public static void HandleResurrectResponse(Packet packet)
        {
            packet.ReadPackedGuid128("Resurrecter");
            packet.ReadUInt32("Response");
        }

        [Parser(Opcode.CMSG_TUTORIAL)]
        public static void HandleTutorial(Packet packet)
        {
            var action = packet.ReadBitsE<TutorialAction>("TutorialAction", 2);

            if (action == TutorialAction.Update)
                packet.ReadInt32E<Tutorial>("TutorialBit");
        }

        [Parser(Opcode.CMSG_PING)]
        public static void HandleClientPing(Packet packet)
        {
            packet.ReadInt32("Serial");
            packet.ReadInt32("Latency");
        }

        [Parser(Opcode.CMSG_QUERY_PLAYER_NAME_BY_COMMUNITY_ID)]
        public static void HandleQueryPlayerNameByCommunityID(Packet packet)
        {
            packet.ReadPackedGuid128("BNetAccountGUID");
            packet.ReadUInt64("CommunityDbID");
        }

        [Parser(Opcode.SMSG_CLEAR_RESURRECT)]
        [Parser(Opcode.SMSG_CLEAR_BOSS_EMOTES)]
        [Parser(Opcode.SMSG_FISH_NOT_HOOKED)]
        [Parser(Opcode.SMSG_FISH_ESCAPED)]
        [Parser(Opcode.SMSG_INVALID_PROMOTION_CODE)]
        [Parser(Opcode.CMSG_REQUEST_CEMETERY_LIST)]
        [Parser(Opcode.CMSG_USED_FOLLOW)]
        [Parser(Opcode.CMSG_GAME_EVENT_DEBUG_ENABLE)]
        [Parser(Opcode.CMSG_GAME_EVENT_DEBUG_DISABLE)]
        [Parser(Opcode.CMSG_REQUEST_VEHICLE_EXIT)]
        [Parser(Opcode.CMSG_REQUEST_VEHICLE_PREV_SEAT)]
        [Parser(Opcode.CMSG_REQUEST_VEHICLE_NEXT_SEAT)]
        [Parser(Opcode.CMSG_REQUEST_AREA_POI_UPDATE)]
        [Parser(Opcode.CMSG_REPORT_SERVER_LAG)]
        [Parser(Opcode.CMSG_SEAMLESS_TRANSFER_COMPLETE)]
        [Parser(Opcode.CMSG_QUERY_TIME)]
        [Parser(Opcode.CMSG_COMPLETE_MOVIE)]
        [Parser(Opcode.CMSG_CLIENT_PORT_GRAVEYARD)]
        [Parser(Opcode.CMSG_OPENING_CINEMATIC)]
        [Parser(Opcode.CMSG_NEXT_CINEMATIC_CAMERA)]
        [Parser(Opcode.CMSG_COMPLETE_CINEMATIC)]
        [Parser(Opcode.CMSG_SERVER_TIME_OFFSET_REQUEST)]
        [Parser(Opcode.CMSG_SOCIAL_CONTRACT_REQUEST)]
        [Parser(Opcode.CMSG_ACCEPT_SOCIAL_CONTRACT)]
        [Parser(Opcode.CMSG_ENABLE_NAGLE)]
        public static void HandleMiscZero(Packet packet)
        {
            // 国服 3.80.2：此包可能有额外数据
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkData", (int)remaining);
        }
    }
}
