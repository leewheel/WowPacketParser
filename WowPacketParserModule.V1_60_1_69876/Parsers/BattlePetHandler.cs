using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class BattlePetHandler
    {
        // SMSG_BATTLE_PET_JOURNAL (0x470092) 197 字节实证布局（Python 全程模拟精确闭合）：
        //   [i16 Trap][i32 SlotsCount][i32 PetsCount]
        //   Slots[N]: [PackedGuid128 BattlePetGUID][i32 CollarID][u8 SlotIndex][bit Locked]
        //   Pets[N]:  [PackedGuid128 BattlePetGUID][i32 SpeciesID][i32 CreatureID][i32 DisplayID]
        //             [i16 BreedID][i16 Level][i16 Xp][i16 BattlePetDBFlags]
        //             [i32 Power][i32 Health][i32 MaxHealth][i32 Speed][u8 BreedQuality]
        //             [bits: 7bit CustomNameLen + HasOwnerInfo + NoRename][string CustomName]
        //             [OwnerInfo]: [u32 PlayerVirtualRealm][u32 PlayerNativeRealm]
        //   [bit HasJournalLock]
        //   与官方 12.1.0 / V12_0_0 handler 的唯一差异：OwnerInfo 块 Forever 为 8 字节（2×u32，无 OwnerGuid），
        //   V12 是 [PackedGuid128 Guid][u32][u32] 10 字节 —— 旧 handler 每条宠物多读 2B，
        //   导致 Pets[1]/[2] 全部错位、尾部剩 10B。实测每条宠物步长 53B（旧布局 55B）。
        //   realm address 全 dump 实测 1174470658 (0x46008002) 为 u32 宽度，故不是 realm 缩成 u16，
        //   而是 OwnerGuid 被裁掉。
        //   dump 实测：3 槽（idx 0/1/2 全 Locked）+ 3 宠（sp=5152/46/5121，lvl=1，hp=100/100，q=2，
        //   均 HasOwnerInfo=1、OwnerInfo=(0,0)、CustomName 空），HasJournalLock=1。
        [Parser(Opcode.SMSG_BATTLE_PET_JOURNAL)]
        public static void HandleBattlePetJournal(Packet packet)
        {
            packet.ReadInt16("Trap");

            var slotsCount = packet.ReadInt32("SlotsCount");
            var petsCount = packet.ReadInt32("PetsCount");

            for (var i = 0; i < slotsCount; i++)
            {
                packet.ReadPackedGuid128("BattlePetGUID", "Slots", i);
                packet.ReadInt32("CollarID", "Slots", i);
                packet.ReadByte("SlotIndex", "Slots", i);

                packet.ResetBitReader();

                packet.ReadBit("Locked", "Slots", i);
            }

            for (var i = 0; i < petsCount; i++)
                ReadClientBattlePet(packet, "Pets", i);

            packet.ResetBitReader();
            packet.ReadBit("HasJournalLock");
        }

        private static void ReadClientBattlePet(Packet packet, params object[] idx)
        {
            packet.ReadPackedGuid128("BattlePetGUID", idx);

            packet.ReadInt32("SpeciesID", idx);
            packet.ReadInt32("CreatureID", idx);
            packet.ReadInt32("DisplayID", idx);

            packet.ReadInt16("BreedID", idx);
            packet.ReadInt16("Level", idx);
            packet.ReadInt16("Xp", idx);
            packet.ReadInt16("BattlePetDBFlags", idx);

            packet.ReadInt32("Power", idx);
            packet.ReadInt32("Health", idx);
            packet.ReadInt32("MaxHealth", idx);
            packet.ReadInt32("Speed", idx);

            packet.ReadByte("BreedQuality", idx);

            packet.ResetBitReader();

            var customNameLength = packet.ReadBits(7);
            var hasOwnerInfo = packet.ReadBit("HasOwnerInfo", idx);
            packet.ReadBit("NoRename", idx);

            packet.ReadWoWString("CustomName", customNameLength, idx);

            if (hasOwnerInfo)
                ReadClientBattlePetOwnerInfo(packet, "OwnerInfo", idx);
        }

        // Forever：OwnerInfo 无 OwnerGuid，仅 2×u32 realm address
        private static void ReadClientBattlePetOwnerInfo(Packet packet, params object[] idx)
        {
            packet.ReadUInt32("PlayerVirtualRealm", idx);
            packet.ReadUInt32("PlayerNativeRealm", idx);
        }
    }
}
