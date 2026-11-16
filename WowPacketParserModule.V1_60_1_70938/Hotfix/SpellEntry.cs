using WowPacketParser.Enums;
using WowPacketParser.Hotfix;

// 1.60.1 的 Spell / SpellName hotfix 结构（2026-11-17 补）
//
// 背景：官服在 SMSG_HOTFIX_CONNECT 里会下发 Spell/SpellName 等表的增量行，就是这些行让
// 客户端认识 DB2 里没有的技能（例如 RecordID 431、432、1242139）。我们的 1.60 模块此前
// 没有注册任何 Hotfix 结构，全部落到 HotfixHandler 的 default 分支变成 HotfixBlob（十六进制转储），
// 服务端拿不到结构化字段 ⇒ 技能数据永远是缺的。
//
// 字段顺序按 WoWDBDefs 的 1.60 布局（Spell.dbd 的 LAYOUT E3D134FB / SpellName.dbd 的对应布局）：
//   Spell     : $noninline,id$ID<32> | NameSubtext_lang | Description_lang | AuraDescription_lang
//   SpellName : $noninline,id$ID<32> | Name_lang
// `$noninline,id$` 表示 ID 不在数据体内，由 HotfixRecord 的 RecordID 提供 ⇒ HasIndexInData = false。
//
// 实测核对（dump_1.60.1.70938_2026-11-16_19-14-11，Entry 9005，Size 170）：
//   blob 首字节 0x00（NameSubtext 为空），随后是 UTF-8 中文描述，结尾 0x00 0x00（AuraDescription 空），
//   与上面的字段顺序完全吻合，不是猜的。
namespace WowPacketParserModule.V1_60_1_70938.Hotfix
{
    [HotfixStructure(DB2Hash.Spell, HasIndexInData = false)]
    public class SpellEntry
    {
        public string NameSubtext { get; set; }
        public string Description { get; set; }
        public string AuraDescription { get; set; }
    }

    [HotfixStructure(DB2Hash.SpellName, HasIndexInData = false)]
    public class SpellNameEntry
    {
        public string Name { get; set; }
    }
}
