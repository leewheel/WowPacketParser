using System;
using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;
using WowPacketParserModule.V3_80_2_69137.Enums;

namespace WowPacketParserModule.V3_80_2_69137.Parsers
{
    public static class CharacterHandler
    {
        public static PlayerGuidLookupData ReadPlayerGuidLookupData(Packet packet, params object[] idx)
        {
            PlayerGuidLookupData data = new PlayerGuidLookupData();

            packet.ResetBitReader();
            packet.ReadBit("IsDeleted", idx);
            var nameLength = (int)packet.ReadBits(6);

            var count = new int[5];
            for (var i = 0; i < 5; ++i)
                count[i] = (int)packet.ReadBits(7);

            for (var i = 0; i < 5; ++i)
                packet.ReadWoWString("Name Declined", count[i], i, idx);

            packet.ReadPackedGuid128("AccountID", idx);
            packet.ReadPackedGuid128("BnetAccountID", idx);
            packet.ReadPackedGuid128("Player Guid", idx);

            packet.ReadUInt64("GuildClubMemberID", idx);
            packet.ReadUInt32("VirtualRealmAddress", idx);

            data.Race = packet.ReadByteE<Race>("Race", idx);
            data.Gender = packet.ReadByteE<Gender>("Gender", idx);
            data.Class = packet.ReadByteE<Class>("Class", idx);
            data.Level = packet.ReadByte("Level", idx);
            packet.ReadByte("Unused915", idx);
            packet.ReadInt32("TimerunningSeasonID");

            data.Name = packet.ReadWoWString("Name", nameLength, idx);

            return data;
        }

        public static void ReadChrCustomizationChoice(Packet packet, params object[] indexes)
        {
            packet.ReadUInt32("ChrCustomizationOptionID", indexes);
            packet.ReadUInt32("ChrCustomizationChoiceID", indexes);
        }

        public static void ReadUnlockedConditionalAppearance(Packet packet, params object[] indexes)
        {
            packet.ReadUInt32("AchievementId", indexes);
            packet.ReadUInt32("Unused", indexes);
        }

        public static void ReadRaceLimitDisableInfo(Packet packet, params object[] idx)
        {
            packet.ReadSByteE<Race>("RaceID", idx);
            packet.ReadInt32("BlockReason", idx);
        }

        public static void ReadVisualItemInfo(Packet packet, params object[] idx)
        {
            // 国服 5.5.4.70579 / 3.80.2.70522：23 字节结构
            // 实测（70579 ENUM 载荷 19 items × 23B，偏移 114..551，delta 恒为 23）：
            //   display u32 + appearance u32（常与 display 相同） + invType u8 + subClass u8
            //   + secApp i32 + itemID i32 + transmog i32 + unk u8 = 23B
            // 标准 22B 结构为 display u32 + invType u8 + enchant u32 + subClass u8 + secApp + itemID + transmog
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
            {
                packet.ReadUInt32("DisplayID", idx);
                packet.ReadUInt32("AppearanceID", idx);
                packet.ReadByteE<InventoryType>("InvType", idx);
                packet.ReadByte("Subclass", idx);
                packet.ReadInt32("SecondaryItemModifiedAppearanceID", idx);
                packet.ReadInt32("ItemID", idx);
                packet.ReadInt32("TransmogrifiedItemID", idx);
                packet.ReadByte("Unk", idx);
                return;
            }
            packet.ReadUInt32("DisplayID", idx);
            packet.ReadByteE<InventoryType>("InvType", idx);
            packet.ReadUInt32("DisplayEnchantID", idx);
            packet.ReadByte("Subclass", idx);
            packet.ReadInt32("SecondaryItemModifiedAppearanceID", idx);
            packet.ReadInt32("ItemID", idx);
            packet.ReadInt32("TransmogrifiedItemID", idx);
        }

        public static void ReadCustomTabardInfo(Packet packet, params object[] idx)
        {
            packet.ReadInt32("EmblemStyle", idx);
            packet.ReadInt32("EmblemColor", idx);
            packet.ReadInt32("BorderStyle", idx);
            packet.ReadInt32("BorderColor", idx);
            packet.ReadInt32("BackgroundColor", idx);
        }

