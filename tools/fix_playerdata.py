# -*- coding: utf-8 -*-
"""按 TitanReforgeSource 的 UpdateFields.cpp::WriteCreate 重写 3.80.2 的
ReadCreatePlayerData / ReadCreateQuestLog / ReadCreateVisibleItem，
并把 ReadUpdatePlayerData 的掩码块数从 5 改成头文件的 4（HasChangesMask<108>）。"""
import io, re, sys

PATH = r"WowPacketParserModule.V3_80_2_69137/Parsers/UpdateFieldsHandler553.cs"
src = io.open(PATH, encoding="utf-8-sig", newline="").read().replace("\r\n", "\n")


def replace_method(text, signature_start, new_body):
    """把以 signature_start 开头的方法整体替换为 new_body（保留缩进）。"""
    i = text.index(signature_start)
    # 从 signature_start 起找到方法结束：匹配到该行缩进层级的第一个单独 '        }'
    depth = 0
    j = text.index("{", i)
    k = j
    while True:
        if text[k] == "{":
            depth += 1
        elif text[k] == "}":
            depth -= 1
            if depth == 0:
                break
        k += 1
    end = k + 1
    return text[:i] + new_body.strip("\n") + text[end:]


QUESTLOG = '''
        public static IQuestLog ReadCreateQuestLog(Packet packet, params object[] indexes)
        {
            // 依据：UpdateFields.h  struct QuestLog : HasChangesMask<29>  与
            //       UpdateFields.cpp void QuestLog::WriteCreate(...)
            //   EndTime(int64) + QuestID(int32) + StateFlags(uint32) + 24 x ObjectiveProgress(uint16)
            //   合计 8 + 4 + 4 + 48 = 64 字节。
            // 旧生成代码（来自 5.5.0 国际服）顺序为 QuestID/StateFlags(u16)/24x(i16)/EndTime/
            // ObjectiveFlags，合计 66 字节，每个 QuestLog 多 2 字节，25 个就偏 50 字节，
            // 直接导致 PlayerData 的 CreateObject 崩掉（DynamicUpdateField.Resize 天文数字）。
            var data = new QuestLog();
            packet.ResetBitReader();
            data.EndTime = packet.ReadInt64("EndTime", indexes);
            data.QuestID = packet.ReadInt32("QuestID", indexes);
            data.StateFlags = packet.ReadUInt32("StateFlags", indexes);
            for (var i = 0; i < 24; ++i)
            {
                data.ObjectiveProgress[i] = packet.ReadInt16("ObjectiveProgress", indexes, i);
            }
            return data;
        }
'''

VISIBLEITEM = '''
        public static IVisibleItem ReadCreateVisibleItem(Packet packet, params object[] indexes)
        {
            // 依据：UpdateFields.h  struct VisibleItem : HasChangesMask<4>  与
            //       UpdateFields.cpp void VisibleItem::WriteCreate(...)
            //   ItemID(int32) + ItemAppearanceModID(uint16) + ItemVisual(uint16) = 8 字节。
            // 旧生成代码多写了 SecondaryItemModifiedAppearanceID / ConditionalItemAppearanceID
            // 两个 int32（16 字节），19 个 VisibleItem 多 152 字节。
            var data = new VisibleItem();
            packet.ResetBitReader();
            data.ItemID = packet.ReadInt32("ItemID", indexes);
            data.ItemAppearanceModID = packet.ReadUInt16("ItemAppearanceModID", indexes);
            data.ItemVisual = packet.ReadUInt16("ItemVisual", indexes);
            return data;
        }
'''

