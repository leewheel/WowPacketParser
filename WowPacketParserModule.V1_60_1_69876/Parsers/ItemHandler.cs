using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;
using WowPacketParser.Store.Objects;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class ItemHandler
    {
        public static void ReadUIEventToast(Packet packet, params object[] args)
        {
            packet.ReadInt32("UiEventToastID", args);
            packet.ReadInt32("Asset", args);
        }

        // WoW Forever 1.60.1 SMSG_INVENTORY_CHANGE_FAILURE：
        // [u32 BagResult][2×PackedGuid128 Item][u8 ContainerBSlot]。
        // V6 fallback handler 把 BagResult 读成 1 字节（ReadByteE），导致后续 guid 错位
        // （9 字节最小包读 6 剩 3）；Forever 的 BagResult 是 u32（最小样本
        // 33 00 00 00 00 00 00 00 00 = BagResult 51 + 2 空 guid + slot 0）。
        // 79 个样本均无 V6 的 CantEquipLevel/PurchaseLevelTooLow 附加 Level 字段。
        [Parser(Opcode.SMSG_INVENTORY_CHANGE_FAILURE)]
        public static void HandleInventoryChangeFailure(Packet packet)
        {
            packet.ReadInt32E<InventoryResult>("BagResult");

            for (var i = 0; i < 2; ++i)
                packet.ReadPackedGuid128("Item", i);

            packet.ReadByte("ContainerBSlot");
        }
    }
}
