# -*- coding: utf-8 -*-
"""按 TitanReforgeSource 的 UpdateFields.h / UpdateFields.cpp 校正 3.80.2 的
ReadCreateUnitData、ReadCreateUnitChannel、ReadCreateVisibleItem。
字段顺序/宽度差异逐条列在注释里，全部有服务端源码为据。"""
import io

PATH = r"WowPacketParserModule.V3_80_2_69137/Parsers/UpdateFieldsHandler553.cs"
s = io.open(PATH, encoding="utf-8-sig", newline="").read().replace("\r\n", "\n")

R = []

# 先剥掉上一轮加的 UnitData 位置探针（DBGU），否则锚点对不上
s = "\n".join(l for l in s.split("\n") if "DBGU" not in l)


def rep(old, new, cnt=1):
    global s
    assert s.count(old) == cnt, (s.count(old), old[:120])
    s = s.replace(old, new)
    R.append(old[:60])


# ---------------------------------------------------------------- UnitChannel
rep('''            var data = new UnitChannel();
            packet.ResetBitReader();
            data.SpellID = packet.ReadInt32("SpellID", indexes);
            data.SpellXSpellVisualID = packet.ReadInt32("SpellXSpellVisualID", indexes);
            data.StartTimeMs = packet.ReadUInt32("StartTimeMs", indexes);
            data.Duration = packet.ReadUInt32("Duration", indexes);
            return data;''',
    '''            var data = new UnitChannel();
            packet.ResetBitReader();
            data.SpellID = packet.ReadInt32("SpellID", indexes);
            data.SpellXSpellVisualID = packet.ReadInt32("SpellXSpellVisualID", indexes);
            // 依据 UpdateFields.h: struct UnitChannel { int32 SpellID; int32 SpellXSpellVisualID; }
            // 只有 2 个 int32 = 8 字节。旧生成代码多读了 StartTimeMs / Duration（+8 字节），
            // 让 UnitData 从这里开始整体后移 8 字节（实测 create 里 Level/FactionTemplate 全靠巧合才对上）。
            return data;''', 2)

# ---------------------------------------------------------------- VisibleItem
rep('''            var data = new VisibleItem();
            packet.ResetBitReader();
            data.ItemID = packet.ReadInt32("ItemID", indexes);
            data.SecondaryItemModifiedAppearanceID = packet.ReadInt32("SecondaryItemModifiedAppearanceID", indexes);
            data.ConditionalItemAppearanceID = packet.ReadInt32("ConditionalItemAppearanceID", indexes);
            data.ItemAppearanceModID = packet.ReadUInt16("ItemAppearanceModID", indexes);
            data.ItemVisual = packet.ReadUInt16("ItemVisual", indexes);
            return data;''',
    '''            var data = new VisibleItem();
            packet.ResetBitReader();
            data.ItemID = packet.ReadInt32("ItemID", indexes);
            // 依据 UpdateFields.h: struct VisibleItem : HasChangesMask<4>
            //   { int32 ItemID; uint16 ItemAppearanceModID; uint16 ItemVisual; } = 8 字节。
            // 旧生成代码多读了 SecondaryItemModifiedAppearanceID / ConditionalItemAppearanceID（+8 字节）。
            data.ItemAppearanceModID = packet.ReadUInt16("ItemAppearanceModID", indexes);
            data.ItemVisual = packet.ReadUInt16("ItemVisual", indexes);
            return data;''')

# ------------------------------------------------- UnitData: scaling 段
rep('''            data.ScalingFactionGroup = packet.ReadByte("ScalingFactionGroup", indexes);
            data.FactionTemplate = packet.ReadInt32("FactionTemplate", indexes);''',
    '''            // 依据 UpdateFields.h（UnitData 段）：
            //   UpdateField<int32, 32, 37> ScalingFactionGroup;
            //   UpdateField<int32, 32, 38> ScalingHealthItemLevelCurveID;
            //   UpdateField<int32, 32, 39> ScalingDamageItemLevelCurveID;
            // 三个都是 int32；旧生成代码把 ScalingFactionGroup 当 1 字节读，且漏掉后两个 →
            // 从 FactionTemplate 起整体前移 11 字节。
            data.ScalingFactionGroup = (byte)packet.ReadInt32("ScalingFactionGroup", indexes);
            packet.ReadInt32("ScalingHealthItemLevelCurveID", indexes);
            packet.ReadInt32("ScalingDamageItemLevelCurveID", indexes);
            data.FactionTemplate = packet.ReadInt32("FactionTemplate", indexes);''')

# ------------------------------------------------- UnitData: Flags4 / AttackRoundBaseTime
rep('''            data.Flags3 = packet.ReadUInt32("Flags3", indexes);
            data.Flags4 = packet.ReadUInt32("Flags4", indexes);
            data.AuraState = packet.ReadUInt32("AuraState", indexes);
            for (var i = 0; i < 3; ++i)
            {
                data.AttackRoundBaseTime[i] = packet.ReadUInt32("AttackRoundBaseTime", indexes, i);
            }''',
    '''            data.Flags3 = packet.ReadUInt32("Flags3", indexes);
            // 头文件 UnitData 只有 Flags / Flags2 / Flags3（无 Flags4），
            // 且 AttackRoundBaseTime 是 UpdateFieldArray<uint32, 2, 171, 172> → 2 项，不是 3 项。
            data.AuraState = packet.ReadUInt32("AuraState", indexes);
            for (var i = 0; i < 2; ++i)
            {
                data.AttackRoundBaseTime[i] = packet.ReadUInt32("AttackRoundBaseTime", indexes, i);
            }''')

