using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;
using WowPacketParser.Proto;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;
using CoreParsers = WowPacketParser.Parsing.Parsers;
using ConditionalTextType = WowPacketParserModule.V10_0_0_46181.Parsers.QuestHandler.ConditionalTextType;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class QueryHandler
    {
        // WoW Forever 1.60.1 CMSG_QUERY_CREATURE：6 bit 的条目数（FlushBits）+ N × u32 entry。
        // 服务端 QueryPackets.cpp QueryCreature::Read 是权威实现：
        //   uint32 count = _worldPacket.ReadBits(6); _worldPacket.ResetBitPos();
        //   for (uint32& creatureId : CreatureIDs) _worldPacket >> creatureId;
        // 实测 5 字节 = [0x04 = 6 bit 计数 1][u32 entry]；官方客户端一次最多批量 11 条，
        // 旧 handler 按「u8 + 单个 entry」读，多条目查询会整体错位（尾部多出来的 entry 被丢掉）。
        [Parser(Opcode.CMSG_QUERY_CREATURE)]
        public static void HandleQueryCreature(Packet packet)
        {
            packet.ResetBitReader();
            var count = packet.ReadBits("CreatureIDCount", 6);
            for (var i = 0; i < count && packet.Position + 4 <= packet.Length; ++i)
            {
                var entry = packet.ReadUInt32("CreatureID", i);
                packet.AddSniffData(StoreNameType.Unit, (int)entry, "QUERY_CREATURE");
            }
        }

        // WoW Forever 1.60.1 SMSG_QUERY_CREATURE_RESPONSE.
        //
        // 结构以服务端 QueryPackets.cpp QueryCreatureResponse::Write 为准（该实现按客户端
        // 解码器 rva 0xA0D800 写成，且被 1.60.1 全世代公用）：
        //   Bits<6>(EntryCount) + FlushBits，然后每个 entry：
        //     u32 CreatureID
        //     u8  ResultNotFound（Classic 把零售的 Allow 位改成结果字节：0 = 有模板，1 = 无此生物）
        //     ——有模板时继续——
        //     位段（117 bit = 15 字节，按序）：
        //       Title 11 / TitleAlt 11 / CursorName 6 / Leader 1 /
        //       4 × (Name 11 + NameAlt 11)
        //     字符串数据：Name[0], NameAlt[0], Name[1], NameAlt[1], …（各含结尾 \0）
        //     Flags 3 × u32
        //     u8 CreatureType
        //     i32 CreatureFamily
        //     i8  Classification
        //     ProxyCreatureID 2 × u32
        //     u32 DisplayCount, f32 TotalProbability
        //     DisplayCount × { u32 CreatureDisplayID, f32 Scale, f32 Probability }
        //     f32 HpMulti, f32 EnergyMulti
        //     u32 QuestItemCount, u32 QuestCurrencyCount
        //     i32 CreatureMovementInfoID / HealthScalingExpansion / RequiredExpansion /
        //         VignetteID / Class / CreatureDifficultyID / WidgetSetID /
        //         WidgetSetUnitConditionID   （共 8 个）
        //     字符串数据：Title, TitleAlt, CursorName
        //     QuestItemCount × i32 QuestItem
        //     QuestCurrencyCount × i32 QuestCurrency
        //
        // 验证：70888 + 70532 + 70425 + 70862 四份抓包全部 97 个带数据样本逐字节恰好读到包尾，
        // 另外 24 个 6 字节样本 = [0x04][u32 entry][0x01]（服务端无此生物模板，ResultNotFound=1）。
        // 该布局同时解释了历史上「位段错位 / Name 重复 / 尾部多 26 字节」等全部异常：那些
        // 现象都是旧 handler 把 15 字节位段当成字节字段读导致的，不需要任何变体分支。
        [Parser(Opcode.SMSG_QUERY_CREATURE_RESPONSE)]
        public static void HandleQueryCreatureResponse(Packet packet)
        {
            packet.ResetBitReader();
            var entryCount = packet.ReadBits("EntryCount", 6);

            for (var e = 0; e < entryCount; ++e)
            {
                if (packet.Position + 5 > packet.Length)
                    break;

                PacketQueryCreatureResponse response = packet.Holder.QueryCreatureResponse = new PacketQueryCreatureResponse();
                CreatureTemplate creature = new CreatureTemplate();

                var entry = packet.ReadEntry("Entry");
                creature.Entry = (uint)entry.Key;
                response.Entry = (uint)entry.Key;
                packet.AddSniffData(StoreNameType.Unit, entry.Key, "QUERY_RESPONSE");

                if (packet.ReadByte("ResultNotFound") != 0)
                {
                    packet.AddSniffData(StoreNameType.Unit, entry.Key, "QUERY_RESPONSE_NOT_FOUND");
                    continue;
                }

                packet.ResetBitReader();
                var titleLen = packet.ReadBits("TitleLength", 11);
                var titleAltLen = packet.ReadBits("TitleAltLength", 11);
                var cursorNameLen = packet.ReadBits("CursorNameLength", 6);
                packet.ReadBit("Leader");

                var nameLen = new uint[4];
                var nameAltLen = new uint[4];
                for (var i = 0; i < 4; ++i)
                {
                    nameLen[i] = packet.ReadBits("NameLength", 11, i);
                    nameAltLen[i] = packet.ReadBits("NameAltLength", 11, i);
                }

                for (var i = 0; i < 4; ++i)
                {
                    var name = nameLen[i] > 0 ? packet.ReadWoWString((int)nameLen[i]) : string.Empty;
                    var nameAlt = nameAltLen[i] > 0 ? packet.ReadWoWString((int)nameAltLen[i]) : string.Empty;
                    packet.AddValue("Name", name, i);
                    packet.AddValue("NameAlt", nameAlt, i);

                    if (i == 0)
                        creature.Name = response.Name = name;
                }

                for (var i = 0; i < 3; ++i)
                    packet.ReadUInt32("Flags", i);

                creature.Type = packet.ReadByteE<CreatureType>("CreatureType");
                creature.Family = (CreatureFamily)packet.ReadInt32("CreatureFamily");
                packet.ReadSByte("Classification");
                response.Type = (int?)creature.Type ?? 0;
                response.Family = (int?)creature.Family ?? 0;

                for (var i = 0; i < 2; ++i)
                    packet.ReadUInt32("ProxyCreatureID", i);

                var displayCount = packet.ReadUInt32("DisplayCount");
                packet.ReadSingle("TotalProbability");
                for (var i = 0; i < displayCount && packet.Position + 12 <= packet.Length; ++i)
                {
                    CreatureTemplateModel model = new CreatureTemplateModel
                    {
                        CreatureID = (uint)entry.Key,
                        Idx = (uint)i
                    };
                    model.CreatureDisplayID = packet.ReadUInt32("CreatureDisplayID", i);
                    model.DisplayScale = packet.ReadSingle("Scale", i);
                    model.Probability = packet.ReadSingle("Probability", i);
                    response.Models.Add(model.CreatureDisplayID ?? 0);
                    Storage.CreatureTemplateModels.Add(model, packet.TimeSpan);
                }

                creature.HealthModifier = response.HpMod = packet.ReadSingle("HpMulti");
                creature.ManaModifier = response.ManaMod = packet.ReadSingle("ManaMulti");

                var questItemCount = packet.ReadUInt32("QuestItemCount");
                var questCurrencyCount = packet.ReadUInt32("QuestCurrencyCount");

                creature.MovementID = response.MovementId = (uint)packet.ReadInt32("CreatureMovementInfoID");
                packet.ReadInt32("HealthScalingExpansion");
                packet.ReadInt32("RequiredExpansion");
                packet.ReadInt32("VignetteID");
                creature.UnitClass = (uint)packet.ReadInt32E<Class>("UnitClass");
                packet.ReadInt32("CreatureDifficultyID");
                packet.ReadInt32("WidgetSetID");
                packet.ReadInt32("WidgetSetUnitConditionID");

                creature.SubName = response.Title = titleLen > 0 ? packet.ReadWoWString("Title", titleLen) : string.Empty;
                if (titleAltLen > 0)
                    packet.ReadWoWString("TitleAlt", titleAltLen);
                creature.IconName = response.IconName = cursorNameLen > 0 ? packet.ReadWoWString("CursorName", cursorNameLen) : string.Empty;

                for (uint i = 0; i < questItemCount && packet.Position + 4 <= packet.Length; ++i)
                {
                    CreatureTemplateQuestItem questItem = new CreatureTemplateQuestItem
                    {
                        CreatureEntry = (uint)entry.Key,
                        Idx = i,
                        ItemId = (uint)packet.ReadInt32<ItemId>("QuestItem", i)
                    };
                    questItem.DifficultyID = CoreParsers.MovementHandler.CurrentDifficultyID;
                    Storage.CreatureTemplateQuestItems.Add(questItem, packet.TimeSpan);
                    response.QuestItems.Add(questItem.ItemId ?? 0);
                }

                for (uint i = 0; i < questCurrencyCount && packet.Position + 4 <= packet.Length; ++i)
                    packet.ReadInt32("QuestCurrency", i);

                Storage.CreatureTemplates.Add(creature.Entry.Value, creature, packet.TimeSpan);
            }
        }
        // WoW Forever 1.60.1 SMSG_QUERY_QUEST_INFO_RESPONSE.
        //
        // 布局 = V12_1_0_69214 序列，但 Classic 1.60 客户端在类型之后多读“任务等级”、
        // 在 QuestPackageID 之后多读“最低等级”（即服务端 ClassicLevelType / ClassicQuestLevel /
        // ClassicMinLevel 三字段），其余字段顺序/变长段（RewardDisplaySpell / Objective /
        // TreasurePicker / ConditionalText / HouseRoom / HouseDecor / 尾部 bits+9 个字符串）与 V12 一致。
        // 18 个带数据样本 + 若干 hasData=false 样本全部精确消费至包尾。
        // 样本锚点：QuestID == Entry；XPMultiplier/MoneyMultiplier/ArtifactXPMultiplier
        // 恒为 f32 1.0；选项物品组 (1178,15)/(1177,5)/(2454,2) 等与奖励物品组交叉验证。
        [Parser(Opcode.SMSG_QUERY_QUEST_INFO_RESPONSE)]
        public static void HandleQuestQueryResponse(Packet packet)
        {
            packet.ReadInt32("Entry");

            var hasData = packet.ReadBit("Has Data");
            if (!hasData)
                return; // nothing to do

            var id = packet.ReadEntry("Quest ID");

            var quest = new QuestTemplate
            {
                ID = (uint)id.Key
            };

            // 11 个 int32 的顺序以服务端 `QuestDef.cpp` 填充 + `QuestPackets.cpp
            // QueryQuestInfoResponse::Write()` 为权威（Classic 1.60 在零售版基础上多了
            // “任务等级”与“最低等级”两个槽位，插在类型之后与 QuestPackageID 之后）：
            //   Info.QuestID, ClassicLevelType, ClassicQuestLevel, QuestPackageID,
            //   ClassicMinLevel, ContentTuningID, QuestSortID, QuestInfoID,
            //   SuggestedGroupNum, RewardNextQuest, RewardXPDifficulty
            // 旧实现把第 3~9 槽整段当作零售版顺序命名，导致值被挂到错名字上
            // （例如实测 QuestSortID 16593 被印成 SuggestedGroupNum），且多出两个假 Unk。
            quest.QuestType = packet.ReadInt32E<QuestType>("QuestType");
            packet.ReadInt32("ClassicQuestLevel");
            quest.QuestPackageID = (uint)packet.ReadInt32("QuestPackageID");
            packet.ReadInt32("ClassicMinLevel");
            quest.ContentTuningID = packet.ReadInt32("ContentTuningID");
            quest.QuestSortID = (QuestSort)packet.ReadInt32("QuestSortID");
            quest.QuestInfoID = packet.ReadInt32E<QuestInfo>("QuestInfoID");
            quest.SuggestedGroupNum = (uint)packet.ReadInt32("SuggestedGroupNum");
            quest.RewardNextQuest = (uint)packet.ReadInt32("RewardNextQuest");
            quest.RewardXPDifficulty = (uint)packet.ReadInt32("RewardXPDifficulty");

            quest.RewardXPMultiplier = packet.ReadSingle("RewardXPMultiplier");

            quest.RewardMoney = packet.ReadInt32("RewardMoney");
            quest.RewardMoneyDifficulty = (uint)packet.ReadInt32("RewardMoneyDifficulty");

            quest.RewardMoneyMultiplier = packet.ReadSingle("RewardMoneyMultiplier");

            quest.RewardBonusMoney = (uint)packet.ReadInt32("RewardBonusMoney");

            var rewardDisplaySpellCount = packet.ReadUInt32("RewardDisplaySpellCount");

            quest.RewardSpellWod = (uint)packet.ReadInt32("RewardSpell");
            quest.RewardHonorWod = (uint)packet.ReadInt32("RewardHonor");

            quest.RewardKillHonor = packet.ReadSingle("RewardKillHonor");

            quest.RewardFavor = packet.ReadInt32("RewardFavor");

            quest.RewardArtifactXPDifficulty = (uint)packet.ReadInt32("RewardArtifactXPDifficulty");
            quest.RewardArtifactXPMultiplier = packet.ReadSingle("RewardArtifactXPMultiplier");
            quest.RewardArtifactCategoryID = (uint)packet.ReadInt32("RewardArtifactCategoryID");

            quest.StartItem = (uint)packet.ReadInt32("StartItem");
            quest.Flags = packet.ReadUInt32E<QuestFlags>("Flags");
            quest.FlagsEx = packet.ReadUInt32E<QuestFlagsEx>("FlagsEx");
            quest.FlagsEx2 = packet.ReadUInt32E<QuestFlagsEx2>("FlagsEx2");
            quest.FlagsEx3 = packet.ReadUInt32E<QuestFlagsEx3>("FlagsEx3");

            quest.RewardItem = new uint?[4];
            quest.RewardAmount = new uint?[4];
            quest.ItemDrop = new uint?[4];
            quest.ItemDropQuantity = new uint?[4];
            for (var i = 0; i < 4; ++i)
            {
                quest.RewardItem[i] = (uint)packet.ReadInt32("RewardItems", i);
                quest.RewardAmount[i] = (uint)packet.ReadInt32("RewardAmount", i);
                quest.ItemDrop[i] = (uint)packet.ReadInt32("ItemDrop", i);
                quest.ItemDropQuantity[i] = (uint)packet.ReadInt32("ItemDropQuantity", i);
            }

            quest.RewardChoiceItemID = new uint?[6];
            quest.RewardChoiceItemQuantity = new uint?[6];
            quest.RewardChoiceItemDisplayID = new uint?[6];
            for (var i = 0; i < 6; ++i)
            {
                quest.RewardChoiceItemID[i] = (uint)packet.ReadInt32("RewardChoiceItemID", i);
                quest.RewardChoiceItemQuantity[i] = (uint)packet.ReadInt32("RewardChoiceItemQuantity", i);
                quest.RewardChoiceItemDisplayID[i] = (uint)packet.ReadInt32("RewardChoiceItemDisplayID", i);
            }

            quest.POIContinent = (uint)packet.ReadInt32("POIContinent");
            quest.POIx = packet.ReadSingle("POIx");
            quest.POIy = packet.ReadSingle("POIy");
            quest.POIPriorityWod = packet.ReadInt32("POIPriority");

            quest.RewardTitle = (uint)packet.ReadInt32("RewardTitle");
            quest.RewardArenaPoints = (uint)packet.ReadInt32("RewardArenaPoints");
            quest.RewardSkillLineID = (uint)packet.ReadInt32("RewardSkillLineID");
            quest.RewardNumSkillUps = (uint)packet.ReadInt32("RewardNumSkillUps");

            quest.QuestGiverPortrait = (uint)packet.ReadInt32("PortraitGiver");
            quest.PortraitGiverMount = (uint)packet.ReadInt32("PortraitGiverMount");
            quest.PortraitGiverModelSceneID = packet.ReadInt32("PortraitGiverModelSceneID");
            quest.QuestTurnInPortrait = (uint)packet.ReadInt32("PortraitTurnIn");

            quest.RewardFactionID = new uint?[5];
            quest.RewardFactionOverride = new int?[5];
            quest.RewardFactionValue = new int?[5];
            quest.RewardFactionCapIn = new int?[5];
            for (var i = 0; i < 5; ++i)
            {
                quest.RewardFactionID[i] = (uint)packet.ReadInt32("RewardFactionID", i);
                quest.RewardFactionValue[i] = packet.ReadInt32("RewardFactionValue", i);
                quest.RewardFactionOverride[i] = packet.ReadInt32("RewardFactionOverride", i);
                quest.RewardFactionCapIn[i] = packet.ReadInt32("RewardFactionCapIn", i);
            }

            quest.RewardFactionFlags = (uint)packet.ReadInt32("RewardFactionFlags");

            quest.RewardCurrencyID = new uint?[4];
            quest.RewardCurrencyCount = new uint?[4];
            for (var i = 0; i < 4; ++i)
            {
                quest.RewardCurrencyID[i] = (uint)packet.ReadInt32("RewardCurrencyID", i);
                quest.RewardCurrencyCount[i] = (uint)packet.ReadInt32("RewardCurrencyQty", i);
            }

            quest.SoundAccept = (uint)packet.ReadInt32("AcceptedSoundKitID");
            quest.SoundTurnIn = (uint)packet.ReadInt32("CompleteSoundKitID");

            quest.AreaGroupID = (uint)packet.ReadInt32("AreaGroupID");
            quest.TimeAllowed = packet.ReadInt64("TimeAllowed");

            var objectiveCount = packet.ReadUInt32("ObjectiveCount");
            quest.AllowableRacesWod = packet.ReadUInt32("RaceMask", 0);
            quest.AllowableRacesWod |= (ulong)packet.ReadUInt32("RaceMask", 1) << 32;
            var treasurePickerCount = packet.ReadUInt32();
            var nonDisplayableTreasurePickerCount = packet.ReadUInt32();
            quest.Expansion = packet.ReadInt32("Expansion");
            quest.ManagedWorldStateID = packet.ReadInt32("ManagedWorldStateID");
            quest.QuestSessionBonus = packet.ReadInt32("QuestSessionBonus");

            packet.ReadInt32("QuestGiverCreatureID");
            var conditionalQuestDescriptionCount = packet.ReadUInt32();
            var conditionalQuestCompletionLogCount = packet.ReadUInt32();

            var rewardHouseRoomCount = packet.ReadUInt32();
            var rewardHouseDecorCount = packet.ReadUInt32();

            for (uint i = 0; i < rewardDisplaySpellCount; ++i)
                V10_0_0_46181.Parsers.QueryHandler.ReadQuestCompleteDisplaySpell(packet, (uint)id.Key, i, i, "RewardDisplaySpell");

            for (uint i = 0; i < objectiveCount; ++i)
            {
                var objectiveId = packet.ReadEntry("Id", i);

                var questInfoObjective = new QuestObjective
                {
                    ID = (uint)objectiveId.Key,
                    QuestID = (uint)id.Key
                };

                questInfoObjective.Type = packet.ReadUInt32E<QuestRequirementType>("QuestRequirementType", i);
                questInfoObjective.StorageIndex = packet.ReadSByte("StorageIndex", i);
                questInfoObjective.Order = i;
                questInfoObjective.ObjectID = packet.ReadInt32("ObjectID", i);
                questInfoObjective.Amount = packet.ReadInt32("Amount", i);
                questInfoObjective.ConditionalAmount = packet.ReadInt32("ConditionalAmount", i);

                questInfoObjective.Flags = packet.ReadUInt32("Flags", i);
                questInfoObjective.Flags2 = packet.ReadUInt32("Flags2", i);
                questInfoObjective.ProgressBarWeight = packet.ReadSingle("ProgressBarWeight", i);

                var visualEffectsCount = packet.ReadInt32("VisualEffects", i);
                questInfoObjective.ParentObjectiveID = packet.ReadInt32("ParentObjectiveID", i);

                for (var j = 0; j < visualEffectsCount; ++j)
                {
                    QuestVisualEffect questVisualEffect = new QuestVisualEffect
                    {
                        ID = questInfoObjective.ID,
                        Index = (uint)j,
                        VisualEffect = packet.ReadInt32("VisualEffectId", i, j)
                    };

                    Storage.QuestVisualEffects.Add(questVisualEffect, packet.TimeSpan);
                }

                packet.ResetBitReader();

                var descriptionLength = packet.ReadBits(8);
                questInfoObjective.Visible = packet.ReadBit("Visible", i);

                questInfoObjective.Description = packet.ReadWoWString("Description", descriptionLength, i);

                if (ClientLocale.PacketLocale != LocaleConstant.enUS && questInfoObjective.Description != string.Empty)
                {
                    QuestObjectivesLocale localesQuestObjectives = new QuestObjectivesLocale
                    {
                        ID = (uint)objectiveId.Key,
                        QuestId = (uint)id.Key,
                        StorageIndex = questInfoObjective.StorageIndex,
                        Description = questInfoObjective.Description
                    };

                    Storage.LocalesQuestObjectives.Add(localesQuestObjectives, packet.TimeSpan);
                }

                Storage.QuestObjectives.Add((uint)questInfoObjective.ID, questInfoObjective, packet.TimeSpan);
            }

            for (var i = 0; i < treasurePickerCount; ++i)
            {
                Storage.QuestTreasurePickersStorage.Add(new QuestTreasurePickers
                {
                    QuestID = quest.ID,
                    TreasurePickerID = packet.ReadInt32("TreasurePickerID", i),
                    OrderIndex = i
                });
            }

            for (var i = 0; i < nonDisplayableTreasurePickerCount; ++i)
            {
                packet.ReadInt32("NonDisplayableTreasurePickerID", i);
            }

            for (var i = 0; i < conditionalQuestDescriptionCount; i++)
                V10_0_0_46181.Parsers.QuestHandler.ReadConditionalQuestText(packet, id.Key, i, ConditionalTextType.Description, i, "ConditionalDescriptionText");

            for (var i = 0; i < conditionalQuestCompletionLogCount; i++)
                V10_0_0_46181.Parsers.QuestHandler.ReadConditionalQuestText(packet, id.Key, i, ConditionalTextType.CompletionLog, i, "ConditionalCompletionLogText");

            for (var i = 0; i < rewardHouseRoomCount; ++i)
            {
                Storage.QuestRewardHouseRoomStorage.Add(new QuestRewardHouseRoom
                {
                    QuestID = quest.ID,
                    HouseRoomID = packet.ReadInt32("RewardHouseRoomID", i),
                    OrderIndex = i
                });
            }

            for (var i = 0; i < rewardHouseDecorCount; ++i)
            {
                Storage.QuestRewardHouseDecorStorage.Add(new QuestRewardHouseDecor
                {
                    QuestID = quest.ID,
                    HouseDecorID = packet.ReadInt32("RewardHouseDecorID", i),
                    OrderIndex = i
                });
            }

            packet.ResetBitReader();

            var logTitleLen = packet.ReadBits(9);
            var logDescriptionLen = packet.ReadBits(12);
            var questDescriptionLen = packet.ReadBits(12);
            var areaDescriptionLen = packet.ReadBits(9);
            var questGiverTextWindowLen = packet.ReadBits(10);
            var questGiverTargetNameLen = packet.ReadBits(8);
            var questTurnTextWindowLen = packet.ReadBits(10);
            var questTurnTargetNameLen = packet.ReadBits(8);
            var questCompletionLogLen = packet.ReadBits(11);
            packet.ReadBit("ReadyForTranslation");
            packet.ReadBit("ResetByScheduler");

            quest.LogTitle = packet.ReadWoWString("LogTitle", logTitleLen);
            quest.LogDescription = packet.ReadWoWString("LogDescription", logDescriptionLen);
            quest.QuestDescription = packet.ReadWoWString("QuestDescription", questDescriptionLen);
            quest.AreaDescription = packet.ReadWoWString("AreaDescription", areaDescriptionLen);
            quest.QuestGiverTextWindow = packet.ReadWoWString("PortraitGiverText", questGiverTextWindowLen);
            quest.QuestGiverTargetName = packet.ReadWoWString("PortraitGiverName", questGiverTargetNameLen);
            quest.QuestTurnTextWindow = packet.ReadWoWString("PortraitTurnInText", questTurnTextWindowLen);
            quest.QuestTurnTargetName = packet.ReadWoWString("PortraitTurnInName", questTurnTargetNameLen);
            quest.QuestCompletionLog = packet.ReadWoWString("QuestCompletionLog", questCompletionLogLen);

            ObjectName objectName = new ObjectName
            {
                ObjectType = StoreNameType.Quest,
                ID = (int?)quest.ID,
                Name = quest.LogTitle
            };
            Storage.ObjectNames.Add(objectName, packet.TimeSpan);

            if (ClientLocale.PacketLocale != LocaleConstant.enUS)
            {
                LocalesQuest localesQuest = new LocalesQuest
                {
                    ID = (uint)id.Key,
                    LogTitle = quest.LogTitle,
                    LogDescription = quest.LogDescription,
                    QuestDescription = quest.QuestDescription,
                    AreaDescription = quest.AreaDescription,
                    PortraitGiverText = quest.QuestGiverTextWindow,
                    PortraitGiverName = quest.QuestGiverTargetName,
                    PortraitTurnInText = quest.QuestTurnTextWindow,
                    PortraitTurnInName = quest.QuestTurnTargetName,
                    QuestCompletionLog = quest.QuestCompletionLog
                };

                Storage.LocalesQuests.Add(localesQuest, packet.TimeSpan);
            }

            Storage.QuestTemplates.Add(quest, packet.TimeSpan);
        }

        // WoW Forever 1.60.1 SMSG_QUERY_PLAYER_NAMES_RESPONSE（NameCache 批量查询）。
        //
        // V9 的 ReadNameCacheLookupResult → V8 ReadPlayerGuidLookupData 结构与 Forever 不符
        // （Forever 名字拆 Name/Surname 两段放尾部、位布局不同）。结构以服务端
        // TrinityCoreForever `QueryPackets.cpp operator<<(ByteBuffer&, PlayerGuidLookupData const&)`
        // 为权威，并与抓包位级对照（四个 dump 共 110 个样本精确消费至包尾）：
        //
        //   u32 Count
        //   每条目 NameCacheLookupResult:
        //     [u8 Result][PackedGuid128 Player]
        //     [bit HasPlayerGuidLookupData][bit HasGuildGuidLookupData][bit HasHouseGuidLookupData]
        //     若 hasPlayer（位段恰好 60 bit + 4 位 FlushBits 补零 = 8 字节）:
        //       bits(1) IsDeleted, bits(6) NameLength, bits(9) SurnameLength,
        //       bits(9) UnusedNameLength（服务端写 Bits<9>(0)，即一个恒空的第三段名）,
        //       5×bits(7) DeclinedNameLength, bits(4) FlushBits 补零位
        //       5× WoWString 变格名（俄语等，按 DeclinedNameLength）
        //       PackedGuid128 AccountID, BnetAccountID, GuidActual（= 条目 Player，验证锚点）
        //       u64 GuildClubMemberID, u32 VirtualRealmAddress
        //       u8 Race, u8 Gender, u8 Class, u8 Level, u8 PvpFaction, i32 TimerunningSeasonID
        //       WoWString Name(6bit 长度) + WoWString Surname(9bit 长度)  ← 全名 = Name+Surname
        //         （如 "Afk"+"Klos" = "AfkKlos"，长度按 UTF-8 字节计）
        //     若 hasGuild（样本恒 0，按服务端 GuildGuidLookupData 布局兜底）:
        //       ResetBitReader + u32 + guid128 + bits(7) + string
        //     若 hasHouse（样本恒 0，按服务端 HouseLookupData 布局兜底）:
        //       ResetBitReader + guid128 + bits(8) + string
        [Parser(Opcode.SMSG_QUERY_PLAYER_NAMES_RESPONSE)]
        public static void HandleQueryPlayerNamesResponse(Packet packet)
        {
            var responses = packet.Holder.QueryPlayerNameResponse = new PacketQueryPlayerNameResponseWrapper();

            var count = packet.ReadUInt32("Count");
            for (var i = 0; i < count; ++i)
                responses.Responses.Add(ReadForeverNameCacheLookupResult(packet, i));
        }

        public static PacketQueryPlayerNameResponse ReadForeverNameCacheLookupResult(Packet packet, params object[] idx)
        {
            var response = new PacketQueryPlayerNameResponse();

            packet.ResetBitReader();
            packet.ReadByte("Result", idx);
            response.PlayerGuid = packet.ReadPackedGuid128("Player", idx);

            var hasPlayerGuidLookupData = packet.ReadBit("HasPlayerGuidLookupData", idx);
            var hasGuildGuidLookupData = packet.ReadBit("HasGuildGuidLookupData", idx);
            var hasHouseGuidLookupData = packet.ReadBit("HasHouseGuidLookupData", idx);

            if (hasPlayerGuidLookupData)
            {
                packet.ResetBitReader();
                packet.ReadBit("IsDeleted", idx);
                var name1Len = (int)packet.ReadBits("NameLength", 6, idx);
                var name2Len = (int)packet.ReadBits("SurnameLength", 9, idx);
                packet.ReadBits("UnusedNameLength", 9, idx);

                var declinedLen = new int[5];
                for (var j = 0; j < 5; ++j)
                    declinedLen[j] = (int)packet.ReadBits("DeclinedNameLength", 7, j, idx);

                // SizedString::Data 写前会 FlushBits，这里消费掉本字节剩余的 4 个补零位
                packet.ReadBits("FlushBits", 4, idx);

                for (var j = 0; j < 5; ++j)
                    packet.ReadWoWString("Name Declined", declinedLen[j], j, idx);

                packet.ReadPackedGuid128("AccountID", idx);
                packet.ReadPackedGuid128("BnetAccountID", idx);
                packet.ReadPackedGuid128("Player Guid", idx);

                packet.ReadUInt64("GuildClubMemberID", idx);
                packet.ReadUInt32("VirtualRealmAddress", idx);

                response.Race = (uint)packet.ReadByteE<Race>("Race", idx);
                response.Gender = (uint)packet.ReadByteE<Gender>("Gender", idx);
                response.Class = (uint)packet.ReadByteE<Class>("Class", idx);
                response.Level = packet.ReadByte("Level", idx);
                packet.ReadByte("PvpFaction", idx);
                packet.ReadInt32("TimerunningSeasonID", idx);

                var name1 = packet.ReadWoWString("Name", name1Len, idx);
                var name2 = packet.ReadWoWString("Surname", name2Len, idx);
                response.PlayerName = name1 + name2;
                response.HasData = true;
            }

            if (hasGuildGuidLookupData)
            {
                packet.ResetBitReader();
                packet.ReadUInt32("VirtualRealmAddress", idx, "GuildGuidLookupData");
                packet.ReadPackedGuid128("Guid", idx, "GuildGuidLookupData");
                var length = packet.ReadBits("NameLength", 7, idx, "GuildGuidLookupData");
                packet.ReadWoWString("Name", length, idx, "GuildGuidLookupData");
            }

            if (hasHouseGuidLookupData)
            {
                packet.ResetBitReader();
                packet.ReadPackedGuid128("Guid", idx, "HouseGuidLookupData");
                var length = packet.ReadBits("NameLength", 8, idx, "HouseGuidLookupData");
                packet.ReadWoWString("Name", length, idx, "HouseGuidLookupData");
            }

            return response;
        }
    }
}
