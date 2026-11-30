using WowPacketParser.Enums;
using WowPacketParser.Hotfix;

// 1.60.1 的 SkillLineAbility hotfix 结构（2026-11-19 补）
//
// 布局来源：WoWDBDefs SkillLineAbility.dbd 的 LAYOUT 224F7EA0（BUILD 列表含 1.60.1.70938），
// 与服务端 DB2Metadata.h 的 SkillLineAbilityMeta 逐项一致：
//   18 字段，LayoutHash 0x224F7EA0，IndexField = 2。
//
// 与前几张表不同的三点：
//   1) 这里**没有** `$noninline,id$`，ID 就在数据体第 3 个字段（IndexField = 2），
//      前面还有两个字符串 AbilityVerb / AbilityAllVerb ⇒ HasIndexInData = true。
//      HotfixRecord 的 RecordID 与数据体内的 ID 应当是同一个值，可用来交叉校验。
//   2) 末尾是**两个** int32[2] 数组：Field_5_5_4_67090_014（DBD 里仍是未命名占位）
//      和 RaceMasks。旧版 handler 只有 RaceMask[2]，少读前者会短 8 字节。
//      Field_5_5_4_67090_014 的含义 DBD 未命名，按原样保留，不臆造语义。
//   3) ClassMask 是单个 int32（不是数组）；RaceMask 才是 2 元数组。
namespace WowPacketParserModule.V1_60_1_70938.Hotfix
{
    [HotfixStructure(DB2Hash.SkillLineAbility, HasIndexInData = true)]
    public class SkillLineAbilityEntry
    {
        public string AbilityVerb { get; set; }
        public string AbilityAllVerb { get; set; }
        public uint ID { get; set; }
        public short SkillLine { get; set; }
        public int Spell { get; set; }
        public short MinSkillLineRank { get; set; }
        public int ClassMask { get; set; }
        public int SupercedesSpell { get; set; }
        public int AcquireMethod { get; set; }
        public short TrivialSkillLineRankHigh { get; set; }
        public short TrivialSkillLineRankLow { get; set; }
        public int Flags { get; set; }
        public sbyte NumSkillUps { get; set; }
        public short UniqueBit { get; set; }
        public short TradeSkillCategoryID { get; set; }
        public short SkillupSkillLineID { get; set; }

        [HotfixArray(2)]
        public int[] Field_5_5_4_67090_014 { get; set; }

        [HotfixArray(2)]
        public int[] RaceMasks { get; set; }
    }
}
