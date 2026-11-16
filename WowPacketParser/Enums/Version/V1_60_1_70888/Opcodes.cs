using WowPacketParser.Enums.Version.V1_60_1_70338;
using WowPacketParser.Misc;

namespace WowPacketParser.Enums.Version.V1_60_1_70888
{
    public static class Opcodes_1_60_1_70888
    {
        private const int ServerMainGroup = 0x00470000;
        // 0x47 主段的 +1 起点实测为 index 0x0124（70338 视角），不是 0x0100：
        // 用同名 opcode 在 70532 / 70888 两个抓包里的 wire 值做差分，index < 0x0124 的项
        // 差分全部为 0（如 SMSG_DEBUG_MENU_MANAGER_FULL_UPDATE 0x470100、
        // SMSG_ADD_LOSS_OF_CONTROL 0x47011D 两版一致），从 SMSG_SET_TIME_ZONE_INFORMATION
        // 0x470124 → 0x470125 开始才是 +1（63 项验证）。
        private const int ShiftFromIndex = 0x0124;

        // 1.60.1.70888（2026-11-12 抓包）：与 70862 抓包逐 opcode 载荷指纹对照
        // （70862 48082 包 vs 70888 27996 包，偏移 0 时 115/168 个 server opcode 模态长度吻合，
        // 偏移 ±1/±2/±3 全部退化到个位数）⇒ opcode 表与 70862 完全相同，同为
        // 0x47 主段自 index 0x0100 起整体 +1。独立实现便于后续 build 再偏移时单独调整。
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

            // 1.60.1.70862/70888 客户端实际收发、但 70338 基表（源自零售 Opcodes.h）里没有的
            // opcode。逐项核对：这些 wire 值在 70425/70532 抓包中出现 0 次，在 70862/70888 中
            // 合计 49 包，服务端 Opcodes.h / ClassicClientOpcodes.inc 均无记录 —— 属于该客户端
            // 版本新增或改号、且零售端无同名的包。补进表里后它们从 NotParsed（只有 hexdump、
            // 无字段）转为正常结构化解析，包体不再被当成未知块丢弃。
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
