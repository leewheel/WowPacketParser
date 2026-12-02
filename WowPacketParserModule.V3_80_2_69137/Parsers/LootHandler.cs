using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V3_80_2_69137.Parsers
{
    public static class LootHandler
    {
        public static void ReadLootItem(Packet packet, params object[] indexes)
        {
            packet.ResetBitReader();

            packet.ReadBits("ItemType", 2, indexes);
            packet.ReadBits("ItemUiType", 3, indexes);
            packet.ReadBit("CanTradeToTapList", indexes);

            Substructures.ItemHandler.ReadItemInstance(packet, indexes, "ItemInstance");

            packet.ReadUInt32("Quantity", indexes);
            packet.ReadByte("LootItemType", indexes);
            packet.ReadByte("LootListID", indexes);
        }

        public static void ReadCurrenciesData(Packet packet, params object[] idx)
        {
            packet.ReadUInt32("CurrencyID", idx);
            packet.ReadUInt32("Quantity", idx);
            packet.ReadByte("LootListId", idx);

            packet.ResetBitReader();

            packet.ReadBits("UiType", 3, idx);
        }

        [Parser(Opcode.SMSG_LOOT_RESPONSE)]
        public static void HandleLootResponse(Packet packet)
        {
            packet.ReadPackedGuid128("Owner");
            packet.ReadPackedGuid128("LootObj");
            packet.ReadByteE<LootError>("FailureReason");
            packet.ReadByteE<LootType>("AcquireReason");
            packet.ReadByteE<LootMethod>("LootMethod");
            packet.ReadByteE<ItemQuality>("Threshold");

            packet.ReadUInt32("Coins");

            var itemCount = packet.ReadUInt32("ItemCount");
            var currencyCount = packet.ReadUInt32("CurrencyCount");

            packet.ResetBitReader();

            packet.ReadBit("Acquired");
            packet.ReadBit("AELooting");
            packet.ReadBit("Unused_440");

            for (var i = 0; i < itemCount; ++i)
                ReadLootItem(packet, i, "LootItem");

            for (var i = 0; i < currencyCount; ++i)
                ReadCurrenciesData(packet, i, "Currencies");
        }

        [Parser(Opcode.SMSG_LOOT_REMOVED)]
        public static void HandleLootRemoved(Packet packet)
        {
            // 3.80.2 泰坦重铸实测（50 个样本 100% 对齐）：
            //   Owner(packedGuid) → LootObj(packedGuid)
            //   → 16 字节头（u8 0x11 / u8 Type / u16 0x0200 / u32 / u32 / u32）
            //   → 1 字节标记（恒 0x80） → N × 21 字节项
            // 判据：rest(两个 guid 之后的字节数) 恒满足 rest = 17 + 21N，
            //   N=0/1/2/3/4 分别对应 rest=17/38/59/80/101，50/50 命中。
            packet.ReadPackedGuid128("Owner");
            packet.ReadPackedGuid128("LootObj");

            packet.ReadByte("LootListId");
            packet.ReadByte("Type");
            packet.ReadUInt16("Flags");
            packet.ReadUInt32("Unk1");
            packet.ReadUInt32("Unk2");
            packet.ReadUInt32("Unk3");

            packet.ReadByte("Marker");   // 恒 0x80

            var entryCount = (packet.Length - packet.Position) / 21;
            for (var i = 0; i < entryCount; ++i)
            {
                packet.ReadByte("EntryMarker", i);     // 恒 0x20
                packet.ReadUInt16("EntryValue", i);    // 变值（0x03xx / 0x05xx 等）
                packet.ReadUInt64("EntryZero", i);
                packet.ReadUInt32("EntryZero2", i);
                packet.ReadByte("EntrySlot", i);       // 1 / 2
                packet.ReadByte("EntryPad", i);        // 0
                packet.ReadUInt32("EntryIndex", i);    // 1 / 2 / 3 ...
            }
        }

        [Parser(Opcode.SMSG_COIN_REMOVED)]
        public static void HandleCoinRemoved(Packet packet)
        {
            packet.ReadPackedGuid128("LootObj");
        }

        [Parser(Opcode.SMSG_AE_LOOT_TARGETS)]
        public static void HandleClientAELootTargets(Packet packet)
        {
            // 3.80.2 泰坦重铸实测：包体恒 9 字节 = packedGuid（mask 27 E0 = 8 字节），没有 Count(u32)。
            // 判据：42/42 个样本首两字节均为 27 E0，其后 7 字节为 guid 数据。
            packet.ReadPackedGuid128("TargetGUID");
        }

        [Parser(Opcode.SMSG_LOOT_RELEASE)]
        public static void HandleLootReleaseResponse(Packet packet)
        {
            packet.ReadPackedGuid128("LootObj");
            packet.ReadPackedGuid128("Owner");
        }

        [Parser(Opcode.SMSG_LOOT_MONEY_NOTIFY)]
        public static void HandleLootMoneyNotify(Packet packet)
        {
            packet.ReadUInt64("Money");
            packet.ReadUInt64("Mod");
            packet.ResetBitReader();
            packet.ReadBit("SoleLooter");
        }

        [Parser(Opcode.SMSG_START_LOOT_ROLL)]
        public static void HandleLootStartRoll(Packet packet)
        {
            // 3.80.2 泰坦重铸实测：包体恒 17 字节（42/42 样本）：
            //   Count(u32) → Unk(u32) → 2 个 f32（第二个为合理坐标量级）→ u8
            // 判据：首 8 字节在全部样本为 02 00 00 00 00 00 00 00，末字节恒 0x80。
            packet.ReadUInt32("LootListID");
            packet.ReadUInt32("Unk");
            packet.ReadSingle("Value1");
            packet.ReadSingle("Value2");
            packet.ReadByte("ValidRolls");
        }

        [Parser(Opcode.SMSG_LOOT_ROLL)]
        public static void HandleLootRollServer(Packet packet)
        {
            packet.ReadPackedGuid128("LootObj");
            packet.ReadPackedGuid128("Winner");
            packet.ReadInt32("Roll");
            packet.ReadByte("RollType");
            packet.ReadInt32("DungeonEncounterID");
            ReadLootItem(packet, "LootItem");
            packet.ResetBitReader();
            packet.ReadBit("Autopassed");
            packet.ReadBit("OffSpec");
        }

        [Parser(Opcode.SMSG_MASTER_LOOT_CANDIDATE_LIST)]
        public static void HandleMasterLootCandidateList(Packet packet)
        {
            // 国服 3.80.2：此包结构不同于 V5_5_3，不是 LootObj + Count + Players
            // 只读取 PackedGuid128，剩余字节作为未知数据
            packet.ReadPackedGuid128("LootObj");
            var remaining = packet.Length - packet.Position;
            if (remaining > 0)
                packet.ReadBytes("UnkData", (int)remaining);
        }

        [Parser(Opcode.SMSG_LOOT_ROLLS_COMPLETE)]
        public static void HandleLootRollsComplete(Packet packet)
        {
            packet.ReadPackedGuid128("LootObj");
            if (packet.Length - packet.Position >= 1)
                packet.ReadByte("LootListID");
            if (packet.Length - packet.Position >= 4)
                packet.ReadInt32("DungeonEncounterID");
            // 国服 3.80.2 尾部可能有额外字节
            var remaining = packet.Length - packet.Position;
            if (remaining > 0)
                packet.ReadBytes("UnkTail", (int)remaining);
        }

        [Parser(Opcode.SMSG_LOOT_ALL_PASSED)]
        public static void HandleLootAllPassed(Packet packet)
        {
            packet.ReadPackedGuid128("LootObj");
            packet.ReadInt32("DungeonEncounterID");
            ReadLootItem(packet, "LootItem");
        }

        [Parser(Opcode.SMSG_LOOT_ROLL_WON)]
        public static void HandleLootRollWon(Packet packet)
        {
            // 国服 3.80.2：包可能不含全部字段
            packet.ReadPackedGuid128("LootObj");
            if (packet.Length - packet.Position >= 9)
                packet.ReadPackedGuid128("Player");
            if (packet.Length - packet.Position >= 4)
                packet.ReadInt32("Roll");
            if (packet.Length - packet.Position >= 1)
                packet.ReadByte("RollType");
            if (packet.Length - packet.Position >= 4)
                packet.ReadInt32("DungeonEncounterID");
            var remaining = packet.Length - packet.Position;
            if (remaining > 0)
                packet.ReadBytes("UnkData", (int)remaining);
        }

        [Parser(Opcode.SMSG_LOOT_LIST)]
        public static void HandleLootList(Packet packet)
        {
            packet.ReadPackedGuid128("Owner");
            packet.ReadPackedGuid128("LootObj");

            var hasMaster = packet.ReadBit("HasMaster");
            var hasRoundRobin = packet.ReadBit("HasRoundRobinWinner");

            if (hasMaster)
                packet.ReadPackedGuid128("Master");

            if (hasRoundRobin)
                packet.ReadPackedGuid128("RoundRobinWinner");
        }

        [Parser(Opcode.SMSG_LEGACY_LOOT_RULES)]
        public static void HandleLegacyLootRules(Packet packet)
        {
            packet.ReadBit("LegacyRulesActive");
        }

        [Parser(Opcode.CMSG_LOOT_UNIT)]
        public static void HandleLoot(Packet packet)
        {
            packet.ReadPackedGuid128("Unit");
        }

        [Parser(Opcode.CMSG_LOOT_MONEY)]
        public static void HandleLootMoney(Packet packet)
        {
            packet.ReadBit("IsSoftInteract");
        }

        [Parser(Opcode.CMSG_LOOT_ITEM)]
        public static void HandleAutoStoreLootItem(Packet packet)
        {
            var count = packet.ReadUInt32("Count");

            for (var i = 0; i < count; ++i)
            {
                packet.ReadPackedGuid128("Object", i);
                packet.ReadByte("LootListID", i);
            }

            packet.ReadBit("IsSoftInteract");
        }

        [Parser(Opcode.CMSG_MASTER_LOOT_ITEM)]
        public static void HandleMasterLootItem(Packet packet)
        {
            var count = packet.ReadUInt32("Count");
            packet.ReadPackedGuid128("Target");

            for (var i = 0; i < count; ++i)
            {
                packet.ReadPackedGuid128("Object", i);
                packet.ReadByte("LootListID", i);
            }
        }

        [Parser(Opcode.CMSG_LOOT_RELEASE)]
        public static void HandleLootRelease(Packet packet)
        {
            packet.ReadPackedGuid128("ObjectGUID");
        }

        [Parser(Opcode.CMSG_LOOT_ROLL)]
        public static void HandleLootRoll(Packet packet)
        {
            // 3.80.2 实测：包体就是一个 packedGuid（10/11 字节，49/49 样本）。
            packet.ReadPackedGuid128("LootObj");
        }

        [Parser(Opcode.CMSG_OPT_OUT_OF_LOOT)]
        public static void HandleOptOutOfLoot(Packet packet)
        {
            packet.ReadBool("PassOnLoot");
        }

        [Parser(Opcode.SMSG_AE_LOOT_TARGET_ACK)]
        [Parser(Opcode.SMSG_LOOT_RELEASE_ALL)]
        public static void HandleLootZero(Packet packet)
        {
        }
    }
}