        public static void ReadBasicCharacterListEntry(Packet packet, params object[] idx)
        {
            var playerGuid = packet.ReadPackedGuid128("Guid", idx);
            packet.ReadUInt32("VirtualRealmAddress", idx);
            packet.ReadUInt16("ListPosition", idx);
            var race = packet.ReadByteE<Race>("RaceID", idx);
            packet.ReadByteE<Gender>("SexID", idx);
            var @class = packet.ReadByteE<Class>("ClassID", idx);
            packet.ReadInt16("SpecID", idx);
            var customizationCount = packet.ReadUInt32();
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

            for (uint j = 0; j < 19; ++j)
                ReadVisualItemInfo(packet, idx, "VisualItems", j);

            packet.ReadInt32("SaveVersion", idx);
            packet.ReadTime64("LastPlayedTime", idx);
            packet.ReadInt32("LastLoginVersion", idx);

            ReadCustomTabardInfo(packet, idx, "PersonalTabard");

            for (uint j = 0; j < 2; ++j)
                packet.ReadInt32("ProfessionIDs", idx, j);

            packet.ReadInt32("TimerunningSeasonID", idx);
            packet.ReadUInt32("OverrideSelectScreenFileDataID", idx);
            packet.ReadUInt32("Unused1110_1", idx);

            // 国服 5.5.4.70579 / 3.80.2.70522：customizations 前有 8 字节未识别字段（实测恒为 0）
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
                packet.ReadUInt64("UnkBeforeCustomizations", idx);

            for (var j = 0u; j < customizationCount; ++j)
                ReadChrCustomizationChoice(packet, idx, "Customizations", j);

            packet.ResetBitReader();

            var nameLength = packet.ReadBits(6);
            var firstLogin = packet.ReadBit("FirstLogin", idx);
            packet.ReadBit("Unused1110_2", idx);
            packet.ReadBit("Unused1110_3", idx);

            var name = packet.ReadWoWString("Character Name", nameLength, idx);

            if (firstLogin)
            {
                PlayerCreateInfo startPos = new PlayerCreateInfo { Race = race, Class = @class, Map = (uint)mapId, Zone = (uint)zone, Position = pos, Orientation = 0 };
                Storage.StartPositions.Add(startPos, packet.TimeSpan);
            }

            var playerInfo = new Player { Race = race, Class = @class, Name = name, FirstLogin = firstLogin, Level = level, Type = ObjectType.Player };
            if (Storage.Objects.ContainsKey(playerGuid))
                Storage.Objects[playerGuid] = new Tuple<WoWObject, TimeSpan?>(playerInfo, packet.TimeSpan);
            else
                Storage.Objects.Add(playerGuid, playerInfo, packet.TimeSpan);
        }

        public static void ReadCharacterRestrictionAndMailData(Packet packet, params object[] idx)
        {
            packet.ResetBitReader();
            packet.ReadBit("BoostInProgress", idx);
            packet.ReadBits("EraChoiceState", 2, idx);
            packet.ReadBit("RpeResetAvailable", idx);
            packet.ReadBit("RpeResetQuestClearAvailable", idx);

            packet.ReadUInt32("RestrictionFlags", idx);
            var mailSenderLengths = new uint[packet.ReadUInt32()];
            var mailSenderTypes = packet.ReadUInt32();

            for (var j = 0; j < mailSenderTypes; ++j)
                packet.ReadUInt32("MailSenderType", idx, j);

            packet.ResetBitReader();

            for (var j = 0; j < mailSenderLengths.Length; ++j)
                mailSenderLengths[j] = packet.ReadBits(6);

            for (var j = 0; j < mailSenderLengths.Length; ++j)
                packet.ReadDynamicString("MailSender", mailSenderLengths[j], idx);

            // 国服 5.5.4.70579 / 3.80.2.70522：mail 段后有 u32 未识别字段（实测 0/1/4）
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
                packet.ReadUInt32("UnkAfterMail", idx);
        }

        public static void ReadCharacterListEntry(Packet packet, params object[] idx)
        {
            ReadBasicCharacterListEntry(packet, idx, "Basic");
            ReadCharacterRestrictionAndMailData(packet, idx, "RestrictionsAndMails");
        }

        public static void ReadRegionwideCharacterListEntry(Packet packet, params object[] idx)
        {
            ReadBasicCharacterListEntry(packet, idx, "Basic");
            packet.ReadUInt64("Money", idx);
            packet.ReadSingle("AvgEquippedItemLevel", idx);
            packet.ReadSingle("CurrentSeasonMythicPlusOverallScore", idx);
            packet.ReadInt32("CurrentSeasonBestPvpRating", idx);
            packet.ReadSByte("PvpRatingBracket", idx);
            packet.ReadInt16("PvpRatingAssociatedSpecID", idx);
        }

        public static void ReadRaceUnlockData(Packet packet, params object[] idx)
        {
            packet.ReadByteE<Race>("RaceID", idx);
            packet.ResetBitReader();
            packet.ReadBit("HasExpansion", idx);
            packet.ReadBit("HasAchievement", idx);
            packet.ReadBit("HasHeritageArmor", idx);
            packet.ReadBit("IsLocked", idx);
            packet.ReadBit("Unused1027", idx);
            // 国服 5.5.4.70579 / 3.80.2.70522：每条 6 字节（标准 2 字节），
            // 5 bits 后跟 u32 Unk（实测 0x80000000）
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
                packet.ReadUInt32("Unk", idx);
        }

        public static void ReadWarbandGroupMember(Packet packet, params object[] idx)
        {
            packet.ReadInt32("WarbandScenePlacementID", idx);
            var type = packet.ReadInt32("Type", idx);
            if (type == 0)
                packet.ReadPackedGuid128("Guid", idx);
        }

