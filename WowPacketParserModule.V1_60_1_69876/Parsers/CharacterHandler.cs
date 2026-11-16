using System;
using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class CharacterHandler
    {
        // SMSG_ENUM_CHARACTERS_RESULT (0x470018) 3232 字节实证布局（Python 全程模拟精确闭合，0 剩余字节）：
        //   头部 [10 bits: Success / Realmless / IsDeletedCharacters / IsNewPlayerRestrictionSkipped /
        //                 IsNewPlayerRestricted / IsNewPlayer / IsTrialAccountRestricted /
        //                 IsAccountLapsedPlayer / HasDisabledClassesMask / ForceCharacterListSort]
        //        [u32 CharactersCount][u32 RegionwideCharactersCount][i32 MaxCharacterLevel]
        //        [u32 RaceUnlockCount][u32 UnlockedConditionalAppearanceCount]
        //        [u32 RaceLimitDisablesCount][u32 WarbandGroupsCount]
        //        若 HasDisabledClassesMask: [u32 DisabledClassesMask]
        //   Characters[N]: Basic + RestrictionsAndMails（样本恒 0 条，布局兜底 V11，未实证）
        //   RegionwideCharacters[N]: Basic + Regionwide 尾 23B
        //     Basic（与 V11 差异用 ★ 标注）：
        //       [PackedGuid128 Guid][u32 VirtualRealmAddress][u16 ListPosition]
        //       [u8 Race][u8 Sex][u8 Class][i16 SpecID][u32 CustomizationCount][u8 Level]
        //       [i32 Map][i32 Zone][3×f32 PreloadPos][u64 GuildClubMemberID][PackedGuid128 GuildGUID]
        //       [4×u32 Flags][u8 CantLoginReason][3×u32 Pet]
        //       [19×23B VisualItem] ★ V12-1200 式字节序（V11 非 Retail 分支用旧 25B 序会整体错位）：
        //         [i32 ItemID][i32 TransmogItemID][u8 Subclass][u8 InvType][u32 DisplayID]
        //         [u32 DisplayEnchantID][i32 SecondaryItemModifiedAppearanceID][u8 SheatheCategory]
        //       [i32 SaveVersion][u64 CreateTime][u64 LastPlayedTime][i32 LastLoginVersion]
        //       [5×i32 PersonalTabard（实测全 -1）][2×i32 ProfessionIDs][i32 TimerunningSeasonID]
        //       [u32 OverrideSelectScreenFileDataID][u32 RealmQueue]
        //       ★ [u32 Unknown1601_1]（V11/V12 均无此字段，4 条 entry 实测恒为 2）
        //       [CustomizationCount×(u32 ChrCustomizationOptionID, u32 ChrCustomizationChoiceID)]
        //       [bits: Name1Len:6 + Name2Len:6 + FirstLogin + RealmInfoFound + IsRealmOffline]（15bit→2B）
        //       ★ 名字两段拼接：Name = ReadWoWString(Name1Len) + ReadWoWString(Name2Len)
        //         （与 SMSG_QUERY_PLAYER_NAMES_RESPONSE 的 Name1+Name2 先例一致）
        //         实测 4 角色：JingLee(4+3) / LeoShan(3+4) / FigerHands(5+5) / MaksimWolfgang(6+8)，
        //         flags 恒 010（FirstLogin=0, RealmInfoFound=1, IsRealmOffline=0）
        //     Regionwide 尾 23B: [u64 Money][f32 AvgEquippedItemLevel][f32 MythicPlusScore]
        //       [i32 PvpRating][i8 PvpRatingBracket][i16 PvpRatingAssociatedSpecID]
        //   RaceUnlockData[RaceUnlockCount]（V12 3-bit 版，实测 10 条 RaceID=95,96,1..8）：
        //     [i8 RaceID][u32 ClassCount]
        //     ClassCount×([i8 ClassID][u32 AchievementID] + ResetBitReader + 3bits:
        //       HasExpansion / HasUnlockedAchievement / HasEntitlement)
        //     ResetBitReader + 7bits (HasExpansion / HasUnlockedAchievement /
        //       HasHeritageArmorUnlockAchievement / HasEntitlement / HideRaceOnClient /
        //       FactionBalanceDisabled / DoesNotHaveAvailableClasses)
        //   尾部 3 循环（UnlockedConditionalAppearances / RaceLimitDisableInfo / WarbandGroups，
        //   样本计数全 0，布局兜底 V8/V11，未实证）。
        // 实测 dump：头部 0x22 + 4 条 Regionwide entry（至 0xb14）+ 10 条 RaceUnlockData 精确闭合 3232B。

        // 23B VisualItem（V12-1200 式字节序）
        private static void ReadForeverVisualItemInfo(Packet packet, params object[] idx)
        {
            packet.ReadInt32("ItemID", idx);
            packet.ReadInt32("TransmogrifiedItemID", idx);
            packet.ReadByte("Subclass", idx);
            packet.ReadByteE<InventoryType>("InvType", idx);
            packet.ReadUInt32("DisplayID", idx);
            packet.ReadUInt32("DisplayEnchantID", idx);
            packet.ReadInt32("SecondaryItemModifiedAppearanceID", idx);
            packet.ReadByte("SheatheCategory", idx);
        }

        // Regionwide entry 的 Basic 段（含 ★ Forever 特有 u32 与两段名）
        private static void ReadForeverBasicCharacterListEntry(Packet packet, params object[] idx)
        {
            var playerGuid = packet.ReadPackedGuid128("Guid", idx);
            packet.ReadUInt32("VirtualRealmAddress", idx);
            packet.ReadUInt16("ListPosition", idx);

            var race = packet.ReadByteE<Race>("RaceID", idx);
            packet.ReadByteE<Gender>("SexID", idx);
            var @class = packet.ReadByteE<Class>("ClassID", idx);
            packet.ReadInt16("SpecID", idx);
            var customizationCount = packet.ReadUInt32("CustomizationCount", idx);
            var level = packet.ReadByte("ExperienceLevel", idx);
            var mapId = packet.ReadInt32<MapId>("MapID", idx);
            var zone = packet.ReadInt32<ZoneId>("ZoneID", idx);
            var pos = packet.ReadVector3("PreloadPos", idx);
            packet.ReadUInt64("GuildClubMemberID", idx);
            packet.ReadPackedGuid128("GuildGUID", idx);
            packet.ReadUInt32("Flags", idx);
            packet.ReadUInt32("Flags2", idx);
            packet.ReadUInt32("Flags3", idx);
            packet.ReadUInt32("Flags4", idx);
            packet.ReadByte("CantLoginReason", idx);
            packet.ReadUInt32("PetCreatureDisplayID", idx);
            packet.ReadUInt32("PetExperienceLevel", idx);
            packet.ReadUInt32("PetCreatureFamilyID", idx);

            for (var j = 0u; j < 19; ++j)
                ReadForeverVisualItemInfo(packet, idx, "VisualItems", j);

            packet.ReadInt32("SaveVersion", idx);
            packet.ReadTime64("CreateTime", idx);
            packet.ReadTime64("LastPlayedTime", idx);
            packet.ReadInt32("LastLoginVersion", idx);

            packet.ReadInt32("EmblemStyle", idx, "PersonalTabard");
            packet.ReadInt32("EmblemColor", idx, "PersonalTabard");
            packet.ReadInt32("BorderStyle", idx, "PersonalTabard");
            packet.ReadInt32("BorderColor", idx, "PersonalTabard");
            packet.ReadInt32("BackgroundColor", idx, "PersonalTabard");

            for (var j = 0u; j < 2; ++j)
                packet.ReadInt32("ProfessionIDs", idx, j);

            packet.ReadInt32("TimerunningSeasonID", idx);
            packet.ReadUInt32("OverrideSelectScreenFileDataID", idx);
            packet.ReadUInt32("RealmQueue", idx);

            // ★ Forever 特有：V11/V12 布局均无此字段，4 条 entry 实测恒为 2
            packet.ReadUInt32("Unknown1601_1", idx);

            for (var j = 0u; j < customizationCount; ++j)
            {
                packet.ReadUInt32("ChrCustomizationOptionID", idx, "Customizations", j);
                packet.ReadUInt32("ChrCustomizationChoiceID", idx, "Customizations", j);
            }

            packet.ResetBitReader();

            // ★ 两段名：[Name1Len:6][Name2Len:6][3 flags] = 15bit（占 2 字节），名字 = Name1 + Name2
            var name1Length = packet.ReadBits("Name1Length", 6, idx);
            var name2Length = packet.ReadBits("Name2Length", 6, idx);
            var firstLogin = packet.ReadBit("FirstLogin", idx);
            packet.ReadBit("RealmInfoFound", idx);
            packet.ReadBit("IsRealmOffline", idx);

            var name1 = packet.ReadWoWString("Name1", name1Length, idx);
            var name2 = packet.ReadWoWString("Name2", name2Length, idx);
            var name = name1 + name2;

            if (firstLogin)
            {
                var startPos = new PlayerCreateInfo { Race = race, Class = @class, Map = (uint)mapId, Zone = (uint)zone, Position = pos, Orientation = 0 };
                Storage.StartPositions.Add(startPos, packet.TimeSpan);
            }

            var playerInfo = new Player { Race = race, Class = @class, Name = name, FirstLogin = firstLogin, Level = level, Type = ObjectType.Player };
            if (Storage.Objects.ContainsKey(playerGuid))
                Storage.Objects[playerGuid] = new Tuple<WoWObject, TimeSpan?>(playerInfo, packet.TimeSpan);
            else
                Storage.Objects.Add(playerGuid, playerInfo, packet.TimeSpan);
        }

        // Regionwide entry = Basic + 尾 23B
        private static void ReadForeverRegionwideCharacterListEntry(Packet packet, params object[] idx)
        {
            ReadForeverBasicCharacterListEntry(packet, idx);

            packet.ReadUInt64("Money", idx);
            packet.ReadSingle("AvgEquippedItemLevel", idx);
            packet.ReadSingle("CurrentSeasonMythicPlusOverallScore", idx);
            packet.ReadInt32("CurrentSeasonBestPvpRating", idx);
            packet.ReadSByte("PvpRatingBracket", idx);
            packet.ReadInt16("PvpRatingAssociatedSpecID", idx);
        }

        // RaceUnlockData（V12 3-bit 版）
        private static void ReadForeverRaceUnlockData(Packet packet, params object[] idx)
        {
            packet.ReadSByteE<Race>("RaceID", idx);

            var classCount = packet.ReadUInt32("ClassCount", idx);
            for (var j = 0u; j < classCount; ++j)
            {
                packet.ReadSByteE<Class>("ClassID", idx, "ClassUnlocks", j);
                packet.ReadUInt32("AchievementID", idx, "ClassUnlocks", j);

                packet.ResetBitReader();
                packet.ReadBit("HasExpansion", idx, "ClassUnlocks", j);
                packet.ReadBit("HasUnlockedAchievement", idx, "ClassUnlocks", j);
                packet.ReadBit("HasEntitlement", idx, "ClassUnlocks", j);
            }

            packet.ResetBitReader();
            packet.ReadBit("HasExpansion", idx);
            packet.ReadBit("HasUnlockedAchievement", idx);
            packet.ReadBit("HasHeritageArmorUnlockAchievement", idx);
            packet.ReadBit("HasEntitlement", idx);
            packet.ReadBit("HideRaceOnClient", idx);
            packet.ReadBit("FactionBalanceDisabled", idx);
            packet.ReadBit("DoesNotHaveAvailableClasses", idx);
        }

        [Parser(Opcode.SMSG_ENUM_CHARACTERS_RESULT)]
        public static void HandleEnumCharactersResult(Packet packet)
        {
            packet.ResetBitReader();

            packet.ReadBit("Success");
            packet.ReadBit("Realmless");
            packet.ReadBit("IsDeletedCharacters");
            packet.ReadBit("IsNewPlayerRestrictionSkipped");
            packet.ReadBit("IsNewPlayerRestricted");
            packet.ReadBit("IsNewPlayer");
            packet.ReadBit("IsTrialAccountRestricted");
            packet.ReadBit("IsAccountLapsedPlayer");
            var hasDisabledClassesMask = packet.ReadBit("HasDisabledClassesMask");
            packet.ReadBit("ForceCharacterListSort");

            var charsCount = packet.ReadUInt32("CharactersCount");
            var regionwideCharsCount = packet.ReadUInt32("RegionwideCharactersCount");
            packet.ReadInt32("MaxCharacterLevel");
            var raceUnlockCount = packet.ReadUInt32("RaceUnlockCount");
            var unlockedConditionalAppearanceCount = packet.ReadUInt32("UnlockedConditionalAppearanceCount");
            var raceLimitDisablesCount = packet.ReadUInt32("RaceLimitDisablesCount");
            var warbandGroupsCount = packet.ReadUInt32("WarbandGroupsCount");

            if (hasDisabledClassesMask)
                packet.ReadUInt32("DisabledClassesMask");

            for (var i = 0u; i < charsCount; ++i)
            {
                ReadForeverBasicCharacterListEntry(packet, i, "Characters");
                // 样本恒 0 条，布局兜底 V11（未实证）
                V11_0_0_55666.Parsers.CharacterHandler.ReadCharacterRestrictionAndMailData(packet, i, "Characters", "RestrictionsAndMails");
            }

            for (var i = 0u; i < regionwideCharsCount; ++i)
                ReadForeverRegionwideCharacterListEntry(packet, i, "RegionwideCharacters");

            for (var i = 0u; i < raceUnlockCount; ++i)
                ReadForeverRaceUnlockData(packet, i, "RaceUnlockData");

            // 样本计数全 0，布局兜底 V8/V11（未实证）
            for (var i = 0u; i < unlockedConditionalAppearanceCount; ++i)
                V8_0_1_27101.Parsers.CharacterHandler.ReadUnlockedConditionalAppearance(packet, "UnlockedConditionalAppearances", i);

            for (var i = 0u; i < raceLimitDisablesCount; ++i)
                V11_0_0_55666.Parsers.CharacterHandler.ReadRaceLimitDisableInfo(packet, "RaceLimitDisableInfo", i);

            for (var i = 0u; i < warbandGroupsCount; ++i)
                V11_0_0_55666.Parsers.CharacterHandler.ReadWarbandGroup(packet, i, "WarbandGroups");
        }

        // WoW Forever 1.60.1 SMSG_HEALTH_UPDATE：
        // [PackedGuid128 Guid][u32 Count] + Count × { u8 Slot, u32 Value }
        // V7 fallback handler 只读 Guid + Int64（把批量条目当单个 Int64），大包剩大量字节
        // 未读。81 个样本全部验证「剩余字节数 == Count×5」，按本布局精确闭合。
        [Parser(Opcode.SMSG_HEALTH_UPDATE)]
        public static void HandleHealthUpdate(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            var count = packet.ReadUInt32("Count");
            for (var i = 0u; i < count; ++i)
            {
                packet.ReadByte("Slot", i);
                packet.ReadUInt32("Value", i);
            }
        }

        // WoW Forever 1.60.1 SMSG_LEVEL_UP_INFO：76 字节 = 19×i32。
        // [i32 Level][i32 HealthDelta][8×i32 PowerDelta][7×i32 StatDelta]
        // [i32 NumNewTalents] + talents + [i32 NumNewPvpTalentSlots] + pvptalents
        // V8 fallback handler 只读 6 Power + 4 Stat（读 56 剩 20）；5 个样本按 8/7 精确闭合
        // （NumNewTalents / NumNewPvpTalentSlots 样本恒 0，非 0 时按 u32 数组兜底读取）。
        [Parser(Opcode.SMSG_LEVEL_UP_INFO)]
        public static void HandleLevelUpInfo(Packet packet)
        {
            packet.ReadInt32("Level");
            packet.ReadInt32("HealthDelta");

            for (var i = 0; i < 8; ++i)
                packet.ReadInt32("PowerDelta", (PowerType)i);

            for (var i = 0; i < 7; ++i)
                packet.ReadInt32("StatDelta", (StatType)i);

            var numNewTalents = packet.ReadInt32("NumNewTalents");
            // Classic 1.60 (Forever) writes only the two counters (MiscPackets.cpp LevelUpInfo::Write).
            if (!WowPacketParser.Misc.ClientVersion.IsForeverClientVersionBuild(WowPacketParser.Misc.ClientVersion.Build))
            {
                for (var i = 0; i < numNewTalents; ++i)
                    packet.ReadInt32("TalentID", i);
            }

            var numNewPvpTalentSlots = packet.ReadInt32("NumNewPvpTalentSlots");
            if (!WowPacketParser.Misc.ClientVersion.IsForeverClientVersionBuild(WowPacketParser.Misc.ClientVersion.Build))
            {
                for (var i = 0; i < numNewPvpTalentSlots; ++i)
                    packet.ReadInt32("PvpTalentSlot", i);
            }
        }
    }
}
