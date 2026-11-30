using System.Collections.Generic;
using WowPacketParser.Misc;
using WowPacketParser.Enums.Version.V3_80_2_69137;

namespace WowPacketParser.Enums.Version.V3_80_2_70522
{
    /// <summary>
    /// 国服泰坦重铸 3.80.2.70522 专用 opcode 表。
    ///
    /// 与 69137 的差别来自 2026-11-18 抓包实测（dump_3.80.2.70522_2026-11-18_15-17-07.pkt）：
    ///   0x3E0132 = uint32 entry，后紧跟 SMSG_QUERY_CREATURE_RESPONSE（Entry 与载荷一致）
    ///              → CMSG_CREATURE_QUERY
    ///   0x3E0133 = uint32 entry + packed guid128（2+10 字节）
    ///              → CMSG_GAMEOBJECT_QUERY
    ///   0x450010 = uint32 count + N × packed guid128
    ///              → CMSG_QUERY_PLAYER_NAMES
    ///
    /// 其余条目暂时沿用 69137 的派生表，逐组定标后再补。
    /// </summary>
    public static class Opcodes_3_8_0_70522
    {
        private static readonly Dictionary<Opcode, int> ClientOverrides = new()
        {
            { Opcode.CMSG_QUERY_CREATURE,     0x3E0132 },
            { Opcode.CMSG_QUERY_GAME_OBJECT,   0x3E0133 },
            { Opcode.CMSG_QUERY_PLAYER_NAMES, 0x450010 },
        };

        private static readonly Dictionary<Opcode, int> ServerOverrides = new();

        public static BiDictionary<Opcode, int> Opcodes(Direction direction)
        {
            var result = Opcodes_3_8_0.Opcodes(direction);
            var overrides = direction == Direction.ServerToClient ? ServerOverrides : ClientOverrides;

            foreach (var pair in overrides)
            {
                // 目标 opcode 若已被别的数值占用，先摘掉旧映射
                if (result.TryGetValue(pair.Key, out var existing) && existing != pair.Value)
                    result.Remove(pair.Key);

                // 目标数值若已被别的 opcode 占用，同样先摘掉，避免 BiDictionary 拒绝写入
                if (result.ContainsValue(pair.Value))
                {
                    Opcode holder = Opcode.NULL_OPCODE;
                    foreach (var kv in result)
                        if (kv.Value == pair.Value) { holder = kv.Key; break; }

                    if (holder != Opcode.NULL_OPCODE && holder != pair.Key)
                        result.Remove(holder);
                }

                result.Add(pair.Key, pair.Value);
            }

            return result;
        }
    }
}
