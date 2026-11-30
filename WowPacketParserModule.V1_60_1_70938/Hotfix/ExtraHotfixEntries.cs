using WowPacketParser.Enums;
using WowPacketParser.Hotfix;

// 1.60.1.70938 的其余 hotfix 表结构（2026-11-19 批量补）
//
// 生成方式：scripts/gen_hotfix_entry.py 的批量版
//   字段名/顺序 <- WoWDBDefs 里含 BUILD 1.60.1.70938 的 LAYOUT
//   类型/数组/符号 <- 服务端 DB2Metadata.h 的 <Table>Meta.Fields
//   数量比对基准 <- FileFieldCount（不是 FieldCount：后者含 $noninline,relation$ 的父索引字段，
//                    那个字段不在数据体里，多算一个就会全表错位）
//
// 这些表此前在 HotfixHandler 里既没有 case 也没有结构，全部落到 HotfixBlob（十六进制转储）。
// 本文件只做"按真实布局读出来"，不臆造任何字段语义；字段名里的 Field_x_y_z_nnn 是 DBD 的未命名占位。

namespace WowPacketParserModule.V1_60_1_70938.Hotfix
{
    // SpellActionBarPref  LAYOUT 45039384
    [HotfixStructure(DB2Hash.SpellActionBarPref, HasIndexInData = false)]
    public class SpellActionBarPrefEntry
    {
        public int SpellID { get; set; }
        public ushort PreferredActionBarMask { get; set; }
    }

    // TradeSkillItem  LAYOUT 05D8D675
    [HotfixStructure(DB2Hash.TradeSkillItem, HasIndexInData = false)]
    public class TradeSkillItemEntry
    {
        public ushort ItemLevel { get; set; }
    }

    // CooldownSetSpell  LAYOUT 0AC7B8F5
    [HotfixStructure(DB2Hash.CooldownSetSpell, HasIndexInData = true)]
    public class CooldownSetSpellEntry
    {
        public uint ID { get; set; }
        public int CooldownSetID { get; set; }
        public int SpellID { get; set; }
        public byte Category { get; set; }
        public int PlayerConditionID { get; set; }
        public int OrderIndex { get; set; }
        public int Flags { get; set; }
        public int SpellCategoryID { get; set; }
        public int EquipSlot { get; set; }
        public int Field_12_1_0_68209_009 { get; set; }
    }

    // CreatureDifficultyTreasure  LAYOUT 75E963A9
    [HotfixStructure(DB2Hash.CreatureDifficultyTreasure, HasIndexInData = false)]
    public class CreatureDifficultyTreasureEntry
    {
        public int PlayerConditionID { get; set; }
        public int Field_10_0_0_45141_000 { get; set; }
    }

    // SoundKitEntry  LAYOUT 8F82FF7D
    [HotfixStructure(DB2Hash.SoundKitEntry, HasIndexInData = false)]
    public class SoundKitEntryEntry
    {
        public uint SoundKitID { get; set; }
        public int FileDataID { get; set; }
        public byte Frequency { get; set; }
        public float Volume { get; set; }
        public int PlayerConditionID { get; set; }
    }

    // SpellVisualKitEffect  LAYOUT E3206CA2
    [HotfixStructure(DB2Hash.SpellVisualKitEffect, HasIndexInData = false)]
    public class SpellVisualKitEffectEntry
    {
        public int EffectType { get; set; }
        public int Effect { get; set; }
    }

    // SpellVisualEvent  LAYOUT 865F512E
    [HotfixStructure(DB2Hash.SpellVisualEvent, HasIndexInData = false)]
    public class SpellVisualEventEntry
    {
        public int StartEvent { get; set; }
        public int EndEvent { get; set; }
        public int StartMinOffsetMs { get; set; }
        public int StartMaxOffsetMs { get; set; }
        public int EndMinOffsetMs { get; set; }
        public int EndMaxOffsetMs { get; set; }
        public int TargetType { get; set; }
        public int SpellVisualKitID { get; set; }
        public int StartEmpowerStage { get; set; }
        public int EndEmpowerStage { get; set; }
    }

    // GlobalStrings  LAYOUT D40F6D96
    [HotfixStructure(DB2Hash.GlobalStrings, HasIndexInData = false)]
    public class GlobalStringsEntry
    {
        public string BaseTag { get; set; }
        public string TagText { get; set; }
        public int Flags { get; set; }
    }

    // ItemDisplayInfo  LAYOUT 9F3AB8A9
    [HotfixStructure(DB2Hash.ItemDisplayInfo, HasIndexInData = false)]
    public class ItemDisplayInfoEntry
    {
        public int GeosetGroupOverride { get; set; }
        public int ItemVisual { get; set; }
        public int ParticleColorID { get; set; }
        public uint ItemRangedDisplayInfoID { get; set; }
        public uint OverrideSwooshSoundKitID { get; set; }
        public int SheatheTransformMatrixID { get; set; }
        public int StateSpellVisualKitID { get; set; }
        public int SheathedSpellVisualKitID { get; set; }
        public uint UnsheathedSpellVisualKitID { get; set; }
        public int Flags { get; set; }
        [HotfixArray(2)]
        public uint[] ModelResourcesID { get; set; }
        [HotfixArray(2)]
        public int[] ModelMaterialResourcesID { get; set; }
        [HotfixArray(2)]
        public int[] ModelType { get; set; }
        [HotfixArray(6)]
        public int[] GeosetGroup { get; set; }
        [HotfixArray(6)]
        public int[] AttachmentGeosetGroup { get; set; }
        [HotfixArray(2)]
        public int[] HelmetGeosetVis { get; set; }
    }

