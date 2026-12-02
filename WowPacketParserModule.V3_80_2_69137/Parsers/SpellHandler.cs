using System;
using System.Collections.Generic;
using System.Linq;
using WowPacketParser.DBC;
using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.PacketStructures;
using WowPacketParser.Parsing;
using WowPacketParser.Proto;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;
using CoreParsers = WowPacketParser.Parsing.Parsers;

namespace WowPacketParserModule.V3_80_2_69137.Parsers
{
    public static class SpellHandler
    {
        public static void ReadSpellCastLogData(Packet packet, params object[] idx)
        {
            packet.ReadInt64("Health", idx);
            packet.ReadInt32("AttackPower", idx);
            packet.ReadInt32("SpellPower", idx);
            packet.ReadInt32("Armor", idx);
            packet.ReadInt32("Unknown_1105_1", idx);
            packet.ReadInt32("Unknown_1105_2", idx);

            packet.ResetBitReader();

            var spellLogPowerDataCount = packet.ReadBits("SpellLogPowerData", 9, idx);

            // SpellLogPowerData
            for (var i = 0; i < spellLogPowerDataCount; ++i)
            {
                packet.ReadByteE<PowerType>("PowerType", idx, i);
                packet.ReadInt32("Amount", idx, i);
                packet.ReadInt32("Cost", idx, i);
            }
        }

        public static void ReadTalentGroupInfo(Packet packet, params object[] idx)
        {
            packet.ReadInt32("SpecId", idx);

            var talentIDsCount = packet.ReadUInt32("TalentIDsCount", idx);
            var pvpTalentIDsCount = packet.ReadUInt32("PvPTalentIDsCount", idx);
            var glyphCount = packet.ReadUInt32("GlyphCount", idx);

            for (var i = 0; i < talentIDsCount; ++i)
                packet.ReadUInt16("TalentID", idx, i);

            for (var i = 0; i < pvpTalentIDsCount; ++i)
            {
                packet.ReadUInt16("PvPTalentID", idx, i);
                packet.ReadByte("Slot", idx, i);
            }

            for (var i = 0; i < glyphCount; ++i)
                packet.ReadUInt32("GlyphID", idx, i);
        }

        public static void ReadTalentInfoUpdate(Packet packet, params object[] idx)
        {
            packet.ReadByte("ActiveGroup", idx);
            packet.ReadInt32("PrimarySpecialization", idx);

            var talentGroupsCount = packet.ReadUInt32("TalentGroupsCount", idx);
            for (var i = 0; i < talentGroupsCount; ++i)
                ReadTalentGroupInfo(packet, idx, "TalentGroupsCount", i);
        }

        public static void ReadTalentInfoUpdateClassic(Packet packet, params object[] idx)
        {
            packet.ReadUInt32("UnspentTalentPoints", idx);

            // This is always 0 or 1 (index)
            // Random values if IsPetTalents (probably uninitialized on serverside)
            packet.ReadByte("ActiveSpecGroup", idx);
            var specCount = packet.ReadUInt32("SpecCount", idx);

            for (var i = 0; i < specCount; ++i)
            {
                packet.ReadByte("TalentCount", idx, i);                     // Blizzard doing blizzard things
                var talentCount = packet.ReadUInt32("TalentCount", idx, i); // Blizzard doing blizzard things
                packet.ReadByte("GlyphCount", idx, i);                      // Blizzard doing blizzard things - Random values if IsPetTalents (probably uninitialized on serverside)
                var glyphCount = packet.ReadUInt32("GlyphCount", idx, i);   // Blizzard doing blizzard things
                // This is 0 (without dualspec learnt) and 1 or 2 with dualspec learnt
                // SpecID 0 and 1 = Index 0 (SpecGroup)
                // SpecID 2 = Index 1 (SpecGroup)
                packet.ReadByte("SpecID", idx, i);
                packet.ReadUInt32("PrimarySpecialization", idx, i);

                for (var j = 0; j < talentCount; ++j)
                {
                    packet.ReadUInt32("TalentID", idx, i, "TalentInfo", j);
                    packet.ReadUInt32("Rank", idx, i, "TalentInfo", j);
                }

                for (var k = 0; k < glyphCount; ++k)
                {
                    packet.ReadUInt16("Glyph", idx, i, "GlyphInfo", k);
                }
            }

            packet.ReadBit("IsPetTalents", idx);
        }

        public static void ReadPetFlags(Packet packet, params object[] idx)
        {
            packet.ReadByteE<CommandState>("CommandState");
            packet.ReadByte("Flag");
            packet.ReadByteE<ReactState>("ReactState");
        }

        public static (uint slot, uint spellID) ReadPetAction(Packet packet, params object[] indexes)
        {
            var action = packet.ReadUInt32();
            byte hibyte = (byte)(action >> 24);

            var value = action & 0x00FFFFFF;
            var type = hibyte & 0x3F;
            var flags = hibyte & 0xC0; // only spells

            switch (type)
            {
                case 0:
                {
                    packet.AddLine("Empty", indexes);
                    break;
                }
                case 1:
                {
                    packet.AddValue("SpellID", StoreGetters.GetName(StoreNameType.Spell, (int)value), indexes);
                    packet.AddValue("Flags", (SpellActionFlags)flags, indexes);
                    break;
                }
                case 6:
                {
                    packet.AddValue("ReactState", (ReactState)value, indexes);
                    break;
                }
                case 7:
                {
                    packet.AddValue("CommandState", (CommandState)value, indexes);
                    break;
                }
                default:
                {
                    packet.AddLine("Reserved", indexes);
                    break;
                }
            }

            return (hibyte, value);
        }

        public static void ReadPetSpellCooldownData(Packet packet, params object[] idx)
        {
            packet.ReadInt32("SpellID", idx);
            packet.ReadInt32("Duration", idx);
            packet.ReadInt32("CategoryDuration", idx);
            packet.ReadSingle("ModRate", idx);
            packet.ReadInt16("Category", idx);
        }

        public static void ReadPetSpellHistoryData(Packet packet, params object[] idx)
        {
            packet.ReadInt32("CategoryID", idx);
            packet.ReadInt32("RecoveryTime", idx);
            packet.ReadSingle("ChargeModRate", idx);
            packet.ReadSByte("ConsumedCharges", idx);
        }

        public static void ReadMissileTrajectoryResult(Packet packet, params object[] idx)
        {
            packet.ReadUInt32("TravelTime", idx);
            packet.ReadSingle("Pitch", idx);
        }

        public static void ReadCreatureImmunities(Packet packet, params object[] idx)
        {
            packet.ReadUInt32("School", idx);
            packet.ReadUInt32("Value", idx);
        }

        public static void ReadSpellHealPrediction(Packet packet, params object[] idx)
        {
            // 泰坦重铸服务端（SpellPackets.cpp operator<<(SpellHealPrediction)）写出顺序：
            //   Points(int32) → Type(uint8) → BeaconGUID
            // 注意 BeaconGUID 在这里**只写 1 字节掩码**（不是 ReadPackedGuid128 的 low+high 双掩码）。
            // 判据：356 个 SMSG_SPELL_GO 逐包实测，若按双掩码读（2 字节）位段整体后移 1 字节，
            //   解出的 MissStatusCount 变成 256 这种非法值、Target 位段 NameLen 读出 44 导致越界；
            //   按单掩码读则 MissStatusCount 稳定为 1（345/356），Target.Flags 落在 0 / 0x800 两个合法值。
            packet.ReadInt32("Points", idx);
            packet.ReadByte("Type", idx);

            // 单掩码 packed guid（8 字节低半部）：先读 1 字节掩码，再按置位顺序读数据字节。
            var beaconMask = packet.ReadByte("BeaconGUIDMask", idx);
            var beaconLow = 0UL;
            for (var i = 0; i < 8; ++i)
                if ((beaconMask & (1 << i)) != 0)
                    beaconLow |= (ulong)packet.ReadByte() << (i * 8);

            packet.AddValue("BeaconGUIDLow", beaconLow, idx);
        }