        public static void ReadWarbandGroup(Packet packet, params object[] idx)
        {
            packet.ReadUInt64("GroupID", idx);
            packet.ReadByte("OrderIndex", idx);
            packet.ReadInt32("WarbandSceneID", idx);
            packet.ReadInt32("Flags", idx);
            var memberCount = packet.ReadUInt32();
            for (var i = 0u; i < memberCount; ++i)
                ReadWarbandGroupMember(packet, idx, "Members", i);

            var nameLength = packet.ReadBits(9);
            packet.ReadWoWString("Name", nameLength, idx);
        }

        public static void ReadAzeriteEssenceData(Packet packet, params object[] idx)
        {
            packet.ReadUInt32("Index", idx);
            packet.ReadUInt32("AzeriteEssenceID", idx);
            packet.ReadUInt32("Rank", idx);
            packet.ReadBit("SlotUnlocked", idx);
            packet.ResetBitReader();
        }

        public static void ReadInspectItemData(Packet packet, params object[] idx)
        {
            packet.ReadPackedGuid128("CreatorGUID", idx);
            packet.ReadByte("Index", idx);

            var azeritePowerCount = packet.ReadUInt32("AzeritePowersCount", idx);
            var azeriteEssenceCount = packet.ReadUInt32("AzeriteEssenceCount", idx);

            for (int j = 0; j < azeritePowerCount; j++)
                packet.ReadInt32("AzeritePowerId", idx, j);

            Substructures.ItemHandler.ReadItemInstance(packet, idx);

            packet.ReadBit("Usable", idx);
            var enchantsCount = packet.ReadBits("EnchantsCount", 4, idx);
            var gemsCount = packet.ReadBits("GemsCount", 2, idx);
            packet.ResetBitReader();

            for (int i = 0; i < azeriteEssenceCount; i++)
                ReadAzeriteEssenceData(packet, "AzeriteEssence", i);

            for (int i = 0; i < enchantsCount; i++)
            {
                packet.ReadUInt32("Id", idx, i);
                packet.ReadByte("Index", idx, i);
            }

            for (int i = 0; i < gemsCount; i++)
            {
                packet.ReadByte("Slot", idx, i);
                Substructures.ItemHandler.ReadItemInstance(packet, idx, i);
            }
        }

        public static void ReadPlayerModelDisplayInfo(Packet packet, params object[] idx)
        {
            packet.ReadPackedGuid128("InspecteeGUID", idx);
            packet.ReadInt32("SpecializationID", idx);
            var itemCount = packet.ReadUInt32();
            var nameLen = packet.ReadBits(6);
            packet.ResetBitReader();
            packet.ReadByteE<Gender>("GenderID", idx);
            packet.ReadByteE<Race>("Race", idx);
            packet.ReadByteE<Class>("ClassID", idx);
            var customizationCount = packet.ReadUInt32();
            packet.ReadWoWString("Name", nameLen, idx);

            for (var j = 0u; j < customizationCount; ++j)
                ReadChrCustomizationChoice(packet, idx, "Customizations", j);

            for (int i = 0; i < itemCount; i++)
                ReadInspectItemData(packet, idx, i);
        }

        public static void ReadPVPBracketData(Packet packet, params object[] idx)
        {
            packet.ResetBitReader();
            packet.ReadByte("Bracket", idx);
            packet.ReadInt32("RatingID", idx);
            packet.ReadInt32("Rating", idx);
            packet.ReadInt32("Rank", idx);
            packet.ReadInt32("WeeklyPlayed", idx);
            packet.ReadInt32("WeeklyWon", idx);
            packet.ReadInt32("SeasonPlayed", idx);
            packet.ReadInt32("SeasonWon", idx);
            packet.ReadInt32("WeeklyBestRating", idx);
            packet.ReadInt32("LastWeeksBestRating", idx);
            packet.ReadInt32("Tier", idx);
            packet.ReadInt32("WeeklyBestTier", idx);
            packet.ReadInt32("SeasonBestRating", idx);
            packet.ReadByte("SeasonBestTierEnum", idx);
            packet.ReadInt32("RoundsSeasonPlayed", idx);
            packet.ReadInt32("RoundsSeasonWon", idx);
            packet.ReadInt32("RoundsWeeklyPlayed", idx);
            packet.ReadInt32("RoundsWeeklyWon", idx);

            packet.ReadBit("Disqualified", idx);
        }

        [Parser(Opcode.SMSG_FAILED_PLAYER_CONDITION)]
        public static void HandleFailedPlayerCondition(Packet packet)
        {
            packet.ReadInt32("Id");
        }

        [Parser(Opcode.SMSG_SET_PLAYER_DECLINED_NAMES_RESULT)]
        public static void HandleSetPlayerDeclinedNamesResult(Packet packet)
        {
            packet.ReadInt32("ResultCode");
            packet.ReadPackedGuid128("Player");
        }

        [Parser(Opcode.SMSG_PLAYER_AZERITE_ITEM_GAINS)]
        public static void HandlePlayerAzeriteItemGains(Packet packet)
        {
            packet.ReadPackedGuid128("Item");
            packet.ReadUInt64("AzeriteXPGained");
        }