    // ItemDisplayInfoMaterialRes  LAYOUT AA462C0E
    [HotfixStructure(DB2Hash.ItemDisplayInfoMaterialRes, HasIndexInData = false)]
    public class ItemDisplayInfoMaterialResEntry
    {
        public sbyte ComponentSection { get; set; }
        public int MaterialResourcesID { get; set; }
    }

    // SpellVisualKitModelAttach  LAYOUT 02CF8554
    [HotfixStructure(DB2Hash.SpellVisualKitModelAttach, HasIndexInData = false)]
    public class SpellVisualKitModelAttachEntry
    {
        [HotfixArray(3)]
        public float[] Offset { get; set; }
        [HotfixArray(3)]
        public float[] OffsetVariation { get; set; }
        public int SpellVisualEffectNameID { get; set; }
        public sbyte AttachmentID { get; set; }
        public int PositionerID { get; set; }
        public float Yaw { get; set; }
        public float Pitch { get; set; }
        public float Roll { get; set; }
        public float YawVariation { get; set; }
        public float PitchVariation { get; set; }
        public float RollVariation { get; set; }
        public float Scale { get; set; }
        public float ScaleVariation { get; set; }
        public short StartAnimID { get; set; }
        public short AnimID { get; set; }
        public short EndAnimID { get; set; }
        public int AnimKitID { get; set; }
        public int Flags { get; set; }
        public int LowDefModelAttachID { get; set; }
        public float StartDelay { get; set; }
        public float Field_9_0_1_33978_021 { get; set; }
        public ushort Field_11_0_0_54210_022 { get; set; }
    }

    // ItemDisplayInfoModelMatRes  LAYOUT 52510D63
    [HotfixStructure(DB2Hash.ItemDisplayInfoModelMatRes, HasIndexInData = false)]
    public class ItemDisplayInfoModelMatResEntry
    {
        public int MaterialResourcesID { get; set; }
        public int TextureType { get; set; }
        public int ModelIndex { get; set; }
    }

    // CooldownSetLinkedSpell  LAYOUT 11E4972F
    [HotfixStructure(DB2Hash.CooldownSetLinkedSpell, HasIndexInData = false)]
    public class CooldownSetLinkedSpellEntry
    {
        public int SpellID { get; set; }
        public int Field_11_1_5_59571_001 { get; set; }
    }

    // SoundKitAdvanced  LAYOUT F65DB810
    [HotfixStructure(DB2Hash.SoundKitAdvanced, HasIndexInData = false)]
    public class SoundKitAdvancedEntry
    {
        public uint SoundKitID { get; set; }
        public float InnerRadius2D { get; set; }
        public float OuterRadius2D { get; set; }
        public uint TimeA { get; set; }
        public uint TimeB { get; set; }
        public uint TimeC { get; set; }
        public uint TimeD { get; set; }
        public int RandomOffsetRange { get; set; }
        public sbyte Usage { get; set; }
        public uint TimeIntervalMin { get; set; }
        public uint TimeIntervalMax { get; set; }
        public uint DelayMin { get; set; }
        public uint DelayMax { get; set; }
        public byte VolumeSliderCategory { get; set; }
        public float DuckToSFX { get; set; }
        public float DuckToMusic { get; set; }
        public float DuckToAmbience { get; set; }
        public float DuckToDialog { get; set; }
        public float DuckToSuppressors { get; set; }
        public float DuckToCinematicSFX { get; set; }
        public float DuckToCinematicMusic { get; set; }
        public float Field_11_2_0_61476_021 { get; set; }
        public float InnerRadiusOfInfluence { get; set; }
        public float OuterRadiusOfInfluence { get; set; }
        public uint TimeToDuck { get; set; }
        public uint TimeToUnduck { get; set; }
        public float InsideAngle { get; set; }
        public float OutsideAngle { get; set; }
        public float OutsideVolume { get; set; }
        public byte MinRandomPosOffset { get; set; }
        public ushort MaxRandomPosOffset { get; set; }
        public int MsOffset { get; set; }
        public uint TimeCooldownMin { get; set; }
        public uint TimeCooldownMax { get; set; }
        public byte MaxInstancesBehavior { get; set; }
        public byte VolumeControlType { get; set; }
        public int VolumeFadeInTimeMin { get; set; }
        public int VolumeFadeInTimeMax { get; set; }
        public uint VolumeFadeInCurveID { get; set; }
        public int VolumeFadeOutTimeMin { get; set; }
        public int VolumeFadeOutTimeMax { get; set; }
        public uint VolumeFadeOutCurveID { get; set; }
        public float ChanceToPlay { get; set; }
        public int RolloffType { get; set; }
        public float RolloffParam0 { get; set; }
        public float Field_8_2_0_30080_045 { get; set; }
        public float Field_8_2_0_30080_046 { get; set; }
        public int Field_8_2_0_30080_047 { get; set; }
        public int Field_8_2_0_30080_048 { get; set; }
        public float Field_8_3_0_32044_049 { get; set; }
        public float Field_8_3_0_32044_050 { get; set; }
        public float Field_8_3_0_32044_051 { get; set; }
        public float Field_8_3_0_32044_052 { get; set; }
        public float Field_8_3_0_32044_053 { get; set; }
        public float Field_8_3_0_32044_054 { get; set; }
        public float Field_9_1_0_38312_055 { get; set; }
        public float Field_9_1_0_38312_056 { get; set; }
    }

    // CreatureXDisplayInfo  LAYOUT 2EA19FCF
    [HotfixStructure(DB2Hash.CreatureXDisplayInfo, HasIndexInData = false)]
    public class CreatureXDisplayInfoEntry
    {
        public int CreatureDisplayInfoID { get; set; }
        public float Probability { get; set; }
        public float Scale { get; set; }
        public byte OrderIndex { get; set; }
        public ushort Field_11_0_0_54210_004 { get; set; }
    }

