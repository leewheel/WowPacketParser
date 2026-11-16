using WowPacketParser.Enums;
using WowPacketParser.Hotfix;

// 1.60.1 的 SpellDuration 专属结构（2026-11-17 补）
//
// 为什么必须单独写：1.60 模块的 Hotfix 结构由 HotfixStoreMgr.LoadStores(asm) 扫描**本模块程序集**
// 注册，而 LoadStores 只对当前 build 的模块调用。所以 V8/V9/V12 里那些 SpellDuration 结构对 1.60
// 根本不可见 —— 1.60 的 SpellDuration 一直落到 HotfixBlobHandler 内部的 switch(type)，
// 走 case DB2Hash.SpellDuration -> SpellDurationHandler1200()，那个 handler 只读 3 个字段：
//   Duration / MaxDuration / DurationPerResource
// 而 1.60.1.70707 之后这条记录是 4 个 inline 字段（16 字节），于是每次解析都剩 4 字节：
//   (Entry: 427 TableHash: SpellDuration) has incorrect structure OR optional data.
//   PacketLength: 16 CurrentPosition: 12
//
// 正确布局（以服务端 DB2Structure.h 的 SpellDurationEntry 为准，LAYOUT 4FDF0951）：
//   ID(noninline) | Duration | DurationPerLevel | MaxDuration | DurationPerResource
// 注意 WoWDBDefs 里 SpellDuration.dbd 的 1.60 段还是旧的 3 字段（没有 DurationPerLevel），
// **不能照它写**，否则少读一列、后面全部错位。
//
// ID 不在数据体内、由 HotfixRecord 的 RecordID 提供 => HasIndexInData = false。
//
// 实测核对（dump_1.60.1.70938_2026-11-16_19-14-11，Entry 427，Size 16）：
//   60 EA 00 00 | 60 EA 00 00 | C0 27 09 00 | 00 00 00 00
//   = 60000 / 60000 / 600000 / 0  —— 正好 4 个 int32、共 16 字节，与上面的字段数吻合。
namespace WowPacketParserModule.V1_60_1_70888.Hotfix
{
    [HotfixStructure(DB2Hash.SpellDuration, HasIndexInData = false)]
    public class SpellDurationEntry
    {
        public int Duration { get; set; }
        public int DurationPerLevel { get; set; }
        public int MaxDuration { get; set; }
        public int DurationPerResource { get; set; }
    }
}