        [Parser(Opcode.SMSG_PLAYER_AZERITE_ITEM_EQUIPPED_STATUS_CHANGED)]
        public static void HandlePlayerAzeriteItemEquippedStatusChanged(Packet packet)
        {
            packet.ReadBit("IsHeartEquipped");
        }

        [Parser(Opcode.SMSG_INSPECT_HONOR_STATS)]
        public static void HandleInspectHonorStats(Packet packet)
        {
            packet.ReadPackedGuid128("PlayerGUID");
            packet.ReadByte("LifetimeMaxRank");
            packet.ReadInt16("SessionHK");
            packet.ReadInt16("SessionDK");
            packet.ReadInt16("YesterdayHK");
            packet.ReadInt16("YesterdayDK");
            packet.ReadInt16("LastWeekHK");
            packet.ReadInt16("LastWeekDK");
            packet.ReadInt16("ThisWeekHK");
            packet.ReadInt16("ThisWeekDK");
            packet.ReadInt32("LifetimeHK");
            packet.ReadInt32("LifetimeDK");
            packet.ReadInt32("YesterdayHonor");
            packet.ReadInt32("LastWeekHonor");
            packet.ReadInt32("ThisWeekHonor");
            packet.ReadInt32("LastweekStanding");
            packet.ReadByte("RankProgress");
        }

        [Parser(Opcode.SMSG_ENUM_CHARACTERS_RESULT)]
        public static void HandleEnumCharactersResult(Packet packet)
        {
            packet.ReadBit("Success");
            packet.ReadBit("Realmless");
            packet.ReadBit("IsDeletedCharacters");
            packet.ReadBit("IsNewPlayerRestrictionSkipped");
            packet.ReadBit("IsNewPlayerRestricted");
            packet.ReadBit("IsNewPlayer");
            packet.ReadBit("IsTrialAccountRestricted");
            var hasDisabledClassesMask = packet.ReadBit("HasDisabledClassesMask");

            packet.ReadBit("DontCreateCharacterDisplays");

            var charsCount = packet.ReadUInt32("CharactersCount");
            var regionwideCharsCount = packet.ReadUInt32("RegionwideCharactersCount");
            packet.ReadInt32("MaxCharacterLevel");
            var raceUnlockCount = packet.ReadUInt32("RaceUnlockCount");
            var unlockedConditionalAppearanceCount = packet.ReadUInt32("UnlockedConditionalAppearanceCount");
            var raceLimitDisablesCount = packet.ReadUInt32("RaceLimitDisablesCount");
            var warbandGroupsCount = packet.ReadUInt32("WarbandGroupsCount");

            if (hasDisabledClassesMask)
                packet.ReadUInt32("DisabledClassesMask");

            for (var i = 0u; i < unlockedConditionalAppearanceCount; ++i)
                ReadUnlockedConditionalAppearance(packet, "UnlockedConditionalAppearances", i);

            for (var i = 0u; i < raceLimitDisablesCount; i++)
                ReadRaceLimitDisableInfo(packet, "RaceLimitDisableInfo", i);

            for (var i = 0u; i < charsCount; ++i)
                ReadCharacterListEntry(packet, i, "Characters");

            for (var i = 0u; i < regionwideCharsCount; ++i)
                ReadRegionwideCharacterListEntry(packet, i, "RegionwideCharacters");

            for (var i = 0u; i < raceUnlockCount; ++i)
                ReadRaceUnlockData(packet, i, "RaceUnlockData");

            for (var i = 0u; i < warbandGroupsCount; ++i)
                ReadWarbandGroup(packet, i, "WarbandGroups");
        }

        [Parser(Opcode.SMSG_CHECK_CHARACTER_NAME_AVAILABILITY_RESULT)]
        public static void HandleCheckCharacterNameAvailabilityResult(Packet packet)
        {
            packet.ReadUInt32("SequenceIndex");
            packet.ReadUInt32("Result");
        }

        [Parser(Opcode.SMSG_XP_GAIN_ABORTED)]
        public static void HandleXPGainAborted(Packet packet)
        {
            packet.ReadPackedGuid128("Victim");

            packet.ReadInt32("XpToAdd");
            packet.ReadInt32("XpGainReason");
            packet.ReadInt32("XpAbortReason");
            // 国服 5.5.4.70579 / 3.80.2.70522：尾部有大量附加数据（疑似结构错映射）
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_NEUTRAL_PLAYER_FACTION_SELECT_RESULT)]
        public static void HandleNeutralPlayerFactionSelectResult(Packet packet)
        {
            packet.ReadBit("Success");
            packet.ReadByteE<Race>("NewRaceID");
        }

