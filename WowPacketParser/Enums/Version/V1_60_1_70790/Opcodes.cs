using WowPacketParser.Enums.Version.V1_60_1_70338;
using WowPacketParser.Misc;

namespace WowPacketParser.Enums.Version.V1_60_1_70790
{
    public static class Opcodes_1_60_1_70790
    {
        private const int ServerMainGroup = 0x00470000;
        private const int ShiftFromIndex = 0x0100;

        public static BiDictionary<Opcode, int> Opcodes(Direction direction)
        {
            BiDictionary<Opcode, int> source = Opcodes_1_60_1_70338.Opcodes(direction);
            var result = new BiDictionary<Opcode, int>();

            foreach (var pair in source)
            {
                int value = pair.Value;
                if (direction == Direction.ServerToClient &&
                    (value & 0xFFFF0000) == ServerMainGroup &&
                    (value & 0xFFFF) >= ShiftFromIndex)
                {
                    value += 1;
                }

                result.Add(pair.Key, value);
            }

            // 与 70862/70888 同世代的 24 个「retail 表里没有、客户端实际收发」的 opcode
            // （详见 V1_60_1_70888/Opcodes.cs 的说明）。此处同步补录，保证 70790 dump 也能
            // 用 Release70790UnmappedHandler 里的结构解析，而不是退化成 hexdump。
            if (direction == Direction.ClientToServer)
            {
                result.Add(Opcode.CMSG_UNKNOWN_4400A8, 0x004400A8);
                result.Add(Opcode.CMSG_UNKNOWN_4400C6, 0x004400C6);
                result.Add(Opcode.CMSG_UNKNOWN_4400CC, 0x004400CC);
                result.Add(Opcode.CMSG_UNKNOWN_4400E0, 0x004400E0);
                result.Add(Opcode.CMSG_UNKNOWN_4400EB, 0x004400EB);
                result.Add(Opcode.CMSG_UNKNOWN_4400EC, 0x004400EC);
                result.Add(Opcode.CMSG_UNKNOWN_4400FB, 0x004400FB);
                result.Add(Opcode.CMSG_UNKNOWN_4400FF, 0x004400FF);
                result.Add(Opcode.CMSG_UNKNOWN_440111, 0x00440111);
                result.Add(Opcode.CMSG_UNKNOWN_440125, 0x00440125);
                result.Add(Opcode.CMSG_UNKNOWN_440136, 0x00440136);
                result.Add(Opcode.CMSG_UNKNOWN_44013C, 0x0044013C);
                result.Add(Opcode.CMSG_UNKNOWN_440179, 0x00440179);
                result.Add(Opcode.CMSG_UNKNOWN_44017F, 0x0044017F);
                result.Add(Opcode.CMSG_UNKNOWN_44019A, 0x0044019A);
                result.Add(Opcode.CMSG_UNKNOWN_44019F, 0x0044019F);
            }
            else
            {
                result.Add(Opcode.SMSG_UNKNOWN_470052, 0x00470052);
                result.Add(Opcode.SMSG_UNKNOWN_4700F6, 0x004700F6);
            }

            return result;
        }
    }
}