PLAYERCREATE = '''
        public override IPlayerData ReadCreatePlayerData(Packet packet, UpdateFieldFlag flags, params object[] indexes)
        {
            // 权威依据：TitanReforgeSource/src/server/game/Entities/Object/Updates/UpdateFields.cpp
            //   void PlayerData::WriteCreate(...)
            // CreateObject 走的是 WriteCreate：无掩码，纯「声明顺序 + 结构体展开 + 动态数组先写 size」。
            // 旧生成代码来自 5.5.0 国际服，多出 BnetAccount(位置错)/GuildClubMemberID/
            // CurrentCombatTraitConfigSubTreeID/ForcedReactions/Field_13C/Field_140/PersonalTabard/
            // PetNames/Name/DeclinedNames/LeaverInfo/HasLevelLink，少 DungeonScore，整段错位。
            var data = new PlayerData();
            packet.ResetBitReader();
            data.DuelArbiter = packet.ReadPackedGuid128("DuelArbiter", indexes);
            data.WowAccount = packet.ReadPackedGuid128("WowAccount", indexes);
            data.LootTargetGUID = packet.ReadPackedGuid128("LootTargetGUID", indexes);
            data.PlayerFlags = packet.ReadUInt32("PlayerFlags", indexes);
            data.PlayerFlagsEx = packet.ReadUInt32("PlayerFlagsEx", indexes);
            data.GuildRankID = packet.ReadUInt32("GuildRankID", indexes);
            data.GuildDeleteDate = packet.ReadUInt32("GuildDeleteDate", indexes);
            data.GuildLevel = packet.ReadInt32("GuildLevel", indexes);
            data.Customizations.Resize(packet.ReadUInt32());
            for (var i = 0; i < 2; ++i)
            {
                data.PartyType[i] = packet.ReadByte("PartyType", indexes, i);
            }
            data.NumBankSlots = packet.ReadByte("NumBankSlots", indexes);
            data.NativeSex = packet.ReadByte("NativeSex", indexes);
            data.Inebriation = packet.ReadByte("Inebriation", indexes);
            data.PvpTitle = packet.ReadByte("PvpTitle", indexes);
            data.ArenaFaction = packet.ReadByte("ArenaFaction", indexes);
            data.PvpRank = packet.ReadByte("PvpRank", indexes);
            data.Field_88 = packet.ReadInt32("Field_88", indexes);
            data.DuelTeam = packet.ReadUInt32("DuelTeam", indexes);
            data.GuildTimeStamp = packet.ReadInt32("GuildTimeStamp", indexes);
            if ((flags & UpdateFieldFlag.PartyMember) != UpdateFieldFlag.None)
            {
                for (var i = 0; i < 25; ++i)
                {
                    data.QuestLog[i] = ReadCreateQuestLog(packet, indexes, "QuestLog", i);
                }
            }
            for (var i = 0; i < 19; ++i)
            {
                data.VisibleItems[i] = ReadCreateVisibleItem(packet, indexes, "VisibleItems", i);
            }
            data.PlayerTitle = packet.ReadInt32("PlayerTitle", indexes);
            data.FakeInebriation = packet.ReadInt32("FakeInebriation", indexes);
            data.VirtualPlayerRealm = packet.ReadUInt32("VirtualPlayerRealm", indexes);
            data.CurrentSpecID = packet.ReadUInt32("CurrentSpecID", indexes);
            data.TaxiMountAnimKitID = packet.ReadInt32("TaxiMountAnimKitID", indexes);
            for (var i = 0; i < 6; ++i)
            {
                data.AvgItemLevel[i] = packet.ReadSingle("AvgItemLevel", indexes, i);
            }
            data.CurrentBattlePetBreedQuality = packet.ReadByte("CurrentBattlePetBreedQuality", indexes);
            data.HonorLevel = packet.ReadInt32("HonorLevel", indexes);
            data.LogoutTime = packet.ReadInt64("LogoutTime", indexes);
            data.ArenaCooldowns.Resize(packet.ReadUInt32());
            data.CurrentBattlePetSpeciesID = packet.ReadInt32("CurrentBattlePetSpeciesID", indexes);
            data.BnetAccount = packet.ReadPackedGuid128("BnetAccount", indexes);
            data.VisualItemReplacements.Resize(packet.ReadUInt32());
            for (var i = 0; i < 19; ++i)
            {
                data.Field_3120[i] = packet.ReadUInt32("Field_3120", indexes, i);
            }
            for (var i = 0; i < data.Customizations.Count; ++i)
            {
                data.Customizations[i] = ReadCreateChrCustomizationChoice(packet, indexes, "Customizations", i);
            }
            for (var i = 0; i < data.ArenaCooldowns.Count; ++i)
            {
                data.ArenaCooldowns[i] = ReadCreateArenaCooldown(packet, indexes, "ArenaCooldowns", i);
            }
            for (var i = 0; i < data.VisualItemReplacements.Count; ++i)
            {
                data.VisualItemReplacements[i] = packet.ReadInt32("VisualItemReplacements", indexes, i);
            }
            Substructures.MythicPlusHandler.ReadDungeonScoreSummary(packet, indexes, "DungeonScore");
            return data;
        }
'''

src = replace_method(src, "public static IQuestLog ReadCreateQuestLog(", QUESTLOG)
src = replace_method(src, "public static IVisibleItem ReadCreateVisibleItem(", VISIBLEITEM)
src = replace_method(src, "public override IPlayerData ReadCreatePlayerData(", PLAYERCREATE)

# PlayerData 的变更掩码：HasChangesMask<108> -> 4 个 32bit 块（不是 5）
old = """            var rawChangesMask = new int[5];
            var rawMaskMask = new int[1];
            rawMaskMask[0] = (int)packet.ReadBits(5);
            var maskMask = new BitArray(rawMaskMask);
            for (var i = 0; i < 5; ++i)"""
new = """            // 依据 UpdateFields.h: struct PlayerData : HasChangesMask<108> 与
            //     UpdateFields.cpp: data.WriteBits(changesMask.GetBlocksMask(0), 4);
            //     for (uint32 i = 0; i < 4; ++i) if (changesMask.GetBlock(i)) data.WriteBits(..., 32);
            // 即「4 bit 块掩码 + 最多 4 个 32bit 块」。旧代码按 5 个块读，多读 1 个块 = 4 字节。
            var rawChangesMask = new int[4];
            var rawMaskMask = new int[1];
            rawMaskMask[0] = (int)packet.ReadBits(4);
            var maskMask = new BitArray(rawMaskMask);
            for (var i = 0; i < 4; ++i)"""
assert src.count(old) == 1, src.count(old)
src = src.replace(old, new)

io.open(PATH, "w", encoding="utf-8-sig", newline="\r\n").write(src)
print("ok")
