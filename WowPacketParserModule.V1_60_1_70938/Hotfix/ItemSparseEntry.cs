using WowPacketParser.Enums;
using WowPacketParser.Hotfix;

// 1.60.1 的 ItemSparse hotfix 结构（2026-11-19 补）
//
// 为什么必须有：V12 的 HotfixHandler 里 case DB2Hash.ItemSparse 调的是 ItemSparseHandler1200，
// 那是 12.0.0 的布局（首字段是 int64 AllowableRace、共 67 个属性、末尾没有 AmmunitionType），
// 与 1.60.1 完全不同 ⇒ 读到 322 字节就错位。1.60.1 模块注册本结构后，
// HotfixHandler.ReadHotfix 里 "先问 HotfixStoreMgr" 的旁路会优先命中这里，绕开 V12 的 switch。
//
// 布局来源（三处交叉验证，完全一致）：
//   1) WoWDBDefs definitions/ItemSparse.dbd 的 LAYOUT 6FCC3191（BUILD 列表含 1.60.1.70938）
//   2) 服务端 TrinityCoreForever/src/server/game/DataStores/DB2Metadata.h 的 ItemSparseMeta
//      （LayoutHash = 0x6FCC3191，FileCount/FieldCount 均 68）
//   3) 实测 ItemSparse.db2 的 columnMeta：68 个字段全部 CompressionType = None（无位打包），
//      逐字段 BitOffset 与 DBD 顺序一一对应，字段数据合计 322 字节
//      （header 的 RecordSize=352 是稀疏模式下的"最大记录长度"，不是固定步长，别拿它当字段总长）
//
// 列名按 TrinityCore 的 hotfixes.item_sparse 建表脚本
// （sql/base/dev/hotfixes_database.sql）取，不用 DBD 的原始名，这样 WPP 生成的
// INSERT 能直接导入，不需要二次改名：
//   DBD 名                     -> TC 列名
//   StatModifier_bonusStat     -> StatModifierBonusStat（数组 -> 1..10）
//   OppositeFactionItemID      -> FactionRelated
//   Gem_properties             -> GemProperties
//   Socket_match_enchantment_ID-> SocketMatchEnchantmentId
//   DamageType                 -> DamageDamageType
//   ZoneBound / SocketType 等  -> 数组 -> 1..N
//
// $noninline,id$ ⇒ ID 不在数据体内，由 HotfixRecord.RecordID 提供，故 HasIndexInData = false。
//
// 数值核对（Document/DB2_TO_CSV/ItemSparse.1.60.1.70938.csv，ID 25 破损的短剑）：
//   DmgVariance=0.6 SellPrice=7 BuyPrice=35 VendorStackCount=1 PriceVariance=1
//   PriceRandomValue=1 Flags=24576 ItemDelay=1900 ItemLevel=2 AllowableClass=-1
//   SheatheType=3 Material=1 RequiredLevel=1 InventoryType=21 OverallQualityID=1
// 与按本结构顺序读出的原始字节逐项吻合。
namespace WowPacketParserModule.V1_60_1_70938.Hotfix
{
    [HotfixStructure(DB2Hash.ItemSparse, HasIndexInData = false)]
    public class ItemSparseEntry
    {
        public string Description { get; set; }
        public string Display3 { get; set; }
        public string Display2 { get; set; }
        public string Display1 { get; set; }
        public string Display { get; set; }
        public int ExpansionID { get; set; }
        public float DmgVariance { get; set; }
        public int LimitCategory { get; set; }
        public uint DurationInInventory { get; set; }
        public float QualityModifier { get; set; }
        public uint BagFamily { get; set; }
        public int StartQuestID { get; set; }
        public int LanguageID { get; set; }
        public float ItemRange { get; set; }

        [HotfixArray(10)]
        public float[] StatPercentageOfSocket { get; set; }

        [HotfixArray(10)]
        public int[] StatPercentEditor { get; set; }

        [HotfixArray(10)]
        public int[] StatModifierBonusStat { get; set; }

        public int Stackable { get; set; }
        public int MaxCount { get; set; }
        public int MinReputation { get; set; }
        public uint RequiredAbility { get; set; }

        [HotfixArray(2)]
        public int[] AllowableRace { get; set; }

        public uint SellPrice { get; set; }
        public uint BuyPrice { get; set; }
        public uint VendorStackCount { get; set; }
        public float PriceVariance { get; set; }
        public float PriceRandomValue { get; set; }

        [HotfixArray(5)]
        public int[] Flags { get; set; }

        public int FactionRelated { get; set; }
        public int ModifiedCraftingReagentItemID { get; set; }
        public int ContentTuningID { get; set; }
        public int PlayerLevelToItemLevelCurveID { get; set; }
        public int ItemLevelOffsetCurveID { get; set; }
        public int ItemLevelOffsetItemLevel { get; set; }
        public int ItemSquishEraID { get; set; }
        public ushort ItemNameDescriptionID { get; set; }
        public ushort RequiredTransmogHoliday { get; set; }
        public ushort RequiredHoliday { get; set; }
        public ushort GemProperties { get; set; }
        public ushort SocketMatchEnchantmentId { get; set; }
        public ushort TotemCategoryID { get; set; }
        public ushort InstanceBound { get; set; }

        [HotfixArray(2)]
        public ushort[] ZoneBound { get; set; }

        public ushort ItemSet { get; set; }
        public ushort LockID { get; set; }
        public ushort PageID { get; set; }
        public ushort ItemDelay { get; set; }
        public ushort MinFactionID { get; set; }
        public ushort RequiredSkillRank { get; set; }
        public ushort RequiredSkill { get; set; }
        public ushort ItemLevel { get; set; }
        public short AllowableClass { get; set; }
        public byte ArtifactID { get; set; }
        public byte SpellWeight { get; set; }
        public byte SpellWeightCategory { get; set; }

        [HotfixArray(3)]
        public byte[] SocketType { get; set; }

        public byte SheatheType { get; set; }
        public byte Material { get; set; }
        public byte PageMaterialID { get; set; }
        public byte Bonding { get; set; }
        public byte DamageDamageType { get; set; }
        public byte ContainerSlots { get; set; }
        public byte RequiredPVPMedal { get; set; }
        public sbyte RequiredPVPRank { get; set; }
        public sbyte RequiredLevel { get; set; }
        public sbyte InventoryType { get; set; }
        public sbyte OverallQualityID { get; set; }
        public byte AmmunitionType { get; set; }
    }
}