        public static Vector3 ReadLocation(Packet packet, params object[] idx)
        {
            packet.ReadPackedGuid128("Transport", idx);
            return packet.ReadVector3("Location", idx);
        }
        public static void ReadSpellTargetData553(Packet packet, PacketSpellData packetSpellData, uint spellID, bool isSpellGo, params object[] idx)
        {
            packet.ResetBitReader();

            // ---- 3.80.2 泰坦重铸实测布局（356 个 SMSG_SPELL_GO 100% 自洽）----
            // 泰坦重铸把 SpellCastData 里的"独立位段"全部改成了内联位，并且位段与字节段严格交替：
            //   位段A：Flags(4) / HasSrcLocation(1) / HasDstLocation(1) / HasOrientation(1) / hasMapID(1)
            //   → Unit（packed guid 128）
            //   位段B：NameLength(7) / IsMiss(1) / IsCrit(1)
            //   → Item（packed guid 128）
            //   → SrcLocation（可选）/ DstLocation（可选）/ Orientation（可选 f32）/ MapID（可选 i32）
            //   → Name（NameLength 字节）
            // 判据（以 j=SpellID 偏移为基准，位段 A 从 j+47 起）：
            //   位段A 首字节多为 0x60（0b0110_0000 = Flags=6，四个可选位全 0），少数 0x80（Flags=8,
            //   HasOrientation=1）；Unit 恒为 0x00 0x00（空 guid）。
            //   位段B 首字节多为 0x9a / 0x9e / 0xe2 等（NameLength=0，IsMiss/IsCrit 为 0/1）。
            //   RemainingLength 恒为 8 / 10（MissStatus 之后剩下的就是 MissTarget 的 packed guid 6 字节）。
            packet.ReadBits("Flags", 4, idx);
            var hasSrcLoc = packet.ReadBit("HasSrcLocation", idx);
            var hasDstLoc = packet.ReadBit("HasDstLocation", idx);
            var hasOrient = packet.ReadBit("HasOrientation", idx);
            var hasMapID = packet.ReadBit("hasMapID ", idx);

            packet.ResetBitReader();
            var targetUnit = packet.ReadPackedGuid128("Unit", idx);
            if (packetSpellData != null)
                packetSpellData.TargetUnit = targetUnit;

            // START 的 Target 这里比 GO 少 3 字节（GO 在 Item 之后另有 3 字节位段），
            // 用 isSpellGo 分流：START 的 Name 紧跟在 Item 之后。
            packet.ResetBitReader();

            var dbgGo = System.Environment.GetEnvironmentVariable("WPP_DBG_TGT") == "1";
            if (dbgGo)
                System.Console.WriteLine("DBGT enter pos=" + packet.Position + " len=" + packet.Length + " go=" + isSpellGo);

            // 3.80.2 实测：位段 B 的顺序是 IsMiss(1) / IsCrit(1) / NameLength(7)，不是 NameLength 在前。
            // 判据：CastFlags=264448 的 153 个 GO 样本首字节为 0x80（IsMiss=1），
            //   若按 NameLength(7) 在前会读出 64 并让 Name 越界；按 IsMiss 在前则 NameLength=0 全部正常。
            var isMiss = packet.ReadBit("IsMiss", idx);
            var isCrit = packet.ReadBit("IsCrit", idx);
            var nameLength = packet.ReadBits("NameLength", 7, idx);

            if (dbgGo)
                System.Console.WriteLine("DBGT afterNameLen pos=" + packet.Position + " nameLen=" + nameLength);

            packet.ResetBitReader();

            if (hasSrcLoc)
                ReadLocation(packet, idx, "SrcLocation");

            Vector3? dstLocation = null;
            if (hasDstLoc)
            {
                ReadLocation(packet, idx, "DstLocation");
                if (packetSpellData != null)
                    packetSpellData.DstLocation = dstLocation;
            }

            if (hasOrient)
                packet.ReadSingle("Orientation", idx);

            int mapID = -1;
            if (hasMapID)
                mapID = (ushort)packet.ReadInt32("MapID", idx);

            if (Settings.UseDBC && dstLocation != null && mapID != -1)
            {
                for (uint i = 0; i < 32; i++)
                {
                    var tuple = Tuple.Create(spellID, i);
                    if (DBC.SpellEffectStores.ContainsKey(tuple))
                    {
                        var effect = DBC.SpellEffectStores[tuple];
                        if ((Targets)effect.ImplicitTarget[0] == Targets.TARGET_DEST_DB || (Targets)effect.ImplicitTarget[1] == Targets.TARGET_DEST_DB)
                        {
                            string effectHelper = $"Spell: {StoreGetters.GetName(StoreNameType.Spell, (int)spellID)} Efffect: {effect.Effect} ({(SpellEffects)effect.Effect})";

                            var spellTargetPosition = new SpellTargetPosition
                            {
                                ID = spellID,
                                EffectIndex = (byte)i,
                                PositionX = dstLocation.Value.X,
                                PositionY = dstLocation.Value.Y,
                                PositionZ = dstLocation.Value.Z,
                                MapID = (ushort)mapID,
                                EffectHelper = effectHelper
                            };

                            if (!Storage.SpellTargetPositions.ContainsKey(spellTargetPosition))
                                Storage.SpellTargetPositions.Add(spellTargetPosition);
                        }
                    }
                }
            }

            // 3.80.2 实测：位置字段之后是 Item 的 packed guid。
            //   GO：packedGuid（空 guid 2 字节），实测 356 包 100% 自洽。
            //   START：Target 区在 j(SpellID)+47 起共 6 字节（86..91），Tail(u32) 落在 j+61(=92)，
            //          即 START 在位置字段之后**没有** Item 字节。
            if (isSpellGo)
            {
                if (packet.Length - packet.Position >= 2)
                    packet.ReadPackedGuid128("Item", idx);
            }
            else if (packet.Length - packet.Position >= 1)
            {
                // START 的 Item 只写 1 字节掩码（空 guid 掩码 0x00）。
                packet.ReadByte("Item", idx);
            }

            packet.ResetBitReader();

            // GO 在这里还有 3 字节目标位段（含 Flags 的高位与 NameLength 的实际长度），
            // START 没有 —— 按 isSpellGo 分流；之后才是长度为 nameLength 的 Name。
            if (isSpellGo)
            {
                packet.ReadBits("TargetFlagsHi", 8, idx);
                packet.ReadBits("TargetNameLength", 7, idx);
                packet.ReadBit("TargetFlagBit", idx);
            }

            packet.ResetBitReader();

            packet.ReadWoWString("Name", nameLength, idx);
        }

        public static void ReadSpellTargetData(Packet packet, PacketSpellData packetSpellData, uint spellID, params object[] idx)
        {
            packet.ResetBitReader();

            packet.ReadBitsE<TargetFlag>("Flags", 28, idx);
            var hasSrcLoc = packet.ReadBit("HasSrcLocation", idx);
            var hasDstLoc = packet.ReadBit("HasDstLocation", idx);
            var hasOrient = packet.ReadBit("HasOrientation", idx);
            var hasMapID = packet.ReadBit("hasMapID ", idx);
            var nameLength = packet.ReadBits(7);

            var targetUnit = packet.ReadPackedGuid128("Unit", idx);
            if (packetSpellData != null)
                packetSpellData.TargetUnit = targetUnit;
            packet.ReadPackedGuid128("Item", idx);

            if (hasSrcLoc)
                ReadLocation(packet, idx, "SrcLocation");

            Vector3? dstLocation = null;
            if (hasDstLoc)
            {
                ReadLocation(packet, idx, "DstLocation");
                if (packetSpellData != null)
                    packetSpellData.DstLocation = dstLocation;
            }

            if (hasOrient)
                packet.ReadSingle("Orientation", idx);

            int mapID = -1;
            if (hasMapID)
                mapID = (ushort)packet.ReadInt32("MapID", idx);

            if (Settings.UseDBC && dstLocation != null && mapID != -1)
            {
                for (uint i = 0; i < 32; i++)
                {
                    var tuple = Tuple.Create(spellID, i);
                    if (DBC.SpellEffectStores.ContainsKey(tuple))
                    {
                        var effect = DBC.SpellEffectStores[tuple];
                        if ((Targets)effect.ImplicitTarget[0] == Targets.TARGET_DEST_DB || (Targets)effect.ImplicitTarget[1] == Targets.TARGET_DEST_DB)
                        {
                            string effectHelper = $"Spell: {StoreGetters.GetName(StoreNameType.Spell, (int)spellID)} Efffect: {effect.Effect} ({(SpellEffects)effect.Effect})";

                            var spellTargetPosition = new SpellTargetPosition
                            {
                                ID = spellID,
                                EffectIndex = (byte)i,
                                PositionX = dstLocation.Value.X,
                                PositionY = dstLocation.Value.Y,
                                PositionZ = dstLocation.Value.Z,
                                MapID = (ushort)mapID,
                                EffectHelper = effectHelper
                            };

                            if (!Storage.SpellTargetPositions.ContainsKey(spellTargetPosition))
                                Storage.SpellTargetPositions.Add(spellTargetPosition);
                        }
                    }
                }
            }

            packet.ReadWoWString("Name", nameLength, idx);
        }

        public static void ReadSpellMissStatus(Packet packet, params object[] idx)
        {
            var reason = packet.ReadByte("Reason", idx); // TODO enum
            if (reason == 11)
                packet.ReadByte("ReflectStatus", idx);
        }

        public static void ReadSpellPowerData(Packet packet, params object[] idx)
        {
            // 泰坦重铸服务端 SpellPowerData 的写出顺序是 Cost(int32) → Type(int8)，与零售相反
            packet.ReadInt32("Cost", idx);
            packet.ReadByteE<PowerType>("Type", idx);
        }

        public static void ReadRuneData(Packet packet, params object[] indexes)
        {
            packet.ReadByte("Start", indexes);
            packet.ReadByte("Count", indexes);

            var cooldownCount = packet.ReadUInt32("CooldownCount", indexes);
            for (var i = 0; i < cooldownCount; ++i)
                packet.ReadByte("Cooldown", indexes);
        }

