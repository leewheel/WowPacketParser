using WowPacketParser.Enums.Version.V1_60_1_70888;
using WowPacketParser.Misc;

namespace WowPacketParser.Enums.Version.V1_60_1_70862
{
    public static class Opcodes_1_60_1_70862
    {
        // 1.60.1.70862 与 1.60.1.70888 是同一客户端世代的相邻抓包，opcode 表逐项一致：
        //   * 两个 dump 的 server opcode 载荷指纹在偏移 0 时 115/168 吻合；
        //   * 同名 opcode 的 wire 值差分在 CMSG 侧全为 0、SMSG 侧只有 0x47 主段
        //     index >= 0x0124 的 +1；
        //   * 未映射的 24 个 wire 值在两个 dump 里完全相同（49 vs 66 包）。
        // 因此直接复用 70888 的实现（含 +1 起点修正与 24 个未映射 opcode 的补录），
        // 避免两份表各自漂移。
        public static BiDictionary<Opcode, int> Opcodes(Direction direction)
        {
            return Opcodes_1_60_1_70888.Opcodes(direction);
        }
    }
}
