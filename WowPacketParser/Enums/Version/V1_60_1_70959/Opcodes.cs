using WowPacketParser.Enums.Version.V1_60_1_70938;
using WowPacketParser.Misc;

namespace WowPacketParser.Enums.Version.V1_60_1_70959
{
    /// <summary>
    /// 1.60.1.70959（2026-11-19 抓包）opcode 表：沿用 70938 的派生规则，只补实测差异。
    /// </summary>
    public static class Opcodes_1_60_1_70959
    {
        public static BiDictionary<Opcode, int> Opcodes(Direction direction)
        {
            var result = Opcodes_1_60_1_70938.Opcodes(direction);

            if (direction == Direction.ServerToClient)
            {
                // 70938 基表给的是 0x4700ED；70959 实测 wire 值 0x4700EE。
                // 判据：载荷 = Sender(guid) + Earner(guid) + AchievementID(u32) + Time(u32)
                //       + EarnerNativeRealm(u32) + EarnerVirtualRealm(u32) + 1 bit = 35 字节，
                //       与 AchievementPackets.cpp AchievementEarned::Write 逐字段吻合。
                Override(result, Opcode.SMSG_ACHIEVEMENT_EARNED, 0x004700EE);
            }

            return result;
        }

        private static void Override(BiDictionary<Opcode, int> dict, Opcode opcode, int value)
        {
            if (dict.TryGetValue(opcode, out var existing) && existing != value)
                dict.Remove(opcode);

            if (dict.ContainsValue(value))
            {
                Opcode holder = Opcode.NULL_OPCODE;
                foreach (var kv in dict)
                    if (kv.Value == value) { holder = kv.Key; break; }

                if (holder != Opcode.NULL_OPCODE && holder != opcode)
                    dict.Remove(holder);
            }

            dict.Add(opcode, value);
        }
    }
}