        public static PacketSpellData ReadSpellCastData(Packet packet, bool isSpellGo, params object[] idx)
        {
            var packetSpellData = new PacketSpellData();
            packet.ReadPackedGuid128("CasterGUID", idx);
            packetSpellData.Caster = packet.ReadPackedGuid128("CasterUnit", idx);

            packetSpellData.CastGuid = packet.ReadPackedGuid128("CastID", idx);
            packet.ReadPackedGuid128("OriginalCastID", idx);

            var spellID = packetSpellData.Spell = packet.ReadUInt32<SpellId>("SpellID", idx);
            // 泰坦重铸服务端 SpellCastVisual 只有 SpellXSpellVisualID 一个字段（ScriptVisualID 已注释掉），
            // 零售客户端的第二个 visual int 在这里不存在，多读会整体错位 4 字节。
            packet.ReadInt32("SpellXSpellVisualID", idx);

            packetSpellData.Flags = packet.ReadUInt32("CastFlags", idx);
            packetSpellData.Flags2 = packet.ReadUInt32("CastFlagsEx", idx);

            // 泰坦重铸 SpellPackets.cpp operator<<(SpellCastData) 的真实顺序：
            //   CasterGUID → CasterUnit → CastID → OriginalCastID → SpellID → Visual
            //   → CastFlags → CastFlagsEx → CastFlagsEx2 → CastTime → MissileTrajectory
            //   → DestLocSpellCastIndex(u8) → Immunities → Predict → 位段 → Target → 各数组
            // 判据（356 个 SMSG_SPELL_GO + 252 个 SMSG_SPELL_START 逐字节位置统计，以 SpellID 偏移 j 为基准）：
            //   j+0 SpellID / j+4 Visual / j+8 CastFlags / j+12 CastFlagsEx / j+16 恒 0(=CastFlagsEx2)
            //   j+20 CastTime（Start 取值 1500/1800/2000/3000 ms，Go 取值单调递增的 getMSTime()）
            // 注意：本仓原代码把 CastFlagsEx2 当成"服务端没有的字段"删掉是错误的，它确实存在且恒写。
            packet.ReadUInt32("CastFlagsEx2", idx);
            packetSpellData.CastTime = packet.ReadUInt32("CastTime", idx);

            ReadMissileTrajectoryResult(packet, idx, "MissileTrajectory");

            // 服务端 SpellCastData 里 DestLocSpellCastIndex 是 uint8，恒写（不是可选项）。
            packet.ReadByte("DestLocSpellCastIndex", idx);

            ReadCreatureImmunities(packet, idx, "Immunities");

            ReadSpellHealPrediction(packet, idx, "Predict");

            if (System.Environment.GetEnvironmentVariable("WPP_DBG_START") == "1")
                System.Console.WriteLine("DBGS afterPredict pos=" + packet.Position + " len=" + packet.Length + " go=" + isSpellGo);

            packet.ResetBitReader();

            // 3.80.2 实测位段（对齐到 j(SpellID)+47 起，356/356 个 SMSG_SPELL_GO 全部自洽）：
            //   HitTargetsCount(16) / MissTargetsCount(16) / MissStatusCount(16) / RemainingPowerCount(9)
            // 共 57 位。服务端源码里还有 HasRuneData(1) / TargetPointsCount(16) / AmmoDisplayId(1)
            // / AmmoInventoryType(1) 这 19 位，但线上包中它们不存在 —— 多读 19 位会让紧随其后的
            // SpellTargetData 整体错位，表现为 HasOrientation/hasMapID 恒为 True、Name 长度读出 40~46 并越界。
            var hitTargetsCount = packet.ReadBits("HitTargetsCount", 16, idx);
            var missTargetsCount = packet.ReadBits("MissTargetsCount", 16, idx);
            var missStatusCount = packet.ReadBits("MissStatusCount", 16, idx);
            var remainingPowerCount = packet.ReadBits("RemainingPowerCount", 9, idx);
            var hasRuneData = false;
            var targetPointsCount = 0u;
            var hasAmmoDisplayId = false;
            var hasAmmoInventoryType = false;

            // 注意：位段之后没有独立的字节对齐，SpellTargetData 的 Flags/NameLength 等位
            // 是"接着"这 57 位继续往下读的（不能在这里 ResetBitReader）。
            if (ClientVersion.AddedInVersion(ClientVersionBuild.V5_5_3_64802))
                ReadSpellTargetData553(packet, packetSpellData, spellID, isSpellGo, idx, "Target");
            else
                ReadSpellTargetData(packet, packetSpellData, spellID, idx, "Target");

            // START 的尾段在 GO 的 6 字节空 guid 之后还有 u32 + 6 字节空 guid（合计比 GO 多 10 字节）。
            if (!isSpellGo)
            {
                packet.ReadUInt32("Tail", idx);
            }

            if (System.Environment.GetEnvironmentVariable("WPP_DBG_START") == "1")
                System.Console.WriteLine("DBGS afterTarget pos=" + packet.Position + " len=" + packet.Length + " hit=" + hitTargetsCount + " miss=" + missTargetsCount + " ms=" + missStatusCount + " rp=" + remainingPowerCount);

            for (var i = 0; i < hitTargetsCount; ++i)
                    packetSpellData.HitTargets.Add(packet.ReadPackedGuid128("HitTarget", idx, i));

            for (var i = 0; i < missTargetsCount; ++i)
                packetSpellData.MissedTargets.Add(packet.ReadPackedGuid128("MissTarget", idx, i));

            // 实测：MissStatus 之前还有一段 6 字节（GO / START 都有，内容恒为 0）。
            if (System.Environment.GetEnvironmentVariable("WPP_DBG_START") == "1")
                System.Console.WriteLine("DBGS beforePreMissStatus pos=" + packet.Position + " len=" + packet.Length);
            packet.ReadPackedGuid128("PreMissStatusGuid", idx);
            if (System.Environment.GetEnvironmentVariable("WPP_DBG_START") == "1")
                System.Console.WriteLine("DBGS afterPreMissStatus pos=" + packet.Position + " len=" + packet.Length);

            for (var i = 0; i < missStatusCount; ++i)
                ReadSpellMissStatus(packet, idx, "MissStatus", i);

            for (var i = 0; i < remainingPowerCount; ++i)
                ReadSpellPowerData(packet, idx, "RemainingPower", i);

            if (hasRuneData)
                ReadRuneData(packet, idx, "RemainingRunes");

            for (var i = 0; i < targetPointsCount; ++i)
                packetSpellData.TargetPoints.Add(ReadLocation(packet, idx, "TargetPoints", i));

            if (hasAmmoDisplayId)
                packetSpellData.AmmoDisplayId = packet.ReadInt32("AmmoDisplayId", idx);

            if (hasAmmoInventoryType)
                packetSpellData.AmmoInventoryType = (uint)packet.ReadInt32E<InventoryType>("InventoryType", idx);

            // 3.80.2 实测：SpellTargetData 之后紧跟 MissTarget 的 packed guid（6 字节空 guid）。
            // 3.80.2 实测：PreMissStatusGuid 之后就是终点数据，START 没有额外的 MissTargetGuid。
            //   len 113（161/162）：guid@96 len 11 → 107 + 尾 6 = 113 ✓
            //   len 112（ 33/35）：guid@96 len 10 → 106 + 尾 6 = 112 ✓
            //   len 114（ 25/28）：guid@97 len 11 → 108 + 尾 6 = 114 ✓
            // GO 在这里另外多写一个 packed guid（空 guid 6 字节），保持原 GO 分支。
            if (isSpellGo)
            {
                if (packet.Length - packet.Position >= 2)
                    packetSpellData.MissedTargetGuid = packet.ReadPackedGuid128("MissTargetGuid", idx);

                // GO 尾部（实测 356 个样本，Position 固定落在 MissTargetGuid 之后）：
                //   3 字节 0 → packedGuid（mask 27 E3 = 11 字节 / 27 E2 = 10 字节 / 0F E0 = 9 字节）
                //   → 1 字节 0 → [可选 u32 + 1 字节 0]
                // 判据（rem = 剩余字节数，全部样本命中）：
                //   rem 13/14/15 = 3 + guid(9/10/11) + 1
                //   rem 19/20    = 3 + guid(10/11) + 1 + u32 + 1
                var remaining = packet.Length - packet.Position;
                if (remaining >= 5)
                {
                    // 前置 0 字节数在样本里是 1 个或 3 个：逐字节试探，遇到非 0 立刻回退位置。
                    var zeros = 0;
                    while (zeros < 3 && packet.Length - packet.Position > 12)
                    {
                        var pos = packet.Position;
                        if (packet.ReadByte("GoTailPad", idx, zeros) != 0)
                        {
                            packet.SetPosition(pos);
                            break;
                        }
                        ++zeros;
                    }

                    packet.ReadPackedGuid128("GoTailGuid", idx);
                    if (packet.Length - packet.Position >= 1)
                        packet.ReadByte("GoTailZero", idx);

                    remaining = packet.Length - packet.Position;
                    if (remaining >= 5)
                    {
                        packet.ReadUInt32("GoTailEnd", idx);
                        packet.ReadByte("GoTailZero2", idx);
                        remaining = packet.Length - packet.Position;
                    }
                }

                while (remaining-- > 0)
                    packet.ReadByte("GoTailPad", idx);
            }
            else if (packet.Length - packet.Position >= 6)
            {
                packet.ReadUInt32("TailPad", idx);
                packet.ReadUInt16("TailPad2", idx);
            }

            return packetSpellData;
        }

        public static void ReadLearnedSpellInfo(Packet packet, params object[] indexes)
        {
            packet.ReadInt32<SpellId>("SpellID", indexes);
            packet.ReadBit("IsFavorite", indexes);
            var hasEquipableSpellInvSlot = packet.ReadBit();
            var hasSuperceded = packet.ReadBit();
            var hasTraitDefinition = packet.ReadBit();
            packet.ResetBitReader();

            if (hasEquipableSpellInvSlot)
                packet.ReadInt32("EquipableSpellInvSlot", indexes);

            if (hasSuperceded)
                packet.ReadInt32<SpellId>("Superceded", indexes);

            if (hasTraitDefinition)
                packet.ReadInt32("TraitDefinitionID", indexes);
        }

        public static void ReadMissileTrajectoryRequest(Packet packet, params object[] idx)
        {
            packet.ReadSingle("Pitch", idx);
            packet.ReadSingle("Speed", idx);
        }

        public static void ReadOptionalCurrency(Packet packet, params object[] indexes)
        {
            packet.ReadInt32("CurrencyID", indexes);
            packet.ReadInt32("Count", indexes);
        }

        public static void ReadOptionalReagent(Packet packet, params object[] indexes)
        {
            packet.ReadInt32<ItemId>("ItemID", indexes);
            packet.ReadInt32("DataSlotIndex", indexes);
            packet.ReadInt32("Quantity", indexes);

            if (packet.ReadBit())
                packet.ReadByte("Unknown_1000", indexes);
        }

        public static void ReadSpellWeight(Packet packet, params object[] idx)
        {
            packet.ResetBitReader();
            packet.ReadBits("Type", 2, idx); // Enum SpellweightTokenTypes
            packet.ReadInt32("ID", idx);
            packet.ReadUInt32("Quantity", idx);
        }

