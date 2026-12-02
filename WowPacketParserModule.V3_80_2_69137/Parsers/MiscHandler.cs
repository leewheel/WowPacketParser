using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;

namespace WowPacketParserModule.V3_80_2_69137.Parsers
{
    /// <summary>
    /// 国服经典服 3.80.2 (build 69137) 专用解析器。
    ///
    /// 【本模块的定位】
    /// 本模块是 3.80.2 的完全独立主模块（VersionDefiningBuild = V3_80_2_69137），
    /// 不引用任何其它版本（V5_5_0/V5_5_3 等）的 handler。分发规则：
    ///   1. 查本模块 (V3_80_2_69137, opcode) 的 [Parser] 方法；
    ///   2. 未命中则走主 exe 的默认 (Zero) handler。
    ///
    /// 本模块的全部解析能力来自 Parsers/ 下自带的业务 handler 与本模块自己的
    /// UpdateFields 副本（UpdateFields/V3_80_2_69137，命名空间含 V3_80_2_69137 是
    /// WPP 加载机制所需，与 GetUpdateFieldDictionaryBuild 返回值一致）。
    ///
    /// 【国服独有的 opcode 覆盖】
    /// 国服 3.8 的 opcode 低段 = V5_5_3 低段 +0x0C0000，高段独立重排。
    /// 已在 Opcodes_3_8_0.cs 中覆盖：任务段 0x6400xx、对象更新 0x5C0000、光环 0x660011。
    ///
    /// 【handler 编写约定】
    ///   - 类必须 public static（加载器要求 IsAbstract && IsPublic）；
    ///   - 方法必须 public static，第一个参数类型为 Packet；
    ///   - 用 [Parser(Opcode.XXX)] 标注，Opcode 枚举名与 V5_5_3 相同。
    ///
    /// 【示例】为 3.80.2 结构不同的包写覆盖 handler：
    /// </summary>
    public static class MiscHandler
    {
        // [Parser(Opcode.SMSG_PONG)]
        // public static void HandlePong(Packet packet)
        // {
        //     // 3.80.2 的 SMSG_PONG 结构与标准不同，按实际结构读取。
        //     packet.ReadInt32("Serial");
        // }

        /// <summary>
        /// 3.80.2 线上 SMSG_LATENCY_REPORT_PING / CMSG_LATENCY_REPORT：
        /// 服务端 TitanReforgeSource 里是空结构（STATUS_UNHANDLED），只能按实测反推。
        /// 实测（70522 抓包共 267 对）长度恒为 8 + Count × 21：
        ///   50 / 71 / 92 / ... 134 / 155 / ... 218 全部满足 (len - 8) % 21 == 0。
        /// 每条 21 字节 = {u32 IpAddress, u32 Latency, u64 Timestamp, u32 UnkUInt32, u8 UnkByte}。
        /// </summary>
        [Parser(Opcode.SMSG_LATENCY_REPORT_PING)]
        [Parser(Opcode.CMSG_LATENCY_REPORT)]
        public static void HandleLatencyReportPing(Packet packet)
        {
            var index = packet.ReadUInt32("Index");
            var count = packet.ReadUInt32("Count");

            // 防御：Count 与剩余长度不一致时按剩余长度取，避免越界并把整包标记为错误
            var fit = (uint)(packet.Length - packet.Position) / 21;
            if (count > fit)
                count = fit;

            for (var i = 0; i < count; ++i)
            {
                packet.ReadUInt32("IpAddress", i);
                packet.ReadUInt32("Latency", i);
                packet.ReadUInt64("Timestamp", i);
                packet.ReadUInt32("UnkUInt32", i);
                packet.ReadByte("UnkByte", i);
            }

            if (packet.Position < packet.Length)
                packet.AddValue("UnparsedTrailingBytes", packet.Length - packet.Position);

            _ = index;
        }

        /// <summary>
        /// 3.80.2 权威 opcode 表未登记、但线上确实存在的三个编号（详见 Opcodes_3_80_2_70522 的 *Extra 表）。
        /// 实测载荷：
        ///   SMSG 0x4600C0  21 字节 = packedguid128 + packedguid128 + 0x3C + uint8（59 次，全为同一对 GUID 顺序）
        ///   CMSG 0x3E00C8  15 字节 = uint32(1) + packedguid128 + 0x3C + uint8 + 0x00
        ///   CMSG 0x3E00CA  11 字节 = packedguid128
        /// </summary>
        [Parser(Opcode.SMSG_SET_MAX_WEEKLY_QUANTITY_3_80_2)]
        public static void HandleSetMaxWeeklyQuantityCompanion(Packet packet)
        {
            // 3.80.2 实测：两个 packedGuid + 1 字节（总量 20/21/22 字节，随 guid 长度变化）。
            packet.ReadPackedGuid128("Guid");
            packet.ReadPackedGuid128("TargetGuid");
            packet.ReadByte("Quantity");
        }

        [Parser(Opcode.CMSG_SET_MAX_WEEKLY_QUANTITY)]
        public static void HandleClientSetMaxWeeklyQuantity(Packet packet)
        {
            // 3.80.2 实测：包体恒 15 字节 = u32(恒 1) + packedGuid(9) + 2 字节（59/59 样本）。
            packet.ReadUInt32("UnkUInt32");   // 实测恒为 1
            packet.ReadPackedGuid128("Guid");
            packet.ReadByte("UnkByte");       // 实测恒为 0x3C
            packet.ReadByte("Quantity");
        }

        [Parser(Opcode.CMSG_LOOT_GONE)]
        public static void HandleClientLootGone(Packet packet)
        {
            packet.ReadPackedGuid128("LootGuid");
        }
    }
}
