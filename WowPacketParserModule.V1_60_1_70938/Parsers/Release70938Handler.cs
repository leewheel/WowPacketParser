using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

// 1.60.1.70938（2026-11-15 抓包）专属模块。
//
// 实测结论（2026-11-15，dump_1.60.1.70938_2026-11-15_16-05-59.pkt，13111 包）：
//   * opcode 布局初版沿用 70888 的派生规则（0x47 主段自 index 0x0124 起 +1），
//     实跑 13110/13111 成功、0 skipped、0 without structure ⇒ 该规则对本版成立。
//   * 通用 handler：fallback 链 70938 -> 70888 -> 70862 -> 70790 -> 69876，复用已修好的 handler。
//
// 本文件只放 70938 独有、70888 里没有的新报文 handler。语义未确认的部分用 ReadBytes
// 原样保留，不伪造字段、不吞数据。
namespace WowPacketParserModule.V1_60_1_70938.Parsers
{
    public static class Release70938Handler
    {
        private static void ReadRemaining(Packet packet, string name)
        {
            var left = (int)(packet.Length - packet.Position);
            if (left > 0)
                packet.ReadBytes(name, left);
        }

        // 70938 实测 SMSG_LOGOUT_COMPLETE 长度 = 1 字节；
        // 70888 及更早该包是 0 字节空包，全仓一直没有对应 handler（不读也不剩，蒙混过关），
        // 到 70938 多出 1 字节就暴露成「Packet not fully read, 剩 1 字节」。
        // 该字节语义未在服务端 Opcodes.h / 抓包样本中确认，按原始字节保留，不伪造字段名。
        [Parser(Opcode.SMSG_LOGOUT_COMPLETE)]
        public static void HandleLogoutComplete(Packet packet)
        {
            ReadRemaining(packet, "LogoutCompleteData");
        }
    }
}