        [Parser(Opcode.SMSG_INSPECT_RESULT)]
        public static void HandleInspectResult(Packet packet)
        {
            ReadPlayerModelDisplayInfo(packet, "DisplayInfo");
            var glyphCount = packet.ReadUInt32("GlyphsCount");
            var talentCount = packet.ReadUInt32("TalentsCount");
            var pvpTalentCount = packet.ReadUInt32("PvpTalentsCount");
            packet.ReadInt32("ItemLevel");
            packet.ReadByte("LifetimeMaxRank");
            packet.ReadUInt16("TodayHK");
            packet.ReadUInt16("YesterdayHK");
            packet.ReadUInt32("LifetimeHK");
            packet.ReadUInt32("HonorLevel");

            for (int i = 0; i < glyphCount; i++)
                packet.ReadUInt16("Glyphs", i);

            for (int i = 0; i < talentCount; i++)
                packet.ReadUInt16("Talents", i);

            for (int i = 0; i < pvpTalentCount; i++)
                packet.ReadUInt16("PvpTalents", i);

            SpellHandler.ReadTalentInfoUpdateClassic(packet, "TalentInfo");

            packet.ResetBitReader();
            var hasGuildData = packet.ReadBit("HasGuildData");
            var hasAzeriteLevel = packet.ReadBit("HasAzeriteLevel");

            for (int i = 0; i < 9; i++)
                ReadPVPBracketData(packet, i, "PVPBracketData");

            if (hasGuildData)
            {
                packet.ReadPackedGuid128("GuildGUID");
                packet.ReadInt32("NumGuildMembers");
                packet.ReadInt32("GuildAchievementPoints");
            }
            if (hasAzeriteLevel)
                packet.ReadInt32("AzeriteLevel");

            packet.ReadInt32("Level", "TraitInspectData");
            packet.ReadInt32("ChrSpecializationID", "TraitInspectData");
            TraitHandler.ReadTraitConfig(packet, "TraitInspectData", "Traits");
        }

        [Parser(Opcode.SMSG_HEALTH_UPDATE)]
        public static void HandleHealthUpdate(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            packet.ReadInt64("Health");
        }

        [Parser(Opcode.SMSG_POWER_UPDATE)]
        public static void HandlePowerUpdate(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");

            var int32 = packet.ReadInt32("Count");
            for (var i = 0; i < int32; i++)
            {
                packet.ReadByteE<PowerType>("PowerType", i);
                packet.ReadInt32("Power", i);
            }
        }

        [Parser(Opcode.SMSG_PLAYED_TIME)]
        public static void HandleServerPlayedTime(Packet packet)
        {
            packet.ReadInt32("TotalTime");
            packet.ReadInt32("LevelTime");

            packet.ReadBit("TriggerEvent");
        }