# ------------------------------------------------- UnitData: 抗性 / 法耗顺序
rep('''            for (var i = 0; i < 7; ++i)
            {
                data.ResistanceBuffModsPositive[i] = packet.ReadInt32("ResistanceBuffModsPositive", indexes, i);
                data.ResistanceBuffModsNegative[i] = packet.ReadInt32("ResistanceBuffModsNegative", indexes, i);
            }
            if ((flags & UpdateFieldFlag.Owner) != UpdateFieldFlag.None)
            {
                for (var i = 0; i < 7; ++i)
                {
                    data.PowerCostModifier[i] = packet.ReadInt32("PowerCostModifier", indexes, i);
                    data.PowerCostMultiplier[i] = packet.ReadSingle("PowerCostMultiplier", indexes, i);
                }
            }''',
    '''            // 依据 UnitData::WriteCreate 的顺序：Resistances([Owner|Empath]) →
            // PowerCostModifier/PowerCostMultiplier([Owner]) → ResistanceBuffModsPositive/Negative(全部)。
            // 旧生成代码把后两组写反了（总字节数相同，但 Owner 视角下数值全错位）。
            if ((flags & UpdateFieldFlag.Owner) != UpdateFieldFlag.None)
            {
                for (var i = 0; i < 7; ++i)
                {
                    data.PowerCostModifier[i] = packet.ReadInt32("PowerCostModifier", indexes, i);
                    data.PowerCostMultiplier[i] = packet.ReadSingle("PowerCostMultiplier", indexes, i);
                }
            }
            for (var i = 0; i < 7; ++i)
            {
                data.ResistanceBuffModsPositive[i] = packet.ReadInt32("ResistanceBuffModsPositive", indexes, i);
                data.ResistanceBuffModsNegative[i] = packet.ReadInt32("ResistanceBuffModsNegative", indexes, i);
            }''')

# ------------------------------------------------- UnitData: MaxHealthModifier 归位
rep('''                data.MaxRangedDamage = packet.ReadSingle("MaxRangedDamage", indexes);
            }
            data.MaxHealthModifier = packet.ReadSingle("MaxHealthModifier", indexes);
            data.HoverHeight = packet.ReadSingle("HoverHeight", indexes);''',
    '''                data.MaxRangedDamage = packet.ReadSingle("MaxRangedDamage", indexes);
                // 头文件里 MaxHealthModifier 属于 [Owner] 段，旧生成代码漏在外面
                data.MaxHealthModifier = packet.ReadSingle("MaxHealthModifier", indexes);
            }
            data.HoverHeight = packet.ReadSingle("HoverHeight", indexes);''')

# ------------------------------------------------- UnitData: 去掉 Drive/Silenced/Field_2F0/2F4
rep('''            data.GlideEventSpeedDivisor = packet.ReadSingle("GlideEventSpeedDivisor", indexes);
            data.DriveCapabilityID = packet.ReadInt32("DriveCapabilityID", indexes);
            data.SilencedSchoolMask = packet.ReadUInt32("SilencedSchoolMask", indexes);
            data.CurrentAreaID = packet.ReadUInt32("CurrentAreaID", indexes);''',
    '''            data.GlideEventSpeedDivisor = packet.ReadSingle("GlideEventSpeedDivisor", indexes);
            // 头文件 UnitData 在 GlideEventSpeedDivisor 之后直接是 CurrentAreaID，
            // 没有 DriveCapabilityID / SilencedSchoolMask（共 +8 字节的错读）。
            data.CurrentAreaID = packet.ReadUInt32("CurrentAreaID", indexes);''')

rep('''                data.ComboTarget = packet.ReadPackedGuid128("ComboTarget", indexes);
            }
            data.Field_2F0 = packet.ReadSingle("Field_2F0", indexes);
            data.Field_2F4 = packet.ReadSingle("Field_2F4", indexes);

            for (var i = 0; i < data.PassiveSpells.Count; ++i)''',
    '''                data.ComboTarget = packet.ReadPackedGuid128("ComboTarget", indexes);
            }
            // 头文件 UnitData 在 ComboTarget 之后直接就是动态数组，没有 Field_2F0 / Field_2F4。
            for (var i = 0; i < data.PassiveSpells.Count; ++i)''')

# ------------------------------------------------- UnitData: 去掉 AssistActionData
rep('''            hasAssistActionData = packet.ReadBit("HasAssistActionData", indexes);
            if (hasAssistActionData)
            {
                data.AssistActionData = ReadCreateUnitAssistActionData(packet, indexes, "AssistActionData");
            }
            return data;''',
    '''            // 3.80.2 的 UnitData 没有 AssistActionData（那是 11.x 的东西），
            // ReadBit 会白吃 1 字节并让后续结构整体错位。
            return data;''')

io.open(PATH, "w", encoding="utf-8-sig", newline="\r\n").write(s)
print("patched", len(R))
