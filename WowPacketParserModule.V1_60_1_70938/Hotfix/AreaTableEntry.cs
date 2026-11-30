using WowPacketParser.Enums;
using WowPacketParser.Hotfix;

// 1.60.1 的 AreaTable hotfix 结构（2026-11-19 补）
//
// 布局来源：WoWDBDefs AreaTable.dbd 的 LAYOUT 9995B797（BUILD 列表含 1.60.1.70938），
// 与服务端 DB2Metadata.h 的 AreaTableMeta（24 字段，LayoutHash 0x9995B797）逐项一致。
//
// 两个容易踩的点：
//   1) ZoneName 在 DB2Meta 里是 FT_STRING_NOT_LOCALIZED（全语言共用一份），
//      AreaName 才是 FT_STRING（本地化）。DBD 里写作 ZoneName / AreaName_lang。
//      读的字节形式一样（都是 C 字符串），差别只在写库：ZoneName 只进主表，
//      AreaName 要主表 + area_table_locale 成对写。
//   2) 4.3 之后插入的 ExplorationLevel（sbyte）在旧版 handler 里没有，
//      漏了它会从 ContinentID 之后整体错位。
//   3) Ambient_multiplier 在 DBD 里没有 <TYPE> 标注，但 DB2Meta 是 FT_FLOAT
//      （不是 string，别被名字里的下划线骗了）。
//
// $noninline,id$ ⇒ HasIndexInData = false。
namespace WowPacketParserModule.V1_60_1_70938.Hotfix
{
    [HotfixStructure(DB2Hash.AreaTable, HasIndexInData = false)]
    public class AreaTableEntry
    {
        public string ZoneName { get; set; }
        public string AreaName { get; set; }
        public ushort ContinentID { get; set; }
        public ushort ParentAreaID { get; set; }
        public short AreaBit { get; set; }
        public byte SoundProviderPref { get; set; }
        public byte SoundProviderPrefUnderwater { get; set; }
        public ushort AmbienceID { get; set; }
        public ushort UwAmbience { get; set; }
        public ushort ZoneMusic { get; set; }
        public ushort UwZoneMusic { get; set; }
        public sbyte ExplorationLevel { get; set; }
        public ushort IntroSound { get; set; }
        public uint UwIntroSound { get; set; }
        public byte FactionGroupMask { get; set; }
        public float AmbientMultiplier { get; set; }
        public int MountFlags { get; set; }
        public int PvpCombatWorldStateID { get; set; }
        public byte WildBattlePetLevelMin { get; set; }
        public byte WildBattlePetLevelMax { get; set; }
        public byte WindSettingsID { get; set; }
        public int ContentTuningID { get; set; }

        [HotfixArray(2)]
        public int[] Flags { get; set; }

        [HotfixArray(4)]
        public ushort[] LiquidTypeID { get; set; }
    }
}