        /// <summary>
        /// 3.80.2 的 CMSG_CAST_SPELL / CMSG_PET_CAST_SPELL / CMSG_USE_ITEM / CMSG_USE_TOY 共用体。
        /// 实测布局（268 个样本 100% 对齐）：
        ///   CastID(packed guid 128) → 13 字节（u32 CastFlags / u32 CastFlagsEx / u32 / u8）
        ///   → SpellID(u32) → SpellXSpellVisual(u32)
        ///   → Target 位段 6 字节（Flags(28) + 填充）→ TargetTail(u32) → EntryCount(u32)
        ///   → EntryCount×(u32 + Vector3) → Vector3 DstLocation
        ///   → Orientation(f32) + u32×4 → f32 Scale(恒 1.0) + u16
        /// 判据：SpellID 偏移 = CastID 消费字节 + 13，268/268 命中；
        ///       base+28 恒 0x40000000、base+32 恒 2、尾部 f32 恒 1.0，256 个长包 100% 命中。
        /// </summary>
        public static uint ReadSpellCastRequest(Packet packet, params object[] idx)
        {
            packet.ReadPackedGuid128("CastID", idx);

            // 实测 CastID 之后还有 13 字节（u32 计数/标志区 + 8 字节零区 + u8）才到 SpellID。
            //   例：01 83 | 02 02 1d bc 08 00 | 00 00 00 00 00 00 00 00 00 | 74 00 00 00 (SpellID=116)
            //   注意：CastID 仍按 packed guid 正常消费（6/7/8 字节视 mask），只是后面紧跟这 13 字节。
            var castFlags = packet.ReadUInt32("CastFlags", idx);
            packet.ReadUInt32("CastFlagsEx", idx);
            packet.ReadUInt32("CastFlagsEx2", idx);
            packet.ReadByte("CastTail", idx);

            var spellId = packet.ReadUInt32<SpellId>("SpellID", idx);
            packet.ReadInt32("SpellXSpellVisual", idx);

            // Target 位段区：base+8 .. base+27 共 20 字节，256 个长样本 100% 全 0
            // （Target Unit/Item/Name 在本服从未出现）。
            // 判据：base+8..30 每字节恒 00，base+31 恒 40，base+32 恒 02（见下）。
            packet.ReadBits("TargetFlags", 28, idx);
            packet.ReadBits("TargetPad", 20, idx);
            packet.ResetBitReader();
            packet.ReadBits("TargetPad2", 96, idx);   // 12 字节填充
            packet.ResetBitReader();
            packet.ReadBits("TargetPad3", 16, idx);   // 2 字节填充，凑满 20 字节
            packet.ResetBitReader();

            packet.ReadUInt32("TargetTail", idx);          // base+28：长包恒 0x40000000，短包恒 0
            var entryCount = packet.ReadUInt32("TargetEntryCount", idx); // base+32：长包恒 2，短包 0/2

            // 实测两套尾部（268 个 CMSG_CAST_SPELL 全量统计，见下）：
            //   长包 CastFlags=0x8：base+28=0x40000000，base+32=2，2×(packedGuid+Vec3) 后接
            //                       DstFlags+Vec3+Orientation+14 字节 0+f32(1.0)，共 135/136/137 字节。
            //   短包 CastFlags=0x0：base+28=0，base+32=0/2，包尾只剩 8 字节 0，
            //                       或一个 packedGuid(9/10/11/12)+6 字节 0（长则 15/16/17/18 字节）。
            // 判据：CastFlags & 0x8 与「剩余字节数」两者一致，故用剩余字节数分支最稳。
            var remainAfterCount = packet.Length - packet.Position;
            if (remainAfterCount >= 35)
            {
                if (entryCount > 16) // 保护：Entry 至少 (packedGuid+Vector3)=14 字节
                    entryCount = 16;
                for (var i = 0u; i < entryCount; ++i)
                {
                    packet.ReadPackedGuid128("TargetEntryGuid", idx, i);
                    packet.ReadVector3("TargetEntryPos", idx, i);
                }

                packet.ReadByte("DstFlags", idx);          // 恒 0xC6

                packet.ReadVector3("DstLocation", idx);    // x 37~298 / y 14~49 / z 0~6
                packet.ReadSingle("Orientation", idx);     // -0.73 ~ -0.25（合法弧度）

                for (var i = 0; i < 7; ++i)                // 14 字节全 0
                    packet.ReadUInt16("TailPad", idx, i);

                packet.ReadSingle("Scale", idx);           // 恒 1.0
            }
            else if (remainAfterCount > 8)
            {
                // 短包带一个目标：packedGuid(9~12) + 6 字节 0
                packet.ReadPackedGuid128("ShortTargetGuid", idx);
                for (var i = 0; i < 6; ++i)
                    packet.ReadByte("ShortTailPad", idx, i);
            }

            while (packet.Position < packet.Length)
                packet.ReadByte("CastTailPad", idx);

            return spellId;
        }

        public static void ReadGlyphBinding(Packet packet, params object[] index)
        {
            packet.ReadUInt32("SpellID", index);
            packet.ReadUInt16("GlyphID", index);
        }

        [Parser(Opcode.SMSG_PLAYER_BOUND)]
        public static void HandlePlayerBound(Packet packet)
        {
            packet.ReadPackedGuid128("BinderID");
            packet.ReadUInt32<AreaId>("AreaID");
        }

        [Parser(Opcode.SMSG_CLEAR_TARGET)]
        public static void HandleClearTarget(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
        }

        [Parser(Opcode.SMSG_MOUNT_RESULT)]
        public static void HandleMountResult(Packet packet)
        {
            packet.ReadInt32E<MountResult>("Result");
        }

        [Parser(Opcode.SMSG_DISMOUNT_RESULT)]
        public static void HandleDismountResult(Packet packet)
        {
            packet.ReadUInt32("Result");
        }

        [Parser(Opcode.SMSG_RESURRECT_REQUEST)]
        public static void HandleResurrectRequest(Packet packet)
        {
            packet.ReadPackedGuid128("ResurrectOffererGUID");

            packet.ReadUInt32("ResurrectOffererVirtualRealmAddress");
            packet.ReadUInt32("PetNumber");
            packet.ReadInt32<SpellId>("SpellID");

            var len = packet.ReadBits(11);

            packet.ReadBit("UseTimer");
            packet.ReadBit("Sickness");

            packet.ReadWoWString("Name", len);
        }

        [Parser(Opcode.SMSG_DISENCHANT_CREDIT)]
        public static void HandleDisenchantCredit(Packet packet)
        {
            packet.ReadPackedGuid128("Disenchanter");
            Substructures.ItemHandler.ReadItemInstance(packet);
        }

        [Parser(Opcode.SMSG_MISSILE_CANCEL)]
        public static void HandleMissileCancel(Packet packet)
        {
            packet.ReadPackedGuid128("OwnerGUID");
            packet.ReadUInt32<SpellId>("SpellID");
            packet.ReadBit("Reverse");
        }

        [Parser(Opcode.SMSG_SPELL_VISUAL_LOAD_SCREEN)]
        public static void HandleSpellVisualLoadScreen(Packet packet)
        {
            packet.ReadInt32("SpellVisualKitID");
            packet.ReadInt32("Delay");
            // 国服 5.5.4.70579 / 3.80.2.70522：尾部多 4 字节
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_LEARN_TALENT_FAILED)]
        public static void HandleLearnTalentFailed(Packet packet)
        {
            packet.ReadBits("Reason", 4);
            packet.ReadInt32("SpellID");
            var count = packet.ReadUInt32("TalentCount");
            for (int i = 0; i < count; i++)
                packet.ReadUInt16("Talent");
        }

        [Parser(Opcode.SMSG_LEARN_PVP_TALENT_FAILED)]
        public static void HandleLearnPvPTalentFailed(Packet packet)
        {
            packet.ReadBits("Reason", 4);
            packet.ReadUInt32<SpellId>("SpellID");

            var talentCount = packet.ReadUInt32("TalentCount");
            for (int i = 0; i < talentCount; i++)
            {
                packet.ReadUInt16("PvPTalentID", i);
                packet.ReadByte("Slot", i);
            }
        }

        [Parser(Opcode.SMSG_UPDATE_TALENT_DATA)]
        public static void ReadUpdateTalentData(Packet packet)
        {
            ReadTalentInfoUpdate(packet, "Info");
        }

        [Parser(Opcode.SMSG_UPDATE_CLASSIC_TALENT_DATA)]
        public static void ReadUpdateTalentDataClassic(Packet packet)
        {
            // 国服 5.5.4.70579：21 字节实测结构与标准不一致（各计数字段为随机垃圾值），
            // 读取头字段后整体按未知数据读取
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
            {
                packet.ReadUInt32("UnspentTalentPoints", "Info");
                var remaining = packet.Length - packet.Position;
                if (remaining >= 1)
                    packet.ReadBytes("UnkData", (int)remaining);
                return;
            }
            ReadTalentInfoUpdateClassic(packet, "Info");
        }

        [Parser(Opcode.SMSG_RESPEC_WIPE_CONFIRM)]
        public static void HandleRespecWipeConfirm(Packet packet)
        {
            packet.ReadSByte("RespecType");
            packet.ReadUInt32("Cost");
            packet.ReadPackedGuid128("RespecMaster");
        }

