using WowPacketParser.Enums.Version.V1_60_1_71037;
using WowPacketParser.Misc;

namespace WowPacketParser.Enums.Version.V1_60_1_71139
{
    /// <summary>
    /// 1.60.1.71139（2026-11-26 起抓包）opcode 表：沿用 71037，仅覆盖实测差异。
    /// </summary>
    public static class Opcodes_1_60_1_71139
    {
        public static BiDictionary<Opcode, int> Opcodes(Direction direction)
        {
            var result = Opcodes_1_60_1_71037.Opcodes(direction);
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
