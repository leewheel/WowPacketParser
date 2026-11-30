using WowPacketParser.Enums;
using WowPacketParser.Hotfix;

// 1.60.1 的 Item hotfix 结构（2026-11-19 补）
//
// 修复的报错（修复前 dump_1.60.1.70938_2026-11-18_20-25-49）：
//   (Entry: 269716 TableHash: Item) has incorrect structure OR optional data.
//   PacketLength: 43 CurrentPosition: 39
//   且 IconFileDataID 被解成 -16777216（0xFF000000），ItemGroupSoundsID 才轮到 135641。
//
// 根因：V12 的 ItemHandler1200 用的是 12.0.0 布局，少了 ItemPetFoodID（int32，位于
// SheatheType 之后、SoundOverrideSubclassID 之前），于是从第 6 个字段起整体前移 4 字节。
//
// 布局来源：WoWDBDefs Item.dbd 的 LAYOUT 9A2A4834（BUILD 列表含 1.60.1.70938），
// 与服务端 DB2Metadata.h 的 ItemMeta（16 字段，LayoutHash 0x9A2A4834）逐项一致。
// 类型以 DB2Meta 为准：DBD 里没写 <TYPE> 的字段在 1.60.1 实际是 float
// （RecraftReagentCountPercentage 就是这样，别按名字当整数）。
//
// 实测核对（上面那条 PacketLength 43 的原始字节）：
//   02 00 00 00 | 0F | 01 | 15 | 03 | 00 00 00 00 | FF | D9 11 02 00 | 08 00 00 00 | ...
//   ClassID=2  SubclassID=15  Material=1  InventoryType=21  SheatheType=3
//   ItemPetFoodID=0  SoundOverrideSubclassID=-1  IconFileDataID=135641  ItemGroupSoundsID=8
// 逐项吻合。
//
// $noninline,id$ ⇒ HasIndexInData = false。
namespace WowPacketParserModule.V1_60_1_70938.Hotfix
{
    [HotfixStructure(DB2Hash.Item, HasIndexInData = false)]
    public class ItemEntry
    {
        public int ClassID { get; set; }
        public byte SubclassID { get; set; }
        public byte Material { get; set; }
        public sbyte InventoryType { get; set; }
        public byte SheatheType { get; set; }
        public int ItemPetFoodID { get; set; }
        public sbyte SoundOverrideSubclassID { get; set; }
        public int IconFileDataID { get; set; }
        public uint ItemGroupSoundsID { get; set; }
        public int ContentTuningID { get; set; }
        public int ModifiedCraftingReagentItemID { get; set; }
        public byte AmmunitionType { get; set; }
        public int CraftingQualityID { get; set; }
        public int ItemSquishEraID { get; set; }
        public float RecraftReagentCountPercentage { get; set; }
        public byte OrderSource { get; set; }
    }
}