    // SpellVisualAnim  LAYOUT F233613A
    [HotfixStructure(DB2Hash.SpellVisualAnim, HasIndexInData = false)]
    public class SpellVisualAnimEntry
    {
        public short InitialAnimID { get; set; }
        public short LoopAnimID { get; set; }
        public ushort AnimKitID { get; set; }
        public int Field_12_0_0_63967_003 { get; set; }
    }

    // ZoneLightPoint  LAYOUT DE2377FB
    [HotfixStructure(DB2Hash.ZoneLightPoint, HasIndexInData = false)]
    public class ZoneLightPointEntry
    {
        [HotfixArray(2)]
        public float[] Pos { get; set; }
        public byte PointOrder { get; set; }
    }

    // WorldStateZoneSounds  LAYOUT BF9A8A42
    [HotfixStructure(DB2Hash.WorldStateZoneSounds, HasIndexInData = false)]
    public class WorldStateZoneSoundsEntry
    {
        public ushort WorldStateID { get; set; }
        public ushort WorldStateValue { get; set; }
        public ushort AreaID { get; set; }
        public uint WMOAreaID { get; set; }
        public ushort ZoneIntroMusicID { get; set; }
        public ushort ZoneMusicID { get; set; }
        public ushort SoundAmbienceID { get; set; }
        public byte SoundProviderPreferencesID { get; set; }
        public int OrderBy { get; set; }
    }

    // UiTextureAtlasMember  LAYOUT 75E12F73
    [HotfixStructure(DB2Hash.UiTextureAtlasMember, HasIndexInData = true)]
    public class UiTextureAtlasMemberEntry
    {
        public string CommittedName { get; set; }
        public uint ID { get; set; }
        public ushort UiTextureAtlasID { get; set; }
        public short Width { get; set; }
        public short Height { get; set; }
        public short CommittedLeft { get; set; }
        public short CommittedRight { get; set; }
        public short CommittedTop { get; set; }
        public short CommittedBottom { get; set; }
        public ushort UiTextureAtlasElementID { get; set; }
        public short OverrideWidth { get; set; }
        public short OverrideHeight { get; set; }
        public sbyte CommittedFlags { get; set; }
        public byte UiCanvasID { get; set; }
    }

    // SoundKitChild  LAYOUT 2927CB50
    [HotfixStructure(DB2Hash.SoundKitChild, HasIndexInData = false)]
    public class SoundKitChildEntry
    {
        public uint SoundKitID { get; set; }
        public uint ParentSoundKitID { get; set; }
    }

    // ItemSalvageLoot  LAYOUT D8C41341
    [HotfixStructure(DB2Hash.ItemSalvageLoot, HasIndexInData = false)]
    public class ItemSalvageLootEntry
    {
        public int SalvagedItemID { get; set; }
        public int ItemSalvageID { get; set; }
        public int ResultingTreasureID { get; set; }
    }

    // SpellProceduralEffect  LAYOUT B442AB81
    [HotfixStructure(DB2Hash.SpellProceduralEffect, HasIndexInData = false)]
    public class SpellProceduralEffectEntry
    {
        public sbyte Type { get; set; }
        [HotfixArray(4)]
        public float[] Value { get; set; }
    }

    // SoundAmbienceFlavor  LAYOUT 34C96927
    [HotfixStructure(DB2Hash.SoundAmbienceFlavor, HasIndexInData = false)]
    public class SoundAmbienceFlavorEntry
    {
        public uint SoundEntriesIDDay { get; set; }
        public uint SoundEntriesIDNight { get; set; }
    }

    // TimeEventData  LAYOUT 3E90B195
    [HotfixStructure(DB2Hash.TimeEventData, HasIndexInData = false)]
    public class TimeEventDataEntry
    {
        public int Timestamp { get; set; }
        public int TimeEventID { get; set; }
        public int Cfg_TimeEventRegionGroupID { get; set; }
    }

    // SpellXDescriptionVariables  LAYOUT 23F4E51E
    [HotfixStructure(DB2Hash.SpellXDescriptionVariables, HasIndexInData = false)]
    public class SpellXDescriptionVariablesEntry
    {
        public int SpellID { get; set; }
        public int SpellDescriptionVariablesID { get; set; }
    }

    // SpellDiminish  LAYOUT 6E3341BA
    [HotfixStructure(DB2Hash.SpellDiminish, HasIndexInData = false)]
    public class SpellDiminishEntry
    {
        public string Name { get; set; }
        public int Duration { get; set; }
        public float Multiplier { get; set; }
        public int Field_12_0_0_63854_003 { get; set; }
        public int ImmunityStacks { get; set; }
        public int MaxStacks { get; set; }
        public int IconFileDataID { get; set; }
    }

    // PositionerStateEntry  LAYOUT 855AA6BC
    [HotfixStructure(DB2Hash.PositionerStateEntry, HasIndexInData = false)]
    public class PositionerStateEntryEntry
    {
        public float ParamA { get; set; }
        public float ParamB { get; set; }
        public uint CurveID { get; set; }
        public short SrcValType { get; set; }
        public short SrcVal { get; set; }
        public short DstValType { get; set; }
        public short DstVal { get; set; }
        public sbyte EntryType { get; set; }
        public sbyte Style { get; set; }
        public sbyte SrcType { get; set; }
        public sbyte DstType { get; set; }
    }

