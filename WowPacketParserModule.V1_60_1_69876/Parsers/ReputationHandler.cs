using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class ReputationHandler
    {
        // WoW Forever 1.60.1 SMSG_SET_FACTION_STANDING：
        // 结构以服务端 TrinityCoreForever `ReputationPackets.cpp` 为权威：
        //   f32 BonusFromAchievementSystem
        //   u32 Count
        //   Count × FactionStandingData = { i32 Index, i32 Change, i32 Standing, i32 0 }
        //   bits(1) ShowVisual + FlushBits
        // 实测 9 个样本（均 Count=1、25 字节）如：
        //   00 00 00 00 | 01 00 00 00 | 13 00 00 00 | 64 00 00 00 | c8 00 00 00 | 00 00 00 00 | 80
        //   = bonus 0, count 1, {Index 19, Change 100, Standing 200, 0}, ShowVisual=1。
        // 旧实现把条目当 3 个 i32（错把 Change 标成 Standing），于是 ShowVisual 前移 4 字节
        // 读到条目末尾的 0、并把真正的位字节 0x80 误读成一个值恒为 0x80000000 的 "Unk1601_1"。
        // 4 + 4 + 16×Count + 1 = 25（Count=1）逐字节闭合。
        [Parser(Opcode.SMSG_SET_FACTION_STANDING)]
        public static void HandleSetFactionStanding(Packet packet)
        {
            packet.ReadSingle("BonusFromAchievementSystem");

            var count = packet.ReadInt32("Count");
            for (var i = 0; i < count; ++i)
            {
                packet.ReadInt32("Index", i);
                packet.ReadInt32("Change", i);
                packet.ReadInt32("Standing", i);
                packet.ReadInt32("Unused", i); // 服务端此处恒写 int32(0)
            }

            packet.ResetBitReader();
            packet.ReadBit("ShowVisual");
        }
    }
}
