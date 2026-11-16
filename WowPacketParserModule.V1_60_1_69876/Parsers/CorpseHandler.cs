using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class CorpseHandler
    {
        // WoW Forever 1.60.1 SMSG_CORPSE_LOCATION：32 字节。
        // [byte0: bit Valid + 7bit 填充（ReadPackedGuid128 的 ReadByte 会丢弃）]
        // [PackedGuid128 Player（mask@byte1-2 + 7 数据字节）][i32 ActualMapID][i32 MapID]
        // [PackedGuid128 Transport（样本恒空 = 2 字节 0x0000）][Vector3 Position]
        // 与 V7 fallback 的差异：Forever 把 MapID/Transport 移到 Position 之前
        // （V7 序是 ActualMapID → Position → MapID → Transport）。按 V7 序读出的
        // Position/MapID 为垃圾值并在 Transport 处 EOF。3 个样本（2×Valid=True +
        // 1×Valid=False 全零）按本布局 1+9+4+4+2+12=32 精确闭合；
        // 坐标值 (3406.5, 1967.6, 874.9) 为合理世界坐标。
        [Parser(Opcode.SMSG_CORPSE_LOCATION)]
        public static void HandleCorpseLocation(Packet packet)
        {
            packet.ReadBit("Valid");
            packet.ReadPackedGuid128("Player");
            packet.ReadInt32("ActualMapID");
            packet.ReadInt32("MapID");
            packet.ReadPackedGuid128("Transport");
            packet.ReadVector3("Position");
        }
    }
}