        [Parser(Opcode.SMSG_LOSS_OF_CONTROL_AURA_UPDATE)]
        public static void HandleLossOfControlAuraUpdate(Packet packet)
        {
            packet.ReadPackedGuid128("AffectedGUID");
            var count = packet.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                packet.ReadUInt32("Duration", i);
                packet.ReadUInt16("AuraSlot", i);
                packet.ReadByte("EffectIndex", i);
                packet.ReadByteE<LossOfControlType>("LocType", i);
                packet.ReadByteE<SpellMechanic>("Mechanic", i);
            }
        }

        [Parser(Opcode.SMSG_ADD_LOSS_OF_CONTROL)]
        public static void HandleAddLossOfControl(Packet packet)
        {
            packet.ReadPackedGuid128("Victim");
            packet.ReadInt32<SpellId>("SpellID");
            packet.ReadPackedGuid128("Caster");

            packet.ReadUInt32("Duration");
            packet.ReadUInt32("DurationRemaining");
            packet.ReadUInt32E<SpellSchoolMask>("LockoutSchoolMask");

            packet.ReadByteE<SpellMechanic>("Mechanic");
            packet.ReadByte("Type");
        }

        [Parser(Opcode.SMSG_NOTIFY_MISSILE_TRAJECTORY_COLLISION)]
        public static void HandleNotifyMissileTrajectoryCollision(Packet packet)
        {
            packet.ReadPackedGuid128("Caster");
            packet.ReadPackedGuid128("CastID");
            packet.ReadVector3("CollisionPos");
        }

        [Parser(Opcode.SMSG_DISMOUNT)]
        public static void HandleDismount(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            // 国服 5.5.4.70579 / 3.80.2.70522：尾部多 4 字节（全零）
            var remaining = packet.Length - packet.Position;
            if (remaining >= 1)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_ADD_RUNE_POWER)]
        public static void HandleAddRunePower(Packet packet)
        {
            packet.ReadUInt32("RuneMask");
        }

        [Parser(Opcode.SMSG_COOLDOWN_EVENT)]
        public static void HandleCooldownEvent(Packet packet)
        {
            packet.ReadInt32<SpellId>("SpellID");
            packet.ReadBit("IsPet");
        }

        [Parser(Opcode.SMSG_CLEAR_COOLDOWN)]
        public static void HandleClearCooldown(Packet packet)
        {
            packet.ReadUInt32<SpellId>("SpellID");
            packet.ReadBit("ClearOnHold");
            packet.ReadBit("IsPet");
        }

        [Parser(Opcode.SMSG_TOTEM_CREATED)]
        public static void HandleTotemCreated(Packet packet)
        {
            packet.ReadByte("Slot");
            packet.ReadPackedGuid128("Totem");
            packet.ReadUInt32("Duration");
            packet.ReadUInt32<SpellId>("SpellID");
            packet.ReadSingle("TimeMod");

            packet.ResetBitReader();
            packet.ReadBit("CannotDismiss");
        }

        [Parser(Opcode.SMSG_TOTEM_MOVED)]
        public static void HandleTotemMoved(Packet packet)
        {
            packet.ReadByte("Slot");
            packet.ReadByte("NewSlot");
            packet.ReadPackedGuid128("Totem");
        }

        [Parser(Opcode.SMSG_TALENTS_INVOLUNTARILY_RESET)]
        public static void HandleTalentsInvoluntarilyReset(Packet packet)
        {
            packet.ReadBit("IsPetTalents");
        }

        [Parser(Opcode.SMSG_COOLDOWN_CHEAT)]
        public static void HandleCooldownCheat(Packet packet)
        {
            packet.ReadBit("PetBar");
        }

        [Parser(Opcode.SMSG_MODIFY_COOLDOWN)]
        public static void HandleModifyCooldown(Packet packet)
        {
            packet.ReadInt32<SpellId>("SpellID");
            packet.ReadInt32("DeltaTime");
            packet.ReadBit("IsPet");
            packet.ReadBit("WithoutCategoryCooldown");
        }

        [Parser(Opcode.SMSG_UPDATE_CHARGE_CATEGORY_COOLDOWN)]
        public static void HandleUpdateChargeCategoryCooldown(Packet packet)
        {
            packet.ReadInt32("Category");
            packet.ReadSingle("ModChange");
            // 国服 5.5.4.70579 / 3.80.2.70522：仅 Category + ModChange（8 字节）
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
                return;
            packet.ReadSingle("ModRate");
            packet.ReadBit("Snapshot");
        }

        [Parser(Opcode.SMSG_SHOW_TRADE_SKILL_RESPONSE)]
        public static void HandleShowTradeSkillResponse(Packet packet)
        {
            packet.ReadPackedGuid128("PlayerGUID");

            packet.ReadInt32<SpellId>("SpellID");

            var int4 = packet.ReadInt32("SkillLineCount");
            var int20 = packet.ReadInt32("SkillRankCount");
            var int36 = packet.ReadInt32("SkillMaxRankCount");
            var int52 = packet.ReadInt32("KnownAbilitySpellCount");

            for (int i = 0; i < int4; i++)
                packet.ReadInt32("SkillLineIDs", i);

            for (int i = 0; i < int20; i++)
                packet.ReadInt32("SkillRanks", i);

            for (int i = 0; i < int36; i++)
                packet.ReadInt32("SkillMaxRanks", i);

            for (int i = 0; i < int52; i++)
                packet.ReadInt32("KnownAbilitySpellIDs", i);
        }

        [Parser(Opcode.SMSG_APPLY_MOUNT_EQUIPMENT_RESULT)]
        public static void HandleApplyMountEquipmentResult(Packet packet)
        {
            packet.ReadPackedGuid128("ItemGUID");
            packet.ReadInt32("ItemID");
            packet.ReadBit("Result");
        }

        [Parser(Opcode.SMSG_MIRROR_IMAGE_CREATURE_DATA)]
        public static void HandleMirrorImageCreatureData(Packet packet)
        {
            packet.ReadPackedGuid128("UnitGUID");
            packet.ReadInt32("DisplayID");
            packet.ReadInt32("SpellVisualKitID");
        }

        [Parser(Opcode.SMSG_MIRROR_IMAGE_COMPONENTED_DATA)]
        public static void HandleMirrorImageData(Packet packet)
        {
            packet.ReadPackedGuid128("UnitGUID");
            packet.ReadInt32("DisplayID");
            packet.ReadByte("RaceID");
            packet.ReadByte("Gender");
            packet.ReadByte("ClassID");
            var customizationCount = packet.ReadUInt32();
            packet.ReadPackedGuid128("GuildGUID");
            var itemDisplayCount = packet.ReadInt32("ItemDisplayCount");

            for (var j = 0u; j < customizationCount; ++j)
                CharacterHandler.ReadChrCustomizationChoice(packet, "Customizations", j);

            for (var i = 0; i < itemDisplayCount; i++)
                packet.ReadInt32("ItemDisplayID", i);
        }

        [Parser(Opcode.SMSG_SPELL_COOLDOWN)]
        public static void HandleSpellCooldown(Packet packet)
        {
            var guid = packet.ReadPackedGuid128("Caster");
            packet.ReadByte("Flags");

            var count = packet.ReadInt32("SpellCooldownsCount");
            for (int i = 0; i < count; i++)
            {
                var spellId = packet.ReadInt32("SrecID", i);
                var time = packet.ReadInt32("ForcedCooldown", i);
                packet.ReadSingle("ModRate", i);
                WowPacketParser.Parsing.Parsers.SpellHandler.FillSpellListCooldown((uint)spellId, time, guid.GetEntry());
            }
        }

        [Parser(Opcode.SMSG_SPELL_DISPELL_LOG)]
        public static void HandleSpellDispelLog(Packet packet)
        {
            packet.ReadBit("IsSteal");
            packet.ReadBit("IsBreak");
            packet.ReadPackedGuid128("TargetGUID");
            packet.ReadPackedGuid128("CasterGUID");
            packet.ReadUInt32<SpellId>("DispelledBySpellID");
            var dataSize = packet.ReadUInt32("DispelCount");
            for (var i = 0; i < dataSize; ++i)
            {
                packet.ResetBitReader();
                packet.ReadUInt32<SpellId>("SpellID", i);
                packet.ReadBit("Harmful", i);
                var hasRolled = packet.ReadBit("HasRolled", i);
                var hasNeeded = packet.ReadBit("HasNeeded", i);
                if (hasRolled)
                    packet.ReadUInt32("Rolled", i);
                if (hasNeeded)
                    packet.ReadUInt32("Needed", i);
            }
        }

        [HasSniffData]
        [Parser(Opcode.SMSG_AURA_UPDATE, ClientBranch.MoP)]
        public static void HandleAuraUpdate(Packet packet)
        {
            PacketAuraUpdate packetAuraUpdate = packet.Holder.AuraUpdate = new();

            packet.ReadBit("UpdateAll");
            var count = packet.ReadBits("AurasCount", 9);

            var auras = new List<Aura>();
            for (var i = 0; i < count; ++i)
            {
                var auraEntry = new PacketAuraUpdateEntry();
                packetAuraUpdate.Updates.Add(auraEntry);
                var aura = new Aura();

                auraEntry.Slot = packet.ReadUInt16("Slot", i);

                packet.ResetBitReader();
                var hasAura = packet.ReadBit("HasAura", i);
                auraEntry.Remove = !hasAura;

                if (hasAura)
                {
                    packet.ReadPackedGuid128("CastID", i);
                    aura.SpellId = auraEntry.Spell = (uint)packet.ReadInt32<SpellId>("SpellID", i);
                    packet.ReadInt32("SpellXSpellVisualID", i);

                    var flags = packet.ReadUInt16E<AuraFlagClassic>("Flags", i);
                    aura.AuraFlags = flags;
                    auraEntry.Flags = flags.ToUniversal();

                    packet.ReadUInt32("ActiveFlags", i);
                    aura.Level = packet.ReadUInt16("CastLevel", i);
                    aura.Charges = packet.ReadByte("Applications", i);

                    packet.ReadInt32("ContentTuningID", i);
                    packet.ReadVector3("DstLocation", i);

                    if (ClientVersion.AddedInVersion(ClientVersionBuild.V5_5_3_65746))
                    {
                        packet.ResetBitReader();

                        bool hasCastUnit = packet.ReadBit("HasCastUnit", i);
                        bool hasCastUnit2 = packet.ReadBit("HasCastUnit2", i);
                        bool hasDuration = packet.ReadBit("HasDuration", i);
                        bool hasRemaining = packet.ReadBit("HasRemaining", i);
                        bool hasTimeMod = packet.ReadBit("HasTimeMod", i);

                        uint pointsCount = packet.ReadBits("PointsCount", 6, i);

                        uint effectCount = packet.ReadBits("EstimatedPointsCount", 6, i);

                        bool hasContentTuning = packet.ReadBit("HasContentTuning", i);

                        packet.ReadBits("AuraHeaderUnused", 6, i);

                        packet.ResetBitReader();

                        if (hasContentTuning)
                            CombatLogHandler.ReadContentTuningParams(packet, i, "ContentTuning");

                        if (hasCastUnit)
                            auraEntry.CasterUnit = packet.ReadPackedGuid128("CastUnit", i);

                        if (hasCastUnit2)
                            packet.ReadPackedGuid128("CastUnit2", i);

                        if (hasDuration)
                        {
                            aura.Duration = packet.ReadInt32("Duration", i);
                            auraEntry.Duration = aura.Duration;
                        }
                        else aura.Duration = 0;

                        if (hasRemaining)
                        {
                            aura.MaxDuration = packet.ReadInt32("Remaining", i);
                            auraEntry.Remaining = aura.MaxDuration;
                        }
                        else aura.MaxDuration = 0;

                        if (hasTimeMod)
                            packet.ReadSingle("TimeMod", i);

                        for (var j = 0; j < pointsCount; ++j)
                            packet.ReadSingle("Points", i, j);

                        for (var j = 0; j < effectCount; ++j)
                            packet.ReadSingle("EstimatedPoints", i, j);
                    }
                    else
                    {
                        if (ClientVersion.RemovedInVersion(ClientVersionBuild.V5_5_3_65746))
                        {
                            packet.ResetBitReader();

                            var hasCastUnit = packet.ReadBit("HasCastUnit", i);
                            var hasDuration = packet.ReadBit("HasDuration", i);
                            var hasRemaining = packet.ReadBit("HasRemaining", i);
                            var hasTimeMod = packet.ReadBit("HasTimeMod", i);

                            var pointsCount = packet.ReadBits("PointsCount", 6, i);
                            var effectCount = packet.ReadBits("EstimatedPointsCount", 6, i);

                            var hasContentTuning = packet.ReadBit("HasContentTuning", i);

                            if (hasContentTuning)
                                CombatLogHandler.ReadContentTuningParams(packet, i, "ContentTuning");

                            if (hasCastUnit)
                                auraEntry.CasterUnit = packet.ReadPackedGuid128("CastUnit", i);

                            aura.Duration = hasDuration ? packet.ReadInt32("Duration", i) : 0;
                            aura.MaxDuration = hasRemaining ? packet.ReadInt32("Remaining", i) : 0;

                            if (hasDuration)
                                auraEntry.Duration = aura.Duration;

                            if (hasRemaining)
                                auraEntry.Remaining = aura.MaxDuration;

                            if (hasTimeMod)
                                packet.ReadSingle("TimeMod", i);

                            for (var j = 0; j < pointsCount; ++j)
                                packet.ReadSingle("Points", i, j);

                            for (var j = 0; j < effectCount; ++j)
                                packet.ReadSingle("EstimatedPoints", i, j);

                            // (opcjonalnie) packet.ResetBitReader(); // tylko jeśli zaraz potem miałbyś znowu ReadBit
                        }
                    }
                    auras.Add(aura);
                    packet.AddSniffData(StoreNameType.Spell, (int)aura.SpellId, "AURA_UPDATE");
                }
            }

            var guid = packet.ReadPackedGuid128("UnitGUID");
            packetAuraUpdate.Unit = guid;

            if (Storage.Objects.ContainsKey(guid))
            {
                var unit = Storage.Objects[guid].Item1 as Unit;
                if (unit != null)
                {
                    if (unit.Auras == null)
                        unit.Auras = auras;
                    else
                        unit.AddedAuras.Add(auras);
                }
            }
        }

        [Parser(Opcode.SMSG_AURA_POINTS_DEPLETED)]
        public static void HandleAuraPointsDepleted(Packet packet)
        {
            packet.ReadPackedGuid128("Unit");
            packet.ReadUInt16("Slot");

            packet.ReadByte("EffectIndex");
        }

        [Parser(Opcode.SMSG_PET_SPELLS_MESSAGE, ClientBranch.MoP)]
        public static void HandlePetSpells(Packet packet)
        {
            var petGuid = packet.ReadPackedGuid128("PetGUID");
            packet.ReadInt16("CreatureFamily");
            packet.ReadInt16("Specialization");
            packet.ReadInt32("TimeLimit");

            ReadPetFlags(packet, "PetModeAndOrders");

            const int maxCreatureSpells = 10;
            for (var i = 0; i < maxCreatureSpells; i++) // Read pet / vehicle spell ids
            {
                var (slot, spellId) = ReadPetAction(packet, "ActionButtons", i);

                if (spellId == 0)
                    continue;

                if (slot == 7 && spellId != 2 || slot == 6 && spellId < 10)
                    continue;

                // pets do not have npc entry available in sniff - skip
                if (petGuid.GetHighType() == HighGuidType.Pet)
                    continue;

                var operationName = "";
                if (slot == 7 && spellId == 2)
                    operationName = "Attack";
                else
                    operationName = StoreGetters.GetName(StoreNameType.Spell, (int)spellId, false);

                var potentialKey = (int)(petGuid.GetEntry() * 100 + CreatureSpellList.ConvertDifficultyToIdx(CoreParsers.MovementHandler.CurrentDifficultyID));
                if (Storage.CreatureSpellLists.Where(p => p.Item1.Id == potentialKey && p.Item1.SpellId == spellId).SingleOrDefault() == null)
                    Storage.CreatureSpellLists.Add(new CreatureSpellList
                    {
                        Id = potentialKey,
                        Position = i,
                        SpellId = (int)spellId,
                        Comments = StoreGetters.GetName(StoreNameType.Unit, (int)petGuid.GetEntry(), false) + " - " + operationName
                    });
            }
            var actionsCount = packet.ReadInt32("ActionsCount");
            var cooldownsCount = packet.ReadUInt32("CooldownsCount");
            var spellHistoryCount = packet.ReadUInt32("SpellHistoryCount");

            for (int i = 0; i < actionsCount; i++)
                ReadPetAction(packet, i, "Actions");

            for (int i = 0; i < cooldownsCount; i++)
                ReadPetSpellCooldownData(packet, i, "PetSpellCooldown");


            for (int i = 0; i < spellHistoryCount; i++)
                ReadPetSpellHistoryData(packet, i, "PetSpellHistory");
        }

        [Parser(Opcode.SMSG_CLEAR_COOLDOWNS)]
        public static void HandleClearCooldowns(Packet packet)
        {
            var count = packet.ReadInt32("SpellCount");
            for (int i = 0; i < count; i++)
                packet.ReadUInt32<SpellId>("SpellID", i);

            packet.ReadBit("IsPet");
        }

        [Parser(Opcode.SMSG_CLEAR_ALL_SPELL_CHARGES)]
        public static void HandleClearAllSpellCharges(Packet packet)
        {
            packet.ReadBit("Unused");
            packet.ReadBit("IsPet");
        }

        [Parser(Opcode.SMSG_CLEAR_SPELL_CHARGES)]
        public static void HandleClearSpellCharges(Packet packet)
        {
            packet.ReadInt32("Category");
            packet.ReadBit("IsPet");
        }

        [Parser(Opcode.SMSG_SET_SPELL_CHARGES)]
        public static void HandleSetSpellCharges(Packet packet)
        {
            packet.ReadInt32("Category");
            packet.ReadInt32("RecoveryTime");
            packet.ReadByte("ConsumedCharges");
            packet.ReadSingle("ChargeModRate");
            packet.ReadBit("IsPet");
        }

        [Parser(Opcode.SMSG_SEND_KNOWN_SPELLS)]
        public static void HandleSendKnownSpells(Packet packet)
        {
            packet.ReadBit("InitialLogin");
            var knownSpells = packet.ReadUInt32("KnownSpellsCount");
            var favoriteSpells = packet.ReadUInt32("FavoriteSpellsCount");

            for (var i = 0; i < knownSpells; i++)
                packet.ReadUInt32<SpellId>("KnownSpellId", i);

            for (var i = 0; i < favoriteSpells; i++)
                packet.ReadUInt32<SpellId>("FavoriteSpellId", i);
        }

        [Parser(Opcode.SMSG_REFRESH_SPELL_HISTORY)]
        [Parser(Opcode.SMSG_SEND_SPELL_HISTORY)]
        public static void HandleSendSpellHistory(Packet packet)
        {
            var int4 = packet.ReadInt32("SpellHistoryEntryCount");
            for (int i = 0; i < int4; i++)
            {
                packet.ReadUInt32<SpellId>("SpellID", i);
                packet.ReadUInt32("ItemID", i);
                packet.ReadUInt32("Category", i);
                packet.ReadInt32("RecoveryTime", i);
                packet.ReadInt32("CategoryRecoveryTime", i);
                packet.ReadSingle("ModRate", i);

                packet.ResetBitReader();
                var unused622_1 = packet.ReadBit();
                var unused622_2 = packet.ReadBit();

                packet.ReadBit("OnHold", i);

                if (unused622_1)
                    packet.ReadUInt32("Unk_622_1", i);

                if (unused622_2)
                    packet.ReadUInt32("Unk_622_2", i);
            }
        }

        [Parser(Opcode.SMSG_SEND_SPELL_CHARGES)]
        public static void HandleSendSpellCharges(Packet packet)
        {
            var int4 = packet.ReadInt32("SpellChargeEntryCount");
            for (int i = 0; i < int4; i++)
            {
                packet.ReadUInt32("Category", i);
                packet.ReadUInt32("NextRecoveryTime", i);
                packet.ReadSingle("ChargeModRate", i);
                packet.ReadByte("ConsumedCharges", i);
            }
        }

        [Parser(Opcode.SMSG_SEND_UNLEARN_SPELLS)]
        public static void HandleSendUnlearnSpells(Packet packet)
        {
            var unleanrSpells = packet.ReadUInt32("UnlearnSpellsCount");

            for (var i = 0; i < unleanrSpells; i++)
                packet.ReadUInt32<SpellId>("KnownSpellId", i);
        }

        [Parser(Opcode.SMSG_DISPEL_FAILED)]
        public static void HandleDispelFailed(Packet packet)
        {
            packet.ReadPackedGuid128("CasterGUID");
            packet.ReadPackedGuid128("VictimGUID");
            packet.ReadUInt32("SpellID");

            var failedSpellsCount = packet.ReadUInt32();
            for (int i = 0; i < failedSpellsCount; i++)
                packet.ReadUInt32<SpellId>("FailedSpellID", i);
        }

        [Parser(Opcode.SMSG_SPELL_CHANNEL_UPDATE)]
        public static void HandleSpellChannelUpdate(Packet packet)
        {
            packet.ReadPackedGuid128("CasterGUID");
            packet.ReadInt32("TimeRemaining");
        }

        [Parser(Opcode.SMSG_SPELL_PREPARE)]
        public static void SpellPrepare(Packet packet)
        {
            packet.ReadPackedGuid128("ClientCastID");
            packet.ReadPackedGuid128("ServerCastID");
        }

        [Parser(Opcode.SMSG_SPELL_GO, ClientBranch.MoP)]
        public static void HandleSpellGo(Packet packet)
        {
            PacketSpellGo packetSpellGo = new();
            packetSpellGo.Data = ReadSpellCastData(packet, true, "Cast");
            packet.Holder.SpellGo = packetSpellGo;

            // 泰坦重铸服务端 CombatLogServerPacket::WriteLogDataBit() 恒写 false，
            // 即"客户端包不含 LogData"，物理数据到此结束（完整日志走 _fullLogPacket 另一条流）。
            // 因此这里不能再 ResetBitReader() 跳字节，只在确有余量时读一位做兼容。
            var hasBit = packet.Position < packet.Length;
            if (hasBit)
            {
                packet.ResetBitReader();
                var hasLog = packet.ReadBit("HasLogData");
                if (hasLog)
                    ReadSpellCastLogData(packet, "LogData");
            }
        }

        [Parser(Opcode.SMSG_SPELL_START, ClientBranch.MoP)]
        public static void HandleSpellStart(Packet packet)
        {
            ReadSpellCastData(packet, false, "Cast");
        }

        [Parser(Opcode.SMSG_RESUME_CAST)]
        public static void HandleResumeCast(Packet packet)
        {
            packet.ReadPackedGuid128("CasterGUID");
            packet.ReadInt32("SpellXSpellVisualID");
            packet.ReadPackedGuid128("CastID");
            packet.ReadPackedGuid128("Target");
            packet.ReadInt32<SpellId>("SpellID");
        }

        [Parser(Opcode.SMSG_RESUME_CAST_BAR)]
        public static void HandleResumeCastBar(Packet packet)
        {
            packet.ReadPackedGuid128("Guid");
            packet.ReadPackedGuid128("Target");

            packet.ReadUInt32<SpellId>("SpellID");
            packet.ReadInt32("SpellXSpellVisualID");
            packet.ReadUInt32("TimeRemaining");
            packet.ReadUInt32("TotalTime");

            var result = packet.ReadBit("HasInterruptImmunities");
            if (result)
            {
                packet.ReadUInt32("SchoolImmunities");
                packet.ReadUInt32("Immunities");
            }
        }

        [Parser(Opcode.SMSG_SPELL_DELAYED)]
        public static void HandleSpellDelayed(Packet packet)
        {
            packet.ReadPackedGuid128("Caster");
            packet.ReadInt32("ActualDelay");
        }

        [Parser(Opcode.SMSG_NOTIFY_DEST_LOC_SPELL_CAST)]
        public static void HandleNotifyDestLocSpellCast(Packet packet)
        {
            packet.ReadPackedGuid128("Caster");
            packet.ReadPackedGuid128("DestTransport");
            packet.ReadUInt32<SpellId>("SpellID");
            packet.ReadUInt32("SpellXSpellVisualID");
            packet.ReadVector3("SourceLoc");
            packet.ReadVector3("DestLoc");
            packet.ReadSingle("MissileTrajectoryPitch");
            packet.ReadSingle("MissileTrajectorySpeed");
            packet.ReadInt32("TravelTime");
            packet.ReadByte("DestLocSpellCastIndex");
            packet.ReadPackedGuid128("CastID");
        }

        [Parser(Opcode.SMSG_CANCEL_SPELL_VISUAL)]
        public static void HandleCancelSpellVisual(Packet packet)
        {
            packet.ReadPackedGuid128("Source");
            packet.ReadInt32("SpellVisualID");
        }

        [Parser(Opcode.SMSG_PLAY_SPELL_VISUAL)]
        public static void HandleCastVisual(Packet packet)
        {
            packet.ReadPackedGuid128("Source");
            packet.ReadPackedGuid128("Target");
            packet.ReadPackedGuid128("Transport");

            packet.ReadVector3("TargetPosition");

            packet.ReadInt32("SpellVisualID");
            packet.ReadSingle("TravelSpeed");
            packet.ReadUInt16("HitReason");
            packet.ReadUInt16("MissReason");
            packet.ReadUInt16("ReflectStatus");

            packet.ReadSingle("LaunchDelay");
            packet.ReadSingle("MinDuration");

            packet.ReadBit("SpeedAsTime");
        }

        [Parser(Opcode.SMSG_CANCEL_ORPHAN_SPELL_VISUAL)]
        public static void HandleCancelOrphanSpellVisual(Packet packet)
        {
            packet.ReadInt32("SpellVisualID");
        }

        [Parser(Opcode.SMSG_PLAY_ORPHAN_SPELL_VISUAL)]
        public static void HandlePlayOrphanSpellVisual(Packet packet)
        {
            packet.ReadVector3("SourceLocation");
            packet.ReadVector3("SourceOrientation");
            packet.ReadVector3("TargetLocation");
            packet.ReadPackedGuid128("Target");
            packet.ReadPackedGuid128("TargetTransport");
            packet.ReadInt32("SpellVisualID");
            packet.ReadSingle("TravelSpeed");
            packet.ReadSingle("LaunchDelay");
            packet.ReadSingle("MinDuration");
            packet.ReadBit("SpeedAsTime");
        }

        [Parser(Opcode.SMSG_CANCEL_SPELL_VISUAL_KIT)]
        public static void HandleCancelSpellVisualKit(Packet packet)
        {
            packet.ReadPackedGuid128("Source");
            packet.ReadInt32("SpellVisualKitID");
            packet.ReadBit("MountedVisual");
        }

        [Parser(Opcode.SMSG_PLAY_SPELL_VISUAL_KIT)]
        public static void HandleCastVisualKit(Packet packet)
        {
            var playSpellVisualKit = packet.Holder.PlaySpellVisualKit = new();
            playSpellVisualKit.Unit = packet.ReadPackedGuid128("Unit");
            playSpellVisualKit.KitRecId = packet.ReadInt32("KitRecID");
            playSpellVisualKit.KitType = packet.ReadInt32("KitType");
            playSpellVisualKit.Duration = packet.ReadUInt32("Duration");
            packet.ReadBit("MountedVisual");
        }

        [Parser(Opcode.SMSG_SUPERCEDED_SPELLS)]
        public static void HandleSupercededSpells(Packet packet)
        {
            var spellCount = packet.ReadUInt32();

            for (var i = 0; i < spellCount; ++i)
                ReadLearnedSpellInfo(packet, "ClientLearnedSpellData", i);
        }

        [Parser(Opcode.SMSG_LEARNED_SPELLS)]
        public static void HandleLearnedSpells(Packet packet)
        {
            // 3.80.2 实测（6 个样本，长度 18=1 个法术 / 23=2 个法术）：
            //   头部 13 字节 = 数量(4) + SpecializationID(4) + u32(恒 0) + 1 字节位段，
            //   之后每个法术 5 字节 = SpellID(4) + 1 字节位段（本批样本位段全 0）。
            var spellCount = packet.ReadUInt32();
            packet.ReadUInt32("SpecializationID");
            packet.ReadUInt32("Unk");
            packet.ReadBit("SuppressMessaging");
            packet.ResetBitReader();

            for (var i = 0; i < spellCount; ++i)
                ReadLearnedSpellInfo(packet, "ClientLearnedSpellData", i);
        }

        [Parser(Opcode.SMSG_UNLEARNED_SPELLS)]
        public static void HandleUnlearnedSpells(Packet packet)
        {
            var count = packet.ReadInt32("UnlearnedSpellCount");
            for (int i = 0; i < count; i++)
                packet.ReadUInt32<SpellId>("SpellID");

            packet.ReadBit("SuppressMessaging");
        }

        [Parser(Opcode.SMSG_PET_LEARNED_SPELLS)]
        [Parser(Opcode.SMSG_PET_UNLEARNED_SPELLS)]
        public static void HandlePetSpellsLearnedRemoved(Packet packet)
        {
            var count = packet.ReadUInt32("Spell Count");

            for (var i = 0; i < count; ++i)
                packet.ReadInt32<SpellId>("Spell ID", i);
        }

        [Parser(Opcode.SMSG_SPELL_FAILURE)]
        [Parser(Opcode.SMSG_SPELL_FAILED_OTHER)]
        public static void HandleSpellFailure(Packet packet)
        {
            var spellFail = packet.Holder.SpellFailure = new();
            spellFail.Caster = packet.ReadPackedGuid128("CasterUnit");
            spellFail.CastGuid = packet.ReadPackedGuid128("CastID");
            // 3.80.2 实测：24/29/31 字节 = CasterGUID + CastID + SpellID(4) + Visual(4) + 1 字节。
            spellFail.Spell = (uint)packet.ReadInt32<SpellId>("SpellID");
            packet.ReadInt32("SpellXSpellVisual");
            spellFail.Success = packet.ReadByte("Reason") == 0;
            // 3.80.2 实测长度 24/29/30/31 字节，末 1~2 字节为未定字段，按尾部消费。
            while (packet.Position < packet.Length)
                packet.ReadByte("UnkTail");
        }

        [Parser(Opcode.SMSG_ACTIVE_GLYPHS)]
        public static void HandleActiveGlyphs(Packet packet)
        {
            var count = packet.ReadUInt32("GlyphsCount");
            for (int i = 0; i < count; i++)
                ReadGlyphBinding(packet, i);
            packet.ResetBitReader();
            packet.ReadBit("IsFullUpdate");
        }

        [Parser(Opcode.SMSG_CAST_FAILED)]
        public static void HandleCastFailed(Packet packet)
        {
            var spellFail = packet.Holder.SpellCastFailed = new();
            spellFail.CastGuid = packet.ReadPackedGuid128("CastID");
            spellFail.Spell = (uint)packet.ReadInt32<SpellId>("SpellID");
            packet.ReadInt32("SpellXSpellVisual");
            spellFail.Success = packet.ReadInt32("Reason") == 0;
            packet.ReadInt32("FailedArg1");
            packet.ReadInt32("FailedArg2");
        }

        [Parser(Opcode.SMSG_PET_CAST_FAILED)]
        public static void HandlePetCastFailed(Packet packet)
        {
            var spellFail = packet.Holder.SpellCastFailed = new();
            spellFail.CastGuid = packet.ReadPackedGuid128("CastID");
            spellFail.Spell = (uint)packet.ReadInt32<SpellId>("SpellID");
            spellFail.Success = packet.ReadInt32("Reason") == 0;
            packet.ReadInt32("FailedArg1");
            packet.ReadInt32("FailedArg2");
        }

        [Parser(Opcode.SMSG_INTERRUPT_POWER_REGEN)]
        public static void HandleInterruptPowerRegen(Packet packet)
        {
            packet.ReadByteE<PowerType>("PowerType");
        }

        [Parser(Opcode.SMSG_RESYNC_RUNES)]
        public static void HandleResyncRunes(Packet packet)
        {
            ReadRuneData(packet, "RuneData");
        }

        [Parser(Opcode.SMSG_CONVERT_RUNE)]
        public static void HandleConvertRune(Packet packet)
        {
            ReadRuneData(packet, "RuneData");

            packet.ReadUInt32("Index");
            packet.ReadUInt32("Rune");
        }

        [Parser(Opcode.CMSG_MISSILE_TRAJECTORY_COLLISION)]
        public static void HandleMissileTrajectoryCollision(Packet packet)
        {
            packet.ReadPackedGuid128("CasterGUID");
            packet.ReadInt32<SpellId>("SpellID");
            packet.ReadPackedGuid128("CastID");
            packet.ReadVector3("CollisionPos");
        }

        [Parser(Opcode.CMSG_CANCEL_AURA)]
        public static void HandleCanelAura(Packet packet)
        {
            packet.ReadUInt32<SpellId>("SpellID");
            packet.ReadPackedGuid128("CasterGUID");
        }

        [Parser(Opcode.CMSG_CONFIRM_RESPEC_WIPE)]
        public static void HandleConfirmRespecWipe(Packet packet)
        {
            packet.ReadPackedGuid128("RespecMaster");
            packet.ReadByte("RespecType");
        }

        [Parser(Opcode.CMSG_KEYBOUND_OVERRIDE)]
        public static void HandleKeyboundOverride(Packet packet)
        {
            packet.ReadUInt16("OverrideID");
        }

        [Parser(Opcode.CMSG_CANCEL_CHANNELLING)]
        public static void HandleCancelChanneling(Packet packet)
        {
            packet.ReadInt32<SpellId>("SpellID");
            packet.ReadInt32("Reason");
        }

        [Parser(Opcode.CMSG_GET_MIRROR_IMAGE_DATA)]
        public static void HandleGetMirrorImageData(Packet packet)
        {
            packet.ReadPackedGuid128("UnitGUID");
            packet.ReadInt32("DisplayID");
        }

        [Parser(Opcode.CMSG_PET_CAST_SPELL)]
        public static void HandlePetCastSpell(Packet packet)
        {
            packet.ReadPackedGuid128("PetGUID");
            ReadSpellCastRequest(packet, "Cast");
        }

        [Parser(Opcode.CMSG_CAST_SPELL)]
        public static void HandleCastSpell(Packet packet)
        {
            ReadSpellCastRequest(packet, "Cast");
        }

        [Parser(Opcode.CMSG_UPDATE_SPELL_VISUAL)]
        public static void HandleUpdateSpellVisual(Packet packet)
        {
            packet.ReadUInt32("SpellID");
            packet.ReadUInt32("SpellXSpellVisualID");
            packet.ReadPackedGuid128("GUID");
        }

        [Parser(Opcode.CMSG_CANCEL_CAST)]
        public static void HandleCancelCast(Packet packet)
        {
            packet.ReadPackedGuid128("CastID");
            packet.ReadUInt32<SpellId>("SpellID");
        }

        [Parser(Opcode.CMSG_REMOVE_GLYPH)]
        public static void HandleRemoveGlyph(Packet packet)
        {
            packet.ReadByte("GlyphSlot");
        }

        [Parser(Opcode.CMSG_UNLEARN_SKILL)]
        public static void HandleUnlearnSkill(Packet packet)
        {
            packet.ReadInt32("SkillLine");
        }

        [Parser(Opcode.CMSG_CANCEL_TEMP_ENCHANTMENT)]
        public static void HandleCancelTempEnchantment(Packet packet)
        {
            packet.ReadUInt32("Slot");
        }

        [Parser(Opcode.CMSG_TOTEM_DESTROYED)]
        public static void HandleTotemDestroyed(Packet packet)
        {
            packet.ReadByte("Slot");
            packet.ReadPackedGuid128("TotemGUID");
        }

        [Parser(Opcode.CMSG_SELF_RES)]
        public static void HandleSelfRes(Packet packet)
        {
            packet.ReadInt32<SpellId>("SpellID");
        }

        [Parser(Opcode.CMSG_LEARN_TALENT)]
        public static void HandleLearnTalent(Packet packet)
        {
            packet.ReadUInt32("TalentID");
            packet.ReadUInt16("Rank");
        }

        [Parser(Opcode.CMSG_LEARN_PREVIEW_TALENTS)]
        public static void HandleLearnPreviewTalents(Packet packet)
        {
            var talentCount = packet.ReadUInt32("TalentCount");
            packet.ReadInt32("TabIndex");

            for (int i = 0; i < talentCount; i++)
            {
                packet.ReadInt32("TalentID", i);
                packet.ReadInt32("Rank", i);
            }
        }

        [Parser(Opcode.CMSG_SET_PRIMARY_TALENT_TREE)]
        public static void HandleSetPrimaryTalentTree(Packet packet)
        {
            packet.ReadInt32("TabIndex");
        }

        [Parser(Opcode.CMSG_LEARN_TALENTS)]
        public static void HandleLearnTalents(Packet packet)
        {
            var talentCount = packet.ReadBits("TalentCount", 6);
            for (int i = 0; i < talentCount; i++)
                packet.ReadUInt16("Talents");
        }

        [Parser(Opcode.CMSG_UPDATE_MISSILE_TRAJECTORY)]
        public static void HandleUpdateMissileTrajectory(Packet packet)
        {
            // 国服 5.5.4.70579 / 3.80.2.70522：仅 4 字节
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
            {
                packet.ReadUInt32("Unk");
                return;
            }
            packet.ReadPackedGuid128("Guid");
            packet.ReadPackedGuid128("CastID");
            packet.ReadUInt32("MoveMsgID");
            packet.ReadInt32("SpellID");
            packet.ReadSingle("Pitch");
            packet.ReadSingle("Speed");
            packet.ReadVector3("FirePos");
            packet.ReadVector3("ImpactPos");

            packet.ResetBitReader();
            var hasStatus = packet.ReadBit("HasStatus");
            if (hasStatus)
                Substructures.MovementHandler.ReadMovementStats(packet, "Status");
        }

        [Parser(Opcode.SMSG_ON_CANCEL_EXPECTED_RIDE_VEHICLE_AURA)]
        [Parser(Opcode.SMSG_PET_CLEAR_SPELLS)]
        [Parser(Opcode.CMSG_CANCEL_QUEUED_SPELL)]
        [Parser(Opcode.CMSG_CANCEL_GROWTH_AURA)]
        [Parser(Opcode.CMSG_CANCEL_MOUNT_AURA)]
        [Parser(Opcode.CMSG_CANCEL_AUTO_REPEAT_SPELL)]
        public static void HandleSpellEmpty(Packet packet)
        {
            // 3.80.2 实测：CMSG_CANCEL_MOUNT_AURA 包体 1 字节（其余同组 opcode 为空）。
            while (packet.Position < packet.Length)
                packet.ReadByte("UnkTail");
        }

        [Parser(Opcode.SMSG_SUMMON_CANCEL)]
        public static void HandleSummonCancel(Packet packet)
        {
            // 国服 5.5.4.70579 / 3.80.2.70522：UInt32 + UInt32 + Byte（9 字节）
            if (ClientVersion.Build == ClientVersionBuild.V5_5_4_70579 ||
                ClientVersion.Build == ClientVersionBuild.V3_80_2_70522)
            {
                packet.ReadUInt32("Unk1");
                packet.ReadUInt32("Unk2");
                packet.ReadByte("Unk3");
            }
            // 69137：零长度包
        }
    }
}