        [Parser(Opcode.SMSG_TITLE_EARNED)]
        [Parser(Opcode.SMSG_TITLE_LOST)]
        public static void HandleTitleEarned(Packet packet)
        {
            packet.ReadUInt32("Index");
            // 国服 5.5.4.70579 / 3.80.2.70522：尾部有附加数据
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_CHAR_CUSTOMIZE_FAILURE)]
        public static void HandleServerCharCustomizeResult(Packet packet)
        {
            packet.ReadByte("Result");
            packet.ReadPackedGuid128("Guid");
        }

        [Parser(Opcode.SMSG_CHAR_CUSTOMIZE_SUCCESS)]
        public static void HandleServerCharCustomize(Packet packet)
        {
            packet.ReadPackedGuid128("CharGUID");
            packet.ReadByte("SexID");

            var customizationCount = packet.ReadUInt32();
            for (var j = 0u; j < customizationCount; ++j)
                ReadChrCustomizationChoice(packet, "Customizations", j);

            packet.ResetBitReader();
            var bits55 = packet.ReadBits(6);
            packet.ReadWoWString("Name", bits55);
        }

        [Parser(Opcode.SMSG_LOG_XP_GAIN)]
        public static void HandleLogXPGain(Packet packet)
        {
            // 3.80.2 泰坦重铸实测（54 个样本，guid 之后恒 13 字节，只有 24/23/15 三种总长度）：
            //   Victim(packedGuid) → Amount(u32) → GroupBonus(u32) → u8 → f32（恒 1.0）
            // 判据：guid 后固定 13 字节；末 4 字节恒为 00 00 80 3F，其前 1 字节在 24/23 样本为 00、
            //       15 样本为 01（= 无组队/有组队）。Amount 落在 0xC0~0x12C 这类合理经验值范围。
            packet.ReadPackedGuid128("Victim");
            packet.ReadUInt32("Amount");
            packet.ReadUInt32("GroupBonus");
            packet.ReadByte("Reason");
            packet.ReadSingle("Scale");   // 恒 1.0
        }

        [Parser(Opcode.SMSG_LEVEL_UP_INFO)]
        public static void HandleLevelUpInfo(Packet packet)
        {
            // 国服 3.80.2：包结构可能不含全部字段
            packet.ReadInt32("Level");
            if (packet.Length - packet.Position >= 4)
                packet.ReadInt32("HealthDelta");
            if (packet.Length - packet.Position >= 4)
                for (var i = 0; i < 10 && packet.Length - packet.Position >= 4; i++)
                    packet.ReadInt32("PowerDelta", (PowerType)i);
            if (packet.Length - packet.Position >= 4)
                for (var i = 0; i < 5 && packet.Length - packet.Position >= 4; i++)
                    packet.ReadInt32("StatDelta", (StatType)i);
            if (packet.Length - packet.Position >= 4)
                packet.ReadInt32("NumNewTalents");
            if (packet.Length - packet.Position >= 4)
                packet.ReadInt32("NumNewPvpTalentSlots");
            // 读取尾部剩余字节
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_CREATE_CHAR)]
        public static void HandleCreateChar(Packet packet)
        {
            packet.ReadByteE<ResponseCode>("Response");
            packet.ReadPackedGuid128("GUID");
        }

        [Parser(Opcode.SMSG_DELETE_CHAR)]
        public static void HandleDeleteChar(Packet packet)
        {
            packet.ReadByteE<ResponseCode>("Response");
        }

        [Parser(Opcode.SMSG_STAND_STATE_UPDATE)]
        public static void HandleStandStateUpdate(Packet packet)
        {
            packet.ReadByteE<StandState>("State");
            packet.ReadInt32("AnimKitID");
        }

        [Parser(Opcode.SMSG_INSPECT_PVP)]
        public static void HandleInspectPVP(Packet packet)
        {
            packet.ReadPackedGuid128("ClientGUID");

            var bracketCount = packet.ReadUInt32();
            var teamInspectCount = packet.ReadBits(2);

            for (var i = 0; i < bracketCount; i++)
                ReadPVPBracketData(packet, i, "PVPBracketData");

            for (var i = 0; i < teamInspectCount; i++)
            {
                packet.ReadPackedGuid128("GUID", i, "ArenaTeamInspectData");
                packet.ReadUInt32("TeamRating", i, "ArenaTeamInspectData");
                packet.ReadUInt32("TeamPlayed", i, "ArenaTeamInspectData");
                packet.ReadUInt32("TeamWins", i, "ArenaTeamInspectData");
                packet.ReadUInt32("PlayerPlayer", i, "ArenaTeamInspectData");
                packet.ReadUInt32("PlayerRating", i, "ArenaTeamInspectData");
            }
        }

        [Parser(Opcode.SMSG_CHARACTER_RENAME_RESULT)]
        public static void HandleServerCharRename(Packet packet)
        {
            packet.ReadByte("Result");

            packet.ResetBitReader();
            var hasGuid = packet.ReadBit("HasGuid");
            var nameLength = packet.ReadBits(6);

            if (hasGuid)
                packet.ReadPackedGuid128("Guid");

            packet.ReadWoWString("Name", nameLength);
        }

        [Parser(Opcode.SMSG_CHAR_FACTION_CHANGE_RESULT)]
        public static void HandleCharFactionChangeResult(Packet packet)
        {
            packet.ReadByte("Result");
            packet.ReadPackedGuid128("Guid");

            packet.ResetBitReader();

            var bit72 = packet.ReadBit("HasDisplayInfo");
            if (bit72)
            {
                packet.ResetBitReader();
                var nameLength = packet.ReadBits(6);

                packet.ReadByte("SexID");
                packet.ReadByte("RaceID");
                var customizationCount = packet.ReadUInt32();
                packet.ReadWoWString("Name", nameLength);

                for (var j = 0u; j < customizationCount; ++j)
                    ReadChrCustomizationChoice(packet, "Customizations", j);
            }
        }

        [Parser(Opcode.SMSG_UPDATE_CHARACTER_FLAGS)]
        public static void HandleUpdateCharacterFlags(Packet packet)
        {
            var flags1 = packet.ReadBit();
            var flags2 = packet.ReadBit();
            var flags3 = packet.ReadBit();
            var flags4 = packet.ReadBit();

            if (flags1)
                packet.ReadUInt32("Flags1");

            if (flags2)
                packet.ReadUInt32("Flags2");

            if (flags3)
                packet.ReadUInt32("Flags3");

            if (flags4)
                packet.ReadUInt32("Flags4");
        }

        [Parser(Opcode.SMSG_UNDELETE_CHARACTER_RESPONSE)]
        public static void HandleUndeleteCharacterResponse(Packet packet)
        {
            packet.ReadInt32("ClientToken");
            packet.ReadInt32E<CharacterUndeleteResult>("Result");
            packet.ReadPackedGuid128("CharacterGuid");
        }

        [Parser(Opcode.SMSG_UNDELETE_COOLDOWN_STATUS_RESPONSE)]
        public static void HandleUndeleteCooldownStatusResponse(Packet packet)
        {
            packet.ReadUInt32("MaxCooldown");
            packet.ReadUInt32("CurrentCooldown");
            packet.ReadBit("OnCooldown");
        }

        [Parser(Opcode.CMSG_REQUEST_STORE_FRONT_INFO_UPDATE)]
        public static void HandleRequestStoreFrontInfoUpdate(Packet packet)
        {
            packet.ReadUInt32("StoreFrontID");

            var count = packet.ReadUInt32("CurrencyCount");
            for (var i = 0; i < count; ++i)
                packet.ReadInt32<CurrencyId>("CurrencyID", i);
        }

        [Parser(Opcode.CMSG_SET_CURRENCY_FLAGS)]
        public static void HandleSetCurrencyFlags(Packet packet)
        {
            packet.ReadUInt32("Flags");
            packet.ReadUInt32<CurrencyId>("CurrencyID");
        }

        [Parser(Opcode.CMSG_REQUEST_HONOR_STATS)]
        public static void HandleRequestHonorStats(Packet packet)
        {
            // 国服 3.80.2：此包可能为空（无 TargetGUID）
            if (packet.Length > 0)
                packet.ReadPackedGuid128("TargetGUID");
        }

        [Parser(Opcode.CMSG_STAND_STATE_CHANGE)]
        public static void HandleStandStateChange(Packet packet)
        {
            // 3.80.2.70522 实测：包体恒 1 字节 = StandState（9/9 样本）。
            // 5.5.4.70579 才是 GUID(10) + 3×UInt32（22 字节）。
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579)
            {
                packet.ReadPackedGuid128("GUID");
                packet.ReadUInt32("Unk1");
                packet.ReadUInt32("Unk2");
                packet.ReadUInt32("Unk3");
                return;
            }
            packet.ReadByteE<StandState>("StandState");
        }

        [Parser(Opcode.CMSG_UNLEARN_SPECIALIZATION)]
        public static void HandleUnlearnSpecialization(Packet packet)
        {
            packet.ReadByte("SpecIndex");
        }

        [Parser(Opcode.CMSG_NEUTRAL_PLAYER_SELECT_FACTION)]
        public static void HandleNeutralPlayerSelectFaction(Packet packet)
        {
            packet.ReadByte("Faction");
        }

        [Parser(Opcode.CMSG_REQUEST_PLAYED_TIME)]
        public static void HandleClientPlayedTime(Packet packet)
        {
            packet.ReadBit("TriggerScriptEvent");
        }

        [Parser(Opcode.CMSG_SET_TITLE)]
        public static void HandleSetTitle(Packet packet)
        {
            packet.ReadInt32("TitleID");
        }

        [Parser(Opcode.CMSG_SET_PVP)]
        public static void HandleSetPVP(Packet packet)
        {
            packet.ReadBit("EnablePVP");
        }

        [Parser(Opcode.CMSG_ALTER_APPEARANCE)]
        public static void HandleAlterAppearance(Packet packet)
        {
            var customizationsCount = packet.ReadUInt32("CustomizationsCount");
            packet.ReadByte("NewSexID");
            packet.ReadByteE<Race>("CustomizedRace");
            packet.ReadInt32("CustomizedChrModelID");
            packet.ReadByteE<Race>("UnalteredVisualRaceID");

            for (var i = 0; i < customizationsCount; i++)
                ReadChrCustomizationChoice(packet, "Customizations", i);
        }

        [Parser(Opcode.CMSG_INSPECT)]
        public static void HandleInspect(Packet packet)
        {
            packet.ReadPackedGuid128("Target");
        }

        [Parser(Opcode.CMSG_SET_LOOT_SPECIALIZATION)]
        public static void HandleSetLootSpecialization(Packet packet)
        {
            packet.ReadInt32("SpecID");
        }

        [Parser(Opcode.CMSG_SHOWING_CLOAK)]
        [Parser(Opcode.CMSG_SHOWING_HELM)]
        public static void HandleShowingCloakAndHelm434(Packet packet)
        {
            packet.ReadBool("Showing");
        }

        [Parser(Opcode.CMSG_GENERATE_RANDOM_CHARACTER_NAME)]
        public static void HandleGenerateRandomCharacterNameQuery(Packet packet)
        {
            packet.ReadByteE<Race>("Race");
            packet.ReadSByteE<Gender>("Sex");
        }

        [Parser(Opcode.CMSG_REORDER_CHARACTERS)]
        public static void HandleReorderCharacters(Packet packet)
        {
            var count = packet.ReadBits("CharactersCount", 9);

            for (var i = 0; i < count; ++i)
            {
                packet.ReadPackedGuid128("PlayerGUID");
                packet.ReadByte("NewPosition", i);
            }
        }

        [Parser(Opcode.CMSG_MOUNT_SET_FAVORITE)]
        public static void HandleMountSetFavorite(Packet packet)
        {
            packet.ReadInt32("MountSpellID");
            packet.ReadBit("IsFavorite");
        }

        [Parser(Opcode.CMSG_CREATE_CHARACTER)]
        public static void HandleClientCharCreate(Packet packet)
        {
            var nameLen = packet.ReadBits(6);
            var hasTemplateSet = packet.ReadBit("HasTemplateSet");
            packet.ReadBit("IsTrialBoost");
            packet.ReadBit("UseNPE");
            packet.ReadBit("HardcoreSelfFound");
            packet.ResetBitReader();

            packet.ReadByteE<Race>("RaceID");
            packet.ReadByteE<Class>("ClassID");
            packet.ReadByteE<Gender>("SexID");

            var customizationCount = packet.ReadUInt32();
            packet.ReadInt32("TimerunningSeasonID");

            packet.ReadWoWString("Name", nameLen);

            if (hasTemplateSet)
                packet.ReadInt32("TemplateSetID");

            for (var i = 0u; i < customizationCount; ++i)
                ReadChrCustomizationChoice(packet, "Customizations", i);
        }

        [Parser(Opcode.CMSG_SET_PLAYER_DECLINED_NAMES)]
        public static void HandleSetPlayerDeclinedNames(Packet packet)
        {
            // 3.80.2 实测：存在 4 字节样本（01 00 01 C4），没有姓名位段区。
            if (packet.Length - packet.Position < 10)
            {
                while (packet.Position < packet.Length)
                    packet.ReadByte("UnkTail");
                return;
            }

            packet.ReadPackedGuid128("Player");

            var count = new int[5];
            for (var i = 0; i < 5; ++i)
                count[i] = (int)packet.ReadBits(7);

            for (var i = 0; i < 5; ++i)
                packet.ReadWoWString("DeclinedName", count[i], i);

            // 3.80.2 实测：4 字节（01 00 01 C4），无姓名数据，按尾部消费。
            while (packet.Position < packet.Length)
                packet.ReadByte("UnkTail");
        }

        [Parser(Opcode.CMSG_CHAR_CUSTOMIZE)]
        public static void HandleClientCharCustomize(Packet packet)
        {
            packet.ReadPackedGuid128("CharGUID");

            packet.ReadByte("SexID");
            var customizationCount = packet.ReadUInt32("CustomizationCount");

            for (var j = 0u; j < customizationCount; ++j)
                ReadChrCustomizationChoice(packet, "Customizations", j);

            packet.ResetBitReader();
            var nameLen = packet.ReadBits(6);
            packet.ReadWoWString("CharName", nameLen);
        }

        [Parser(Opcode.CMSG_CHAR_RACE_OR_FACTION_CHANGE)]
        public static void HandleCharRaceOrFactionChange(Packet packet)
        {
            packet.ReadBit("FactionChange");

            var nameLen = packet.ReadBits(6);

            packet.ReadPackedGuid128("Guid");
            packet.ReadByte("SexID");
            packet.ReadByteE<Race>("RaceID");
            packet.ReadByteE<Race>("InitialRaceID");
            var customizationsCount = packet.ReadUInt32("CustomizationsCount");
            packet.ReadWoWString("Name", nameLen);

            for (var i = 0; i < customizationsCount; i++)
                ReadChrCustomizationChoice(packet, "Customizations", i);
        }

        [Parser(Opcode.CMSG_CHAR_DELETE)]
        public static void HandleClientCharDelete(Packet packet)
        {
            // 国服 3.80.2：此包长度为0，不含 PlayerGUID
            if (packet.Length - packet.Position >= 9)
                packet.ReadPackedGuid128("PlayerGUID");
        }

        [Parser(Opcode.CMSG_INSPECT_PVP)]
        public static void HandleRequestInspectPVP(Packet packet)
        {
            packet.ReadPackedGuid128("InspectTarget");
        }

        [Parser(Opcode.CMSG_CHARACTER_RENAME_REQUEST)]
        public static void HandleClientCharRename(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");

            packet.ResetBitReader();

            var newNameLen = packet.ReadBits(6);
            packet.ReadWoWString("NewName", newNameLen);
        }

        [Parser(Opcode.CMSG_UNDELETE_CHARACTER)]
        public static void HandleUndeleteCharacter(Packet packet)
        {
            packet.ReadInt32("ClientToken");
            // 国服 5.5.4.70579 / 3.80.2.70522：ClientToken(4) + Byte(1) = 5 字节
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
            {
                packet.ReadByte("Unk");
                return;
            }
            packet.ReadPackedGuid128("CharacterGuid");
        }

        [Parser(Opcode.SMSG_PLAYER_CHOICE_CLEAR)]
        [Parser(Opcode.SMSG_SHOW_NEUTRAL_PLAYER_FACTION_SELECT_UI)]
        [Parser(Opcode.CMSG_CONFIRM_BARBERS_CHOICE)]
        [Parser(Opcode.CMSG_ENUM_CHARACTERS)]
        [Parser(Opcode.CMSG_ENUM_CHARACTERS_DELETED_BY_CLIENT)]
        [Parser(Opcode.CMSG_GET_UNDELETE_CHARACTER_COOLDOWN_STATUS)]
        public static void HandleCharacterEmpty(Packet packet)
        {
            // 3.80.2 实测：CMSG_ENUM_CHARACTERS_DELETED_BY_CLIENT 包体 5 字节（00 2A 00 00 00）。
            while (packet.Position < packet.Length)
                packet.ReadByte("UnkTail");
        }
    }
}