    // ChrRaceRacialAbility  LAYOUT 0FC0F0D5
    [HotfixStructure(DB2Hash.ChrRaceRacialAbility, HasIndexInData = false)]
    public class ChrRaceRacialAbilityEntry
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string DescriptionShort { get; set; }
        public int Icon { get; set; }
        public int Order { get; set; }
    }

    // Weather  LAYOUT 1628B83C
    [HotfixStructure(DB2Hash.Weather, HasIndexInData = false)]
    public class WeatherEntry
    {
        public byte Type { get; set; }
        public byte Field_9_0_1_33978_001 { get; set; }
        public float TransitionSkyBox { get; set; }
        public uint AmbienceID { get; set; }
        public ushort SoundAmbienceID { get; set; }
        public byte EffectType { get; set; }
        public int EffectTextureFileDataID { get; set; }
        public byte WindSettingsID { get; set; }
        public float Scale { get; set; }
        public float Volatility { get; set; }
        public float TwinkleIntensity { get; set; }
        public float FallModifier { get; set; }
        public float RotationalSpeed { get; set; }
        public int ParticulateFileDataID { get; set; }
        public float VolumeEdgeFadeStart { get; set; }
        public int OverrideColor { get; set; }
        public float OverrideColorIntensity { get; set; }
        public float OverrideCount { get; set; }
        public float OverrideOpacity { get; set; }
        public int VolumeFlags { get; set; }
        public int LightningID { get; set; }
        [HotfixArray(2)]
        public float[] Intensity { get; set; }
        [HotfixArray(3)]
        public float[] EffectColor { get; set; }
    }

    // SoundEnvelope  LAYOUT FA91357A
    [HotfixStructure(DB2Hash.SoundEnvelope, HasIndexInData = false)]
    public class SoundEnvelopeEntry
    {
        public int SoundKitID { get; set; }
        public byte EnvelopeType { get; set; }
        public uint Flags { get; set; }
        public int CurveID { get; set; }
        public ushort DecayIndex { get; set; }
        public ushort SustainIndex { get; set; }
        public ushort ReleaseIndex { get; set; }
    }

    // WeatherXParticulate  LAYOUT 568F5BC4
    [HotfixStructure(DB2Hash.WeatherXParticulate, HasIndexInData = false)]
    public class WeatherXParticulateEntry
    {
        public int FileDataID { get; set; }
    }

    // SpellChainEffects  LAYOUT 4B046A55
    [HotfixStructure(DB2Hash.SpellChainEffects, HasIndexInData = false)]
    public class SpellChainEffectsEntry
    {
        public float AvgSegLen { get; set; }
        public float NoiseScale { get; set; }
        public float TexCoordScale { get; set; }
        public uint SegDuration { get; set; }
        public ushort SegDelay { get; set; }
        public int Flags { get; set; }
        public ushort JointCount { get; set; }
        public float JointOffsetRadius { get; set; }
        public byte JointsPerMinorJoint { get; set; }
        public byte MinorJointsPerMajorJoint { get; set; }
        public float MinorJointScale { get; set; }
        public float MajorJointScale { get; set; }
        public float JointMoveSpeed { get; set; }
        public float JointSmoothness { get; set; }
        public float MinDurationBetweenJointJumps { get; set; }
        public float MaxDurationBetweenJointJumps { get; set; }
        public float WaveHeight { get; set; }
        public float WaveFreq { get; set; }
        public float WaveSpeed { get; set; }
        public float MinWaveAngle { get; set; }
        public float MaxWaveAngle { get; set; }
        public float MinWaveSpin { get; set; }
        public float MaxWaveSpin { get; set; }
        public float ArcHeight { get; set; }
        public float MinArcAngle { get; set; }
        public float MaxArcAngle { get; set; }
        public float MinArcSpin { get; set; }
        public float MaxArcSpin { get; set; }
        public float DelayBetweenEffects { get; set; }
        public float MinFlickerOnDuration { get; set; }
        public float MaxFlickerOnDuration { get; set; }
        public float MinFlickerOffDuration { get; set; }
        public float MaxFlickerOffDuration { get; set; }
        public float PulseSpeed { get; set; }
        public float PulseOnLength { get; set; }
        public float PulseFadeLength { get; set; }
        public byte Alpha { get; set; }
        public byte Red { get; set; }
        public byte Green { get; set; }
        public byte Blue { get; set; }
        public byte BlendMode { get; set; }
        public byte RenderLayer { get; set; }
        public float WavePhase { get; set; }
        public float TimePerFlipFrame { get; set; }
        public float VariancePerFlipFrame { get; set; }
        public uint TextureParticleFileDataID { get; set; }
        public float StartWidth { get; set; }
        public float EndWidth { get; set; }
        public uint WidthScaleCurveID { get; set; }
        public byte NumFlipFramesU { get; set; }
        public byte NumFlipFramesV { get; set; }
        public uint SoundKitID { get; set; }
        public float ParticleScaleMultiplier { get; set; }
        public float ParticleEmissionRateMultiplier { get; set; }
        public ushort Field_11_0_0_54210_054 { get; set; }
        [HotfixArray(11)]
        public ushort[] SpellChainEffectID { get; set; }
        [HotfixArray(3)]
        public float[] TextureCoordScaleU { get; set; }
        [HotfixArray(3)]
        public float[] TextureCoordScaleV { get; set; }
        [HotfixArray(3)]
        public float[] TextureRepeatLengthU { get; set; }
        [HotfixArray(3)]
        public float[] TextureRepeatLengthV { get; set; }
        [HotfixArray(3)]
        public int[] TextureFileDataID { get; set; }
    }

    // AnimKitSegment  LAYOUT A6C970CA
    [HotfixStructure(DB2Hash.AnimKitSegment, HasIndexInData = false)]
    public class AnimKitSegmentEntry
    {
        public ushort ParentAnimKitID { get; set; }
        public byte OrderIndex { get; set; }
        public short AnimID { get; set; }
        public uint AnimStartTime { get; set; }
        public ushort AnimKitConfigID { get; set; }
        public byte StartCondition { get; set; }
        public byte StartConditionParam { get; set; }
        public uint StartConditionDelay { get; set; }
        public byte EndCondition { get; set; }
        public uint EndConditionParam { get; set; }
        public uint EndConditionDelay { get; set; }
        public float Speed { get; set; }
        public int SegmentFlags { get; set; }
        public byte ForcedVariation { get; set; }
        public int OverrideConfigFlags { get; set; }
        public sbyte LoopToSegmentIndex { get; set; }
        public ushort BlendInTimeMs { get; set; }
        public ushort BlendOutTimeMs { get; set; }
        public float Field_9_0_1_34278_018 { get; set; }
    }

    // SpellMissileMotion  LAYOUT 0200AB02
    [HotfixStructure(DB2Hash.SpellMissileMotion, HasIndexInData = false)]
    public class SpellMissileMotionEntry
    {
        public string Name { get; set; }
        public string ScriptBody { get; set; }
        public byte Flags { get; set; }
        public byte MissileCount { get; set; }
    }

    // SoundEmitters  LAYOUT ECA3CBB9
    [HotfixStructure(DB2Hash.SoundEmitters, HasIndexInData = false)]
    public class SoundEmittersEntry
    {
        public string Name { get; set; }
        [HotfixArray(3)]
        public float[] Position { get; set; }
        [HotfixArray(3)]
        public float[] Direction { get; set; }
        public uint ID { get; set; }
        public uint SoundEntriesID { get; set; }
        public ushort WorldStateExpressionID { get; set; }
        public byte EmitterType { get; set; }
        public ushort PhaseID { get; set; }
        public uint PhaseGroupID { get; set; }
        public int PhaseUseFlags { get; set; }
        public int Flags { get; set; }
    }

    // PositionerState  LAYOUT 9CDFBF30
    [HotfixStructure(DB2Hash.PositionerState, HasIndexInData = false)]
    public class PositionerStateEntry
    {
        public uint NextStateID { get; set; }
        public uint TransformMatrixID { get; set; }
        public uint PosEntryID { get; set; }
        public uint RotEntryID { get; set; }
        public uint ScaleEntryID { get; set; }
        public uint Flags { get; set; }
        public float EndLife { get; set; }
        public byte EndLifePercent { get; set; }
    }

    // Positioner  LAYOUT E0D4FD55
    [HotfixStructure(DB2Hash.Positioner, HasIndexInData = false)]
    public class PositionerEntry
    {
        public ushort FirstStateID { get; set; }
        public byte Flags { get; set; }
        public float StartLife { get; set; }
        public byte StartLifePercent { get; set; }
    }

    // CreatureSoundData  LAYOUT E5EE765B
    [HotfixStructure(DB2Hash.CreatureSoundData, HasIndexInData = true)]
    public class CreatureSoundDataEntry
    {
        public uint ID { get; set; }
        public uint SoundExertionID { get; set; }
        public uint SoundExertionCriticalID { get; set; }
        public uint SoundInjuryID { get; set; }
        public uint SoundInjuryCriticalID { get; set; }
        public uint SoundInjuryCrushingBlowID { get; set; }
        public uint SoundDeathID { get; set; }
        public uint SoundStunID { get; set; }
        public uint SoundStandID { get; set; }
        public uint SoundFootstepID { get; set; }
        public uint SoundAggroID { get; set; }
        public uint SoundWingFlapID { get; set; }
        public uint SoundWingGlideID { get; set; }
        public uint SoundAlertID { get; set; }
        public uint SoundJumpStartID { get; set; }
        public uint SoundJumpEndID { get; set; }
        public uint SoundPetAttackID { get; set; }
        public uint SoundPetOrderID { get; set; }
        public uint SoundPetDismissID { get; set; }
        public uint LoopSoundID { get; set; }
        public uint BirthSoundID { get; set; }
        public uint SpellCastDirectedSoundID { get; set; }
        public uint SubmergeSoundID { get; set; }
        public uint SubmergedSoundID { get; set; }
        public uint WindupSoundID { get; set; }
        public uint WindupCriticalSoundID { get; set; }
        public uint ChargeSoundID { get; set; }
        public uint ChargeCriticalSoundID { get; set; }
        public uint BattleShoutSoundID { get; set; }
        public uint BattleShoutCriticalSoundID { get; set; }
        public uint TauntSoundID { get; set; }
        public uint CreatureSoundDataIDPet { get; set; }
        public float FidgetDelaySecondsMin { get; set; }
        public float FidgetDelaySecondsMax { get; set; }
        public sbyte CreatureImpactType { get; set; }
        public uint NPCSoundID { get; set; }
        public int Field_10_1_5_50006_036 { get; set; }
        [HotfixArray(5)]
        public uint[] SoundFidget { get; set; }
        [HotfixArray(4)]
        public uint[] CustomAttack { get; set; }
    }

    // UiModelSceneCamera  LAYOUT 413EC033
    [HotfixStructure(DB2Hash.UiModelSceneCamera, HasIndexInData = true)]
    public class UiModelSceneCameraEntry
    {
        public string ScriptTag { get; set; }
        [HotfixArray(3)]
        public float[] Target { get; set; }
        [HotfixArray(3)]
        public float[] ZoomedTargetOffset { get; set; }
        public uint ID { get; set; }
        public int UiModelSceneID { get; set; }
        public int Flags { get; set; }
        public byte CameraType { get; set; }
        public float Yaw { get; set; }
        public float Pitch { get; set; }
        public float Roll { get; set; }
        public float ZoomedYawOffset { get; set; }
        public float ZoomedPitchOffset { get; set; }
        public float ZoomedRollOffset { get; set; }
        public float ZoomDistance { get; set; }
        public float MinZoomDistance { get; set; }
        public float MaxZoomDistance { get; set; }
    }

    // SpellOverrideName  LAYOUT 8A85E5EA
    [HotfixStructure(DB2Hash.SpellOverrideName, HasIndexInData = false)]
    public class SpellOverrideNameEntry
    {
        public string OverrideName { get; set; }
        public string OverrideTitle { get; set; }
        public int Flags { get; set; }
    }

    // SpellDescriptionVariables  LAYOUT 33868CFD
    [HotfixStructure(DB2Hash.SpellDescriptionVariables, HasIndexInData = false)]
    public class SpellDescriptionVariablesEntry
    {
        public string Variables { get; set; }
    }

    // SoundAmbience  LAYOUT 6E25D515
    [HotfixStructure(DB2Hash.SoundAmbience, HasIndexInData = false)]
    public class SoundAmbienceEntry
    {
        public int Flags { get; set; }
        public uint SoundFilterID { get; set; }
        public uint FlavorSoundFilterID { get; set; }
        [HotfixArray(2)]
        public uint[] AmbienceID { get; set; }
        [HotfixArray(2)]
        public uint[] AmbienceStartID { get; set; }
        [HotfixArray(2)]
        public uint[] AmbienceStopID { get; set; }
        [HotfixArray(2)]
        public uint[] SoundKitID { get; set; }
    }

    // CreatureSoundFidget  LAYOUT 9BDF9BD7
    [HotfixStructure(DB2Hash.CreatureSoundFidget, HasIndexInData = false)]
    public class CreatureSoundFidgetEntry
    {
        public int Fidget { get; set; }
        public int Index { get; set; }
    }

    // ClientSettings  LAYOUT 0ACED075
    [HotfixStructure(DB2Hash.ClientSettings, HasIndexInData = true)]
    public class ClientSettingsEntry
    {
        public string Field_11_0_0_54464_000 { get; set; }
        public uint ID { get; set; }
        public int Field_11_0_0_54464_002 { get; set; }
        public int Field_11_0_0_54464_003 { get; set; }
        public int Field_11_0_0_54464_004 { get; set; }
    }

    // ZoneLight  LAYOUT 94CE95E0
    [HotfixStructure(DB2Hash.ZoneLight, HasIndexInData = false)]
    public class ZoneLightEntry
    {
        public string Name { get; set; }
        public int MapID { get; set; }
        public int LightID { get; set; }
        public byte Flags { get; set; }
        public float Zmin { get; set; }
        public float Zmax { get; set; }
        public int TransitionType { get; set; }
        public int PlayerConditionID { get; set; }
    }

    // UiWidgetStringSource  LAYOUT 0E572854
    [HotfixStructure(DB2Hash.UiWidgetStringSource, HasIndexInData = false)]
    public class UiWidgetStringSourceEntry
    {
        public string Value { get; set; }
        public ushort ReqID { get; set; }
    }

    // UiWidgetDataSource  LAYOUT C3560ADB
    [HotfixStructure(DB2Hash.UiWidgetDataSource, HasIndexInData = false)]
    public class UiWidgetDataSourceEntry
    {
        public ushort ReqID { get; set; }
        public sbyte SourceType { get; set; }
        public int SourceID { get; set; }
    }

    // UiModelScene  LAYOUT F48839BD
    [HotfixStructure(DB2Hash.UiModelScene, HasIndexInData = true)]
    public class UiModelSceneEntry
    {
        public uint ID { get; set; }
        public byte UiSystemType { get; set; }
        public int Flags { get; set; }
        public int Context { get; set; }
    }

    // TransformMatrix  LAYOUT 45999148
    [HotfixStructure(DB2Hash.TransformMatrix, HasIndexInData = false)]
    public class TransformMatrixEntry
    {
        [HotfixArray(3)]
        public float[] Pos { get; set; }
        public float Yaw { get; set; }
        public float Pitch { get; set; }
        public float Roll { get; set; }
        public float Scale { get; set; }
    }

    // TradeSkillCategory  LAYOUT 7F2B6CD0
    [HotfixStructure(DB2Hash.TradeSkillCategory, HasIndexInData = false)]
    public class TradeSkillCategoryEntry
    {
        public string Name { get; set; }
        public string HordeName { get; set; }
        public ushort ParentTradeSkillCategoryID { get; set; }
        public ushort SkillLineID { get; set; }
        public short OrderIndex { get; set; }
        public int Flags { get; set; }
    }

    // SpellVisualKitAreaModel  LAYOUT 73AFF8E4
    [HotfixStructure(DB2Hash.SpellVisualKitAreaModel, HasIndexInData = false)]
    public class SpellVisualKitAreaModelEntry
    {
        public int ModelFileDataID { get; set; }
        public int Flags { get; set; }
        public ushort LifeTime { get; set; }
        public float EmissionRate { get; set; }
        public float Spacing { get; set; }
        public float ModelScale { get; set; }
    }

    // SpellAuraVisibility  LAYOUT BDBF86F9
    [HotfixStructure(DB2Hash.SpellAuraVisibility, HasIndexInData = false)]
    public class SpellAuraVisibilityEntry
    {
        public uint ID { get; set; }
        public sbyte Type { get; set; }
        public int Flags { get; set; }
    }

    // SoundEmitterPillPoints  LAYOUT C7C71E97
    [HotfixStructure(DB2Hash.SoundEmitterPillPoints, HasIndexInData = false)]
    public class SoundEmitterPillPointsEntry
    {
        [HotfixArray(3)]
        public float[] Position { get; set; }
        public ushort SoundEmittersID { get; set; }
        public byte Field_11_0_0_54210_002 { get; set; }
    }

    // SharedString  LAYOUT 702947A3
    [HotfixStructure(DB2Hash.SharedString, HasIndexInData = true)]
    public class SharedStringEntry
    {
        public string String { get; set; }
        public uint ID { get; set; }
        public int Flags { get; set; }
    }

    // ScreenEffect  LAYOUT 35A3B574
    [HotfixStructure(DB2Hash.ScreenEffect, HasIndexInData = false)]
    public class ScreenEffectEntry
    {
        public string Name { get; set; }
        [HotfixArray(4)]
        public int[] Param { get; set; }
        public sbyte Effect { get; set; }
        public uint FullScreenEffectID { get; set; }
        public ushort LightParamsID { get; set; }
        public int LightParamsFadeIn { get; set; }
        public int LightParamsFadeOut { get; set; }
        public uint SoundAmbienceID { get; set; }
        public uint ZoneMusicID { get; set; }
        public short TimeOfDayOverride { get; set; }
        public sbyte EffectMask { get; set; }
        public int LightFlags { get; set; }
    }

    // LiquidObject  LAYOUT CB0D39E8
    [HotfixStructure(DB2Hash.LiquidObject, HasIndexInData = false)]
    public class LiquidObjectEntry
    {
        public float FlowDirection { get; set; }
        public float FlowSpeed { get; set; }
        public short LiquidTypeID { get; set; }
        public byte Fishable { get; set; }
        public byte Reflection { get; set; }
    }

    // Lightning  LAYOUT 645F11FD
    [HotfixStructure(DB2Hash.Lightning, HasIndexInData = false)]
    public class LightningEntry
    {
        [HotfixArray(2)]
        public float[] BoltDirection { get; set; }
        [HotfixArray(3)]
        public int[] SoundKitID { get; set; }
        public float BoltDirectionVariance { get; set; }
        public float MinDivergence { get; set; }
        public float MaxDivergence { get; set; }
        public float MinConvergenceSpeed { get; set; }
        public float MaxConvergenceSpeed { get; set; }
        public float SegmentSize { get; set; }
        public float MinBoltWidth { get; set; }
        public float MaxBoltWidth { get; set; }
        public float MinBoltHeight { get; set; }
        public float MaxBoltHeight { get; set; }
        public int MaxSegmentCount { get; set; }
        public float MinStrikeTime { get; set; }
        public float MaxStrikeTime { get; set; }
        public float MinEndTime { get; set; }
        public float MaxEndTime { get; set; }
        public float MinFadeTime { get; set; }
        public float MaxFadeTime { get; set; }
        public float MinIntervalTime { get; set; }
        public float MaxIntervalTime { get; set; }
        public int FlashColor { get; set; }
        public int BoltColor { get; set; }
        public float Brightness { get; set; }
        public float MinCloudDepth { get; set; }
        public float MaxCloudDepth { get; set; }
        public float MinFadeInStrength { get; set; }
        public float MaxFadeInStrength { get; set; }
        public float MinStrikeStrength { get; set; }
        public float MaxStrikeStrength { get; set; }
        public float GroundBrightnessScalar { get; set; }
        public float BoltBrightnessScalar { get; set; }
        public float CloudBrightnessScalar { get; set; }
        public float SoundEmitterDistance { get; set; }
    }

    // ItemBonusList  LAYOUT 22A28539
    [HotfixStructure(DB2Hash.ItemBonusList, HasIndexInData = true)]
    public class ItemBonusListEntry
    {
        public uint ID { get; set; }
        public int Flags { get; set; }
    }

    // GameMode  LAYOUT BB298117
    [HotfixStructure(DB2Hash.GameMode, HasIndexInData = false)]
    public class GameModeEntry
    {
        public string Tag { get; set; }
        public string Field_1_15_7_59856_001 { get; set; }
        public string Field_1_15_7_59856_002 { get; set; }
        public int SeasonID { get; set; }
        public int LogoFileDataID { get; set; }
        public int Field_12_0_0_63724_005 { get; set; }
        public int Field_12_0_0_63724_006 { get; set; }
        public int Field_12_0_0_63724_007 { get; set; }
        public int Flags { get; set; }
        public int Field_12_0_0_63724_009 { get; set; }
        public int Field_12_0_0_63724_010 { get; set; }
        public int Field_12_0_0_63534_012 { get; set; }
    }

    // CooldownSet  LAYOUT AA6C140C
    [HotfixStructure(DB2Hash.CooldownSet, HasIndexInData = true)]
    public class CooldownSetEntry
    {
        public uint ID { get; set; }
        public int ChrSpecialization { get; set; }
        public int Field_11_1_5_59571_002 { get; set; }
        public int PlayerConditionID { get; set; }
    }

    // ComponentModelFileData  LAYOUT AD90D87A
    [HotfixStructure(DB2Hash.ComponentModelFileData, HasIndexInData = false)]
    public class ComponentModelFileDataEntry
    {
        public sbyte GenderIndex { get; set; }
        public sbyte ClassID { get; set; }
        public sbyte RaceID { get; set; }
        public sbyte PositionIndex { get; set; }
    }

    // BeamEffect  LAYOUT 26B15341
    [HotfixStructure(DB2Hash.BeamEffect, HasIndexInData = false)]
    public class BeamEffectEntry
    {
        public int BeamID { get; set; }
        public float SourceMinDistance { get; set; }
        public float FixedLength { get; set; }
        public int Flags { get; set; }
        public int SourceOffset { get; set; }
        public int DestOffset { get; set; }
        public sbyte SourceAttachID { get; set; }
        public sbyte DestAttachID { get; set; }
        public int SourcePositionerID { get; set; }
        public int DestPositionerID { get; set; }
    }

    // UiTextureAtlasElement  LAYOUT 7CCBD18F
    [HotfixStructure(DB2Hash.UiTextureAtlasElement, HasIndexInData = true)]
    public class UiTextureAtlasElementEntry
    {
        public string Name { get; set; }
        public uint ID { get; set; }
    }

    // TactKeyLookup  LAYOUT 4983962C
    [HotfixStructure(DB2Hash.TactKeyLookup, HasIndexInData = false)]
    public class TactKeyLookupEntry
    {
        [HotfixArray(8)]
        public byte[] TACTID { get; set; }
    }

    // ScheduledInterval  LAYOUT CA76AD5C
    [HotfixStructure(DB2Hash.ScheduledInterval, HasIndexInData = false)]
    public class ScheduledIntervalEntry
    {
        public int Flags { get; set; }
        public int RepeatType { get; set; }
        public int DurationSecs { get; set; }
        public int OffsetSecs { get; set; }
        public int DateAlignmentType { get; set; }
    }

    // MountType  LAYOUT D7BB0C67
    [HotfixStructure(DB2Hash.MountType, HasIndexInData = false)]
    public class MountTypeEntry
    {
        public int Type { get; set; }
        [HotfixArray(24)]
        public int[] Capability { get; set; }
    }

    // GradientEffect  LAYOUT AFB2AC4C
    [HotfixStructure(DB2Hash.GradientEffect, HasIndexInData = false)]
    public class GradientEffectEntry
    {
        public float Colors0_r { get; set; }
        public float Colors0_g { get; set; }
        public float Colors0_b { get; set; }
        public float Colors1_r { get; set; }
        public float Colors1_g { get; set; }
        public float Colors1_b { get; set; }
        public float Colors2_r { get; set; }
        public float Colors2_g { get; set; }
        public float Colors2_b { get; set; }
        public float Alpha1 { get; set; }
        public float Alpha2 { get; set; }
        public float EdgeColor_r { get; set; }
        public float EdgeColor_g { get; set; }
        public float EdgeColor_b { get; set; }
        public int Field_8_1_0_28440_014 { get; set; }
        public int Field_8_1_0_28440_015 { get; set; }
        public float Field_10_0_5_47118_016 { get; set; }
        public float Field_10_0_5_47118_017 { get; set; }
    }

    // GlobalColor  LAYOUT 760E0516
    [HotfixStructure(DB2Hash.GlobalColor, HasIndexInData = false)]
    public class GlobalColorEntry
    {
        public string LuaConstantName { get; set; }
        public int Color { get; set; }
    }

    // EdgeGlowEffect  LAYOUT ED9B01C2
    [HotfixStructure(DB2Hash.EdgeGlowEffect, HasIndexInData = false)]
    public class EdgeGlowEffectEntry
    {
        public float Duration { get; set; }
        public float FadeIn { get; set; }
        public float FadeOut { get; set; }
        public float FresnelCoefficient { get; set; }
        public float GlowRed { get; set; }
        public float GlowGreen { get; set; }
        public float GlowBlue { get; set; }
        public float GlowAlpha { get; set; }
        public float GlowMultiplier { get; set; }
        public int Flags { get; set; }
        public float InitialDelay { get; set; }
        public int CurveID { get; set; }
        public uint Priority { get; set; }
        public sbyte Field_12_1_0_68569_013 { get; set; }
    }

    // CreatureMovementInfo  LAYOUT 30A3C9CA
    [HotfixStructure(DB2Hash.CreatureMovementInfo, HasIndexInData = false)]
    public class CreatureMovementInfoEntry
    {
        public float SmoothFacingChaseRate { get; set; }
    }

    // CreatureDisplayInfoTrn  LAYOUT D3A7F438
    [HotfixStructure(DB2Hash.CreatureDisplayInfoTrn, HasIndexInData = false)]
    public class CreatureDisplayInfoTrnEntry
    {
        public int DstCreatureDisplayInfoID { get; set; }
        public uint StartVisualKitID { get; set; }
        public uint FinishVisualKitID { get; set; }
        public float MaxTime { get; set; }
        public int DissolveEffectID { get; set; }
    }

    // CreatureDisplayInfoOption  LAYOUT 2F331C33
    [HotfixStructure(DB2Hash.CreatureDisplayInfoOption, HasIndexInData = false)]
    public class CreatureDisplayInfoOptionEntry
    {
        public int ChrCustomizationOptionID { get; set; }
        public int ChrCustomizationChoiceID { get; set; }
    }

    // Creature  LAYOUT 6E14C900
    [HotfixStructure(DB2Hash.Creature, HasIndexInData = false)]
    public class CreatureEntry
    {
        public string Name { get; set; }
        public string NameAlt { get; set; }
        public string Title { get; set; }
        public string TitleAlt { get; set; }
        public sbyte Classification { get; set; }
        public byte CreatureType { get; set; }
        public ushort CreatureFamily { get; set; }
        public sbyte StartAnimState { get; set; }
        [HotfixArray(4)]
        public int[] DisplayID { get; set; }
        [HotfixArray(4)]
        public float[] DisplayProbability { get; set; }
        [HotfixArray(3)]
        public int[] AlwaysItem { get; set; }
    }

    // CombatCondition  LAYOUT E4823C69
    [HotfixStructure(DB2Hash.CombatCondition, HasIndexInData = false)]
    public class CombatConditionEntry
    {
        public ushort WorldStateExpressionID { get; set; }
        public ushort SelfConditionID { get; set; }
        public ushort TargetConditionID { get; set; }
        public byte FriendConditionLogic { get; set; }
        public byte EnemyConditionLogic { get; set; }
        [HotfixArray(2)]
        public ushort[] FriendConditionID { get; set; }
        [HotfixArray(2)]
        public byte[] FriendConditionOp { get; set; }
        [HotfixArray(2)]
        public byte[] FriendConditionCount { get; set; }
        [HotfixArray(2)]
        public ushort[] EnemyConditionID { get; set; }
        [HotfixArray(2)]
        public byte[] EnemyConditionOp { get; set; }
        [HotfixArray(2)]
        public byte[] EnemyConditionCount { get; set; }
    }

    // CatalogShopGameTitleInfo  LAYOUT 14DEA9DD
    [HotfixStructure(DB2Hash.CatalogShopGameTitleInfo, HasIndexInData = false)]
    public class CatalogShopGameTitleInfoEntry
    {
        public int GameTitle { get; set; }
        public int GameLogo { get; set; }
    }
}
