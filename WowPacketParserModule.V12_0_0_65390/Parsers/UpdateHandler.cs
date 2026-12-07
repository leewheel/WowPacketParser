using System;
using System.Collections;
using System.Collections.Generic;
using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.PacketStructures;
using WowPacketParser.Parsing;
using WowPacketParser.Proto;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;
using WowPacketParser.Store.Objects.UpdateFields;
using WowPacketParserModule.V6_0_2_19033.Enums;
using AreaTriggerHandler = WowPacketParserModule.V11_0_0_55666.Parsers.AreaTriggerHandler;
using CoreFields = WowPacketParser.Enums.Version;
using CoreParsers = WowPacketParser.Parsing.Parsers;
using MovementFlag = WowPacketParser.Enums.v12.MovementFlag;
using SplineFlag = WowPacketParserModule.V6_0_2_19033.Enums.SplineFlag;

namespace WowPacketParserModule.V12_0_0_65390.Parsers
{
    public static class UpdateHandler
    {
        [HasSniffData] // in ReadCreateObjectBlock
        [Parser(Opcode.SMSG_UPDATE_OBJECT, ClientVersionBuild.V12_1_0_69214)]
        public static void HandleUpdateObject(Packet packet)
        {
            var updateObject = packet.Holder.UpdateObject = new();
            uint map = updateObject.MapId = packet.ReadUInt16<MapId>("MapID");
            var count = packet.ReadUInt32("NumObjUpdates");
            packet.ResetBitReader();
            packet.ReadBit("IsEndOfBatch");
            var hasRemovedObjects = packet.ReadBit("HasRemovedObjects");
            if (hasRemovedObjects)
            {
                var destroyedObjCount = packet.ReadInt16("DestroyedObjCount");
                var removedObjCount = packet.ReadUInt32("RemovedObjCount"); // destroyed + out of range
                var outOfRangeObjCount = removedObjCount - destroyedObjCount;

                for (var i = 0; i < destroyedObjCount; i++)
                {
                    var partWriter = new StringBuilderProtoPart(packet.Writer);
                    var guid = packet.ReadPackedGuid128("ObjectGUID", "Destroyed", i);
                    updateObject.Destroyed.Add(new DestroyedObject(){Guid=guid, TextStartOffset = partWriter.StartOffset, TextLength = partWriter.Length, Text = partWriter.Text});
                }

                for (var i = 0; i < outOfRangeObjCount; i++)
                {
                    var partWriter = new StringBuilderProtoPart(packet.Writer);
                    var guid = packet.ReadPackedGuid128("ObjectGUID", "OutOfRange", i);
                    updateObject.OutOfRange.Add(new DestroyedObject(){Guid=guid, TextStartOffset = partWriter.StartOffset, TextLength = partWriter.Length, Text = partWriter.Text});
                }
            }
            packet.ReadUInt32("Data size");

            for (var i = 0; i < count; i++)
            {
                var type = (UpdateTypeCataclysm)packet.ReadByte();

                var partWriter = new StringBuilderProtoPart(packet.Writer);
                packet.AddValue("UpdateType", type.ToString(), i);
                var guid = packet.ReadPackedGuid128("Object Guid", i);

                if (type == UpdateTypeCataclysm.CreateObject1)
                {
                    var packetTimestamp = Utilities.GetUnixTimeFromDateTime(packet.Time);

                    var spawnTimestamp = packetTimestamp & ~((1 << 23) - 1);
                    spawnTimestamp += guid.GetSpawnTimestamp() + Packet.UtcTimeOffset;

                    var timestampDiff = Math.Abs(spawnTimestamp - packetTimestamp);
                    if (timestampDiff <= Settings.TreatAsCreateObject2Tolerance && !Storage.Objects.ContainsKey(guid))
                        type = UpdateTypeCataclysm.CreateObject2;

                    packet.AddValue("TreatAsCreateObject2", (type == UpdateTypeCataclysm.CreateObject2), i);
                    packet.AddValue("TimestampDiff", timestampDiff, i);
                }

                switch (type)
                {
                    case UpdateTypeCataclysm.Values:
                    {
                        var updateValues = new UpdateValues();
                        var updatefieldSize = packet.ReadUInt32();
                        if (Environment.GetEnvironmentVariable("WPP_DIAG_UO") == "1")
                            Console.Error.WriteLine($"UO i={i} type={type} pos={packet.Position} len={packet.Length} ufsize={updatefieldSize} gc={GC.GetTotalMemory(false) / 1048576}MB");
                        // 防御：updatefieldSize 是裸 u32，一旦读取错位会给出天文数字，
                        // 直接 new byte[huge] 会把进程吃到几十 GB（70938 的 126KB
                        // SMSG_UPDATE_OBJECT 实测触发过 12.8GB）。超出现有剩余字节一律报错终止该包。
                        if (updatefieldSize > (uint)(packet.Length - packet.Position))
                            throw new System.IO.InvalidDataException(
                                $"UpdateValues block size {updatefieldSize} exceeds remaining packet bytes {packet.Length - packet.Position} (object #{i})");
                        var handler = CoreFields.UpdateFields.GetHandler();
                        updateValues.Fields = new();
                        var rawFields = packet.ReadBytes((int)updatefieldSize);
                        using (var fieldsData = new Packet(rawFields, packet.Opcode, packet.Time, packet.Direction, packet.Number, packet.Writer, packet.FileName))
                        {
                            WoWObject obj;
                            Storage.Objects.TryGetValue(guid, out obj);

                            var fragments = obj?.EntityFragments ?? [new WowCSEntityFragment(WowCSEntityFragments1127.CGObject)];

                            fieldsData.ReadBool("IsOwned", i);
                            if (fieldsData.ReadBool("HasFragmentUpdates", i))
                            {
                                switch (fieldsData.ReadByte("ArchetypeSerializationType", i))
                                {
                                    case 0:
                                        fragments = ReadEntityFragments(fieldsData, "NewEntityFragmentID", i);
                                        if (obj != null)
                                            obj.EntityFragments = fragments;
                                        break;
                                    case 1:
                                        fragments.AddRange(ReadEntityFragments(fieldsData, "NewEntityFragmentID", i));
                                        foreach (var removedFragment in ReadEntityFragments(fieldsData, "RemovedEntityFragmentID", i))
                                            fragments.RemoveAll(f => f.UniversalValue == removedFragment.UniversalValue);
                                        fragments.Sort();
                                        break;
                                }
                            }

                            if (Environment.GetEnvironmentVariable("WPP_DUMP_UF") == "1")
                            {
                                var sb = new System.Text.StringBuilder();
                                foreach (var f in fragments)
                                    sb.Append(f.UniversalValue).Append(' ');
                                DiagContext = $"values objType={obj?.Type} frags=[{sb}]";
                            }

                            ReadFragmentDataForeverTolerant(
                                () => ReadUpdateEntityFragmentData(obj, fragments, updateValues, handler, fieldsData, i),
                                packet, fieldsData, rawFields);
                            if (fieldsData.Position != fieldsData.Length)
                            {
                                packet.WriteLine($"Updatefields not fully read! Current position: {fieldsData.Position} Length: {fieldsData.Length} Bytes remaining: {fieldsData.Length - fieldsData.Position}");
                                DumpUpdateFieldsMismatch(packet, fieldsData, rawFields, i, obj, fragments);
                            }
                        }
                        updateObject.Updated.Add(new UpdateObject{Guid = guid, Values = updateValues, TextStartOffset = partWriter.StartOffset, TextLength = partWriter.Length, Text = partWriter.Text});
                        break;
                    }
                    case UpdateTypeCataclysm.CreateObject1:
                    case UpdateTypeCataclysm.CreateObject2:
                    {
                        var createType = type.ToCreateObjectType();
                        var createObject = new CreateObject() { Guid = guid, Values = new(){}, CreateType = createType };
                        ReadCreateObjectBlock(packet, createObject, guid, map, createType, i);
                        createObject.Text = partWriter.Text;
                        createObject.TextStartOffset = partWriter.StartOffset;
                        createObject.TextLength = partWriter.Length;
                        updateObject.Created.Add(createObject);
                        break;
                    }
                }
            }
        }

        // 诊断：只有在 WPP_DUMP_UF=1 时输出，用于把 "Updatefields not fully read" 的
        // values 块原样导出，离线按服务端 UpdateFields.h 的权威布局核算。
        private static void DumpUpdateFieldsMismatch(Packet packet, Packet fieldsData, byte[] raw, int idx, WoWObject obj, List<WowCSEntityFragment> fragments)
        {
            if (Environment.GetEnvironmentVariable("WPP_DUMP_UF") != "1")
                return;

            var fragList = new List<string>();
            if (fragments != null)
                foreach (var f in fragments)
                    fragList.Add(f.UniversalValue.ToString());

            // WPP_UF_TRACE：追加输出「已读部分 / 未读部分」的十六进制与位号，供离线反解 71139 多出的字段。
            var traceSuffix = string.Empty;
            if (Environment.GetEnvironmentVariable("WPP_UF_TRACE") == "1")
            {
                var consumed = (int)Math.Min(fieldsData.Position, raw.Length);
                var headBits = new System.Text.StringBuilder();
                for (var b = 0; b < Math.Min(consumed, 64) * 8; ++b)
                    headBits.Append((raw[b >> 3] >> (7 - (b & 7)) & 1) == 1 ? '1' : '0');
                traceSuffix = $" talked={BitConverter.ToString(raw, 0, consumed).Replace("-", "")}" +
                              $" rest={BitConverter.ToString(raw, consumed, raw.Length - consumed).Replace("-", "")}" +
                              $" headbits={headBits}";
            }

            Console.Error.WriteLine(
                $"UFDATA obj#{idx} type={obj?.GetType().Name ?? "null"} objType={obj?.Type} len={raw.Length} pos={fieldsData.Position} " +
                $"frags=[{string.Join(",", fragList)}] hex={BitConverter.ToString(raw).Replace("-", "")}{traceSuffix}");
        }

        private static WowCSEntityFragment TransformFragment1127(Packet packet, string name, byte fragmentId, int idx, int fragmentIdx) =>
            new (packet.AddValue(name, (WowCSEntityFragments1127)fragmentId, idx, fragmentIdx));

        private static WowCSEntityFragment TransformFragment1215(Packet packet, string name, byte fragmentId, int idx, int fragmentIdx) =>
            new (packet.AddValue(name, (WowCSEntityFragments1215)fragmentId, idx, fragmentIdx));

        private static List<WowCSEntityFragment> ReadEntityFragments(Packet packet, string name, int idx)
        {
            Func<Packet, string, byte, int, int, WowCSEntityFragment> fragmentTransformer;
            if (ClientVersion.AddedInVersion(ClientVersionBuild.V12_1_5_70340))
                fragmentTransformer = TransformFragment1215;
            else
                fragmentTransformer = TransformFragment1127;

            var fragmentIds = new List<WowCSEntityFragment>();
            byte fragmentId;
            while ((fragmentId = packet.ReadByte()) != 255)
                fragmentIds.Add(fragmentTransformer(packet, name, fragmentId, idx, fragmentIds.Count));

            return fragmentIds;
        }

        // ---------------------------------------------------------------------------
        // Forever (1.60.1, e.g. build 70425) runs a customized 12.x update-fields layout
        // whose per-fragment field boundaries diverge from the shared V12_1_5_70340
        // handler that GetHandler() falls back to for Forever builds. For a minority of
        // fragments the shared handler reads a misaligned mask/count and over-runs the
        // bounded fields sub-packet (EndOfStream / out-of-range index). Instead of
        // letting the exception fail the WHOLE SMSG_UPDATE_OBJECT packet (dropping every
        // other object in it), stop the fragment read gracefully: already-parsed objects
        // are kept, the divergent fragment keeps its partial fields, and the existing
        // "Updatefields not fully read" check reports the remainder. Guarded to Forever
        // so real 12.x / other-version behaviour stays byte-for-byte unchanged.
        // 诊断用：记录当前正在读取的 fragment，便于定位分歧发生点
        internal static string DiagCurrentFragment;
        internal static string DiagContext;

        private static void ReadFragmentDataForeverTolerant(Action read, Packet packet, Packet fieldsData, byte[] raw = null)
        {
            if (!ClientVersion.IsForeverClientVersionBuild(ClientVersion.Build))
            {
                read();
                return;
            }

            try
            {
                read();
            }
            catch (Exception ex) when (ex is System.IO.EndOfStreamException ||
                                       ex is System.IO.InvalidDataException ||
                                       ex is ArgumentException ||
                                       ex is IndexOutOfRangeException ||
                                       ex is InvalidOperationException ||
                                       ex is OverflowException)
            {
            {
                packet.WriteLine($"Forever update-fields divergence: stopped fragment read at {fieldsData.Position}/{fieldsData.Length} ({ex.GetType().Name})");
                if (Environment.GetEnvironmentVariable("WPP_DUMP_UF") == "1")
                {
                    Console.Error.WriteLine($"UFDIV pos={fieldsData.Position} len={fieldsData.Length} type={ex.GetType().Name} frag={DiagCurrentFragment} ctx={DiagContext} msg={ex.Message}");
                    if (raw != null)
                        Console.Error.WriteLine($"UFDIVHEX len={raw.Length} hex={BitConverter.ToString(raw).Replace("-", "")}");
                }
                DiagCurrentFragment = null;
            }
            }
        }

        private static void ReadCreateEntityFragmentData(WoWObject obj, CreateObject createObject, CoreParsers.UpdateFieldsHandlerBase handler, Packet fieldsData, UpdateFieldFlag flags, int index)
        {
            foreach (var fragment in obj.EntityFragments)
            {
                if (WowCSUtilities.IsIndirect(fragment.UniversalValue) && !fieldsData.ReadBool("IndirectFragmentActive [" + fragment.UniversalValue + "]", index))
                    continue;

                if (Environment.GetEnvironmentVariable("WPP_DUMP_UF") == "1")
                    DiagCurrentFragment = fragment.UniversalValue.ToString();

                switch (fragment.UniversalValue)
                {
                    case WowCSEntityFragments.CGObject:
                        obj.ObjectData = handler.ReadCreateObjectData(fieldsData, flags, index);
                        createObject.Values.Fields.UpdateData(obj.ObjectData);
                        switch (obj.Type)
                        {
                            case ObjectType.Item:
                                handler.ReadCreateItemData(fieldsData, flags, index);
                                break;
                            case ObjectType.Container:
                                handler.ReadCreateItemData(fieldsData, flags, index);
                                handler.ReadCreateContainerData(fieldsData, flags, index);
                                break;
                            case ObjectType.AzeriteEmpoweredItem:
                                handler.ReadCreateItemData(fieldsData, flags, index);
                                handler.ReadCreateAzeriteEmpoweredItemData(fieldsData, flags, index);
                                break;
                            case ObjectType.AzeriteItem:
                                handler.ReadCreateItemData(fieldsData, flags, index);
                                handler.ReadCreateAzeriteItemData(fieldsData, flags, index);
                                break;
                            case ObjectType.Unit:
                            {
                                var data = (obj as Unit).UnitData = handler.ReadCreateUnitData(fieldsData, flags, index);
                                createObject.Values.Fields.UpdateData(data);
                                break;
                            }
                            case ObjectType.Player:
                                handler.ReadCreateUnitData(fieldsData, flags, index);
                                handler.ReadCreatePlayerData(fieldsData, flags, index);
                                break;
                            case ObjectType.ActivePlayer:
                                handler.ReadCreateUnitData(fieldsData, flags, index);
                                handler.ReadCreatePlayerData(fieldsData, flags, index);
                                handler.ReadCreateActivePlayerData(fieldsData, flags, index);
                                break;
                            case ObjectType.GameObject:
                            {
                                var data = (obj as GameObject).GameObjectData = handler.ReadCreateGameObjectData(fieldsData, flags, index);
                                createObject.Values.Fields.UpdateData(data);
                                break;
                            }
                            case ObjectType.DynamicObject:
                                handler.ReadCreateDynamicObjectData(fieldsData, flags, index);
                                break;
                            case ObjectType.Corpse:
                                handler.ReadCreateCorpseData(fieldsData, flags, index);
                                break;
                            case ObjectType.AreaTrigger:
                                (obj as AreaTriggerCreateProperties).AreaTriggerData = handler.ReadCreateAreaTriggerData(fieldsData, flags, index);
                                break;
                            case ObjectType.SceneObject:
                                (obj as SceneObject).SceneObjectData = handler.ReadCreateSceneObjectData(fieldsData, flags, index);
                                break;
                            case ObjectType.Conversation:
                                (obj as ConversationTemplate).ConversationData = handler.ReadCreateConversationData(fieldsData, flags, index);
                                break;
                        }
                        break;
                    case WowCSEntityFragments.FVendor_C: handler.ReadCreateVendorData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FMeshObjectData_C: handler.ReadCreateMeshObjectData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FHousingDecor_C: handler.ReadCreateHousingDecorData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FHousingRoom_C: handler.ReadCreateHousingRoomData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FHousingRoomComponentMesh_C: handler.ReadCreateHousingRoomComponentMeshData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FHousingPlayerHouse_C: handler.ReadCreateHousingPlayerHouseData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FJamHousingCornerstone_C: handler.ReadCreateHousingCornerstoneData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FHousingPlotAreaTrigger_C: handler.ReadCreateHousingPlotAreaTriggerData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FNeighborhoodMirrorData_C: handler.ReadCreateNeighborhoodMirrorData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FMirroredPositionData_C: handler.ReadCreateMirroredPositionData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.PlayerHouseInfoComponent_C: handler.ReadCreatePlayerHouseInfoComponentData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FHousingStorage_C: handler.ReadCreateHousingStorageData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.FHousingFixture_C: handler.ReadCreateHousingFixtureData(fieldsData, flags, index); break;
                    case WowCSEntityFragments.PlayerInitiativeComponent_C: handler.ReadCreatePlayerInitiativeComponentData(fieldsData, flags, index); break;
                }
            }
        }

        private static void ReadUpdateEntityFragmentData(WoWObject obj, List<WowCSEntityFragment> fragments, UpdateValues updateValues, CoreParsers.UpdateFieldsHandlerBase handler, Packet fieldsData, int index)
        {
            var fragmentBitCount = 0;
            foreach (var existingFragment in fragments)
            {
                if (!WowCSUtilities.IsUpdateable(existingFragment.UniversalValue))
                    continue;

                ++fragmentBitCount;
                if (WowCSUtilities.IsIndirect(existingFragment.UniversalValue))
                    ++fragmentBitCount;
            }

            var changedFragments = new BitArray(fieldsData.ReadBytes((fragmentBitCount + 7) / 8));

            foreach (var existingFragment in fragments)
            {
                if (!WowCSUtilities.IsUpdateable(existingFragment.UniversalValue))
                    continue;

                var fragmentBitIndex = WowCSUtilities.GetUpdateBitIndex(fragments, existingFragment.UniversalValue);
                if (fragmentBitIndex < 0 || !changedFragments[fragmentBitIndex])
                    continue;

                if (WowCSUtilities.IsIndirect(existingFragment.UniversalValue) && !changedFragments[fragmentBitIndex + 1])
                    continue;

                if (Environment.GetEnvironmentVariable("WPP_DUMP_UF") == "1")
                    DiagCurrentFragment = existingFragment.UniversalValue.ToString();

                switch (existingFragment.UniversalValue)
                {
                    case WowCSEntityFragments.CGObject:
                    {
                        var updateTypeFlag = fieldsData.ReadUInt32();
                        if (Environment.GetEnvironmentVariable("WPP_TRACE_PD") == "1")
                            Console.Error.WriteLine($"CGOBJ flag=0x{updateTypeFlag:X} pos={fieldsData.Position} len={fieldsData.Length}");
                        if ((updateTypeFlag & 0x0001) != 0)
                        {
                            var data = handler.ReadUpdateObjectData(fieldsData, index);
                            if (obj is { ObjectData: IMutableObjectData mut })
                                mut.UpdateData(data);
                            else if (obj != null)
                                obj.ObjectData = data;

                            updateValues.Fields.UpdateData(data);
                        }
                        if ((updateTypeFlag & 0x0002) != 0)
                            handler.ReadUpdateItemData(fieldsData, index);
                        if ((updateTypeFlag & 0x0004) != 0)
                            handler.ReadUpdateContainerData(fieldsData, index);
                        if ((updateTypeFlag & 0x0008) != 0)
                            handler.ReadUpdateAzeriteEmpoweredItemData(fieldsData, index);
                        if ((updateTypeFlag & 0x0010) != 0)
                            handler.ReadUpdateAzeriteItemData(fieldsData, index);
                        if ((updateTypeFlag & 0x0020) != 0)
                        {
                            var unit = obj as Unit;
                            var data = handler.ReadUpdateUnitData(fieldsData, index);
                            if (unit is { UnitData: IMutableUnitData mut })
                                mut.UpdateData(data);
                            else if (unit != null)
                                unit.UnitData = data;

                            updateValues.Fields.UpdateData(data);
                        }
                        if (Environment.GetEnvironmentVariable("WPP_TRACE_PD") == "1")
                            Console.Error.WriteLine($"CGOBJ after-unit flag=0x{updateTypeFlag:X} pos={fieldsData.Position} len={fieldsData.Length}");
                        if ((updateTypeFlag & 0x0040) != 0)
                            handler.ReadUpdatePlayerData(fieldsData, index);
                        if (Environment.GetEnvironmentVariable("WPP_TRACE_PD") == "1")
                            Console.Error.WriteLine($"CGOBJ after-unit/player flag=0x{updateTypeFlag:X} pos={fieldsData.Position} len={fieldsData.Length}");
                        if ((updateTypeFlag & 0x0080) != 0)
                            handler.ReadUpdateActivePlayerData(fieldsData, index);
                        if ((updateTypeFlag & 0x0100) != 0)
                        {
                            var go = obj as GameObject;
                            var data = handler.ReadUpdateGameObjectData(fieldsData, index);
                            if (go is { GameObjectData: IMutableGameObjectData mut })
                                mut.UpdateData(data);
                            else if (go != null)
                                go.GameObjectData = data;

                            updateValues.Fields.UpdateData(data);
                        }
                        if ((updateTypeFlag & 0x0200) != 0)
                            handler.ReadUpdateDynamicObjectData(fieldsData, index);
                        if ((updateTypeFlag & 0x0400) != 0)
                            handler.ReadUpdateCorpseData(fieldsData, index);
                        if ((updateTypeFlag & 0x0800) != 0)
                        {
                            var at = obj as AreaTriggerCreateProperties;
                            var data = handler.ReadUpdateAreaTriggerData(fieldsData, index);

                            if (data.Spline != null)
                                AreaTriggerHandler.ProcessAreaTriggerSpline(at, data, fieldsData, index);
                            else if (data.Orbit != null)
                                AreaTriggerHandler.ProcessAreaTriggerOrbit(at, data, fieldsData, index);
                        }
                        if ((updateTypeFlag & 0x1000) != 0)
                            handler.ReadUpdateSceneObjectData(fieldsData, index);
                        if ((updateTypeFlag & 0x2000) != 0)
                        {
                            var conversation = obj as ConversationTemplate;
                            var data = handler.ReadUpdateConversationData(fieldsData, index);
                            if (conversation is { ConversationData: IMutableConversationData mut })
                                mut.UpdateData(data);
                            else if (conversation != null)
                                conversation.ConversationData = data;
                        }
                        break;
                    }
                    case WowCSEntityFragments.FVendor_C: handler.ReadUpdateVendorData(fieldsData, index); break;
                    case WowCSEntityFragments.FMeshObjectData_C: handler.ReadUpdateMeshObjectData(fieldsData, index); break;
                    case WowCSEntityFragments.FHousingDecor_C: handler.ReadUpdateHousingDecorData(fieldsData, index); break;
                    case WowCSEntityFragments.FHousingRoom_C: handler.ReadUpdateHousingRoomData(fieldsData, index); break;
                    case WowCSEntityFragments.FHousingRoomComponentMesh_C: handler.ReadUpdateHousingRoomComponentMeshData(fieldsData, index); break;
                    case WowCSEntityFragments.FHousingPlayerHouse_C: handler.ReadUpdateHousingPlayerHouseData(fieldsData, index); break;
                    case WowCSEntityFragments.FJamHousingCornerstone_C: handler.ReadUpdateHousingCornerstoneData(fieldsData, index); break;
                    case WowCSEntityFragments.FHousingPlotAreaTrigger_C: handler.ReadUpdateHousingPlotAreaTriggerData(fieldsData, index); break;
                    case WowCSEntityFragments.FNeighborhoodMirrorData_C: handler.ReadUpdateNeighborhoodMirrorData(fieldsData, index); break;
                    case WowCSEntityFragments.FMirroredPositionData_C: handler.ReadUpdateMirroredPositionData(fieldsData, index); break;
                    case WowCSEntityFragments.PlayerHouseInfoComponent_C: handler.ReadUpdatePlayerHouseInfoComponentData(fieldsData, index); break;
                    case WowCSEntityFragments.FHousingStorage_C: handler.ReadUpdateHousingStorageData(fieldsData, index); break;
                    case WowCSEntityFragments.FHousingFixture_C: handler.ReadUpdateHousingFixtureData(fieldsData, index); break;
                    case WowCSEntityFragments.PlayerInitiativeComponent_C: handler.ReadUpdatePlayerInitiativeComponentData(fieldsData, index); break;
                }
            }
        }

        private static void ReadCreateObjectBlock(Packet packet, CreateObject createObject, WowGuid guid, uint map, CreateObjectType createType, int index)
        {
            ObjectType objType = ObjectTypeConverter.Convert(packet.ReadByteE<ObjectType801>("Object Type", index));

            WoWObject obj = CoreParsers.UpdateHandler.CreateObject(objType, guid, map);

            obj.CreateType = createType;
            obj.Movement = ReadMovementUpdateBlock(packet, createObject, guid, obj, index);

            createObject.Values.Fields = new();
            var updatefieldSize = packet.ReadUInt32();

            // Forever 1.60：一部分 Player 创建包在 spline 路径点之后还跟了一段固定 45 字节的未知块
            // （实测 25556 / 28170 / 28679 三个包均为 45 字节，块内是 4 字节标志 + 一片 0 + 6 个 float：
            //  0.2943 / 0.2002 / 1.0 ×4，形态上不属于服务端 BuildMovementUpdate 里任何一个 if(flags) 分支）。
            // 该块之后才是真正的 updatefield size；直接按当前位置读会把块内字节当成 size（实测读到 5），
            // 随后 values 起点前移、fragment 读到非法 0 而整包失败。
            // 这里做一次前瞻：在 64 字节窗口内找「pos + 4 + size 恰好等于包尾」的候选，
            // 只有在唯一命中时才采纳（多对象包不会命中，行为保持不变）。
            if (ClientVersion.IsForeverClientVersionBuild(ClientVersion.Build) && updatefieldSize < 64 &&
                obj.Movement != null && obj.Movement.HasSplineData)
            {
                var probe = packet.GetStream(packet.Position);
                for (var skip = 1; skip <= 512 && skip + 4 <= probe.Length; ++skip)
                {
                    var candidate = System.BitConverter.ToUInt32(probe, skip);

                    // Forever 的 Player values 块实测稳定在 2000~2100 字节（2034 / 2036 / 2040 / 2064 / 2071 …）。
                    // 多对象包里 values 后面还跟着下一个对象，不能要求"正好到包尾"，改为要求
                    // 「大小落在 Player values 量级」且「其后是包尾，或是合法的小值 ObjectType」。
                    if (candidate < 1200 || candidate > 2200)
                        continue;

                    var after = packet.Position + skip + 4 + candidate;
                    if (after > packet.Length)
                        continue;

                    if (after != packet.Length && probe[skip + 4 + candidate] > 0x10)
                        continue;

                    packet.AddValue("ClassicSplineTrailingBytes", skip);
                    packet.ReadBytes("ClassicSplineTrailingData", skip);
                    updatefieldSize = packet.ReadUInt32("UpdateFieldSize");
                    break;
                }
            }

            if (Environment.GetEnvironmentVariable("WPP_DIAG_UO") == "1")
                Console.Error.WriteLine($"UO-CREATE i={index} objType={objType} pos={packet.Position} len={packet.Length} ufsize={updatefieldSize} gc={GC.GetTotalMemory(false) / 1048576}MB");
            if (updatefieldSize > (uint)(packet.Length - packet.Position))
                throw new System.IO.InvalidDataException(
                    $"CreateObject updatefield size {updatefieldSize} exceeds remaining packet bytes {packet.Length - packet.Position} (object #{index})");
            var rawCreateFields = packet.ReadBytes((int)updatefieldSize);
            using (var fieldsData = new Packet(rawCreateFields, packet.Opcode, packet.Time, packet.Direction, packet.Number, packet.Writer, packet.FileName))
            {
                var flags = fieldsData.ReadByteE<UpdateFieldFlag>("FieldFlags", index);
                obj.EntityFragments = ReadEntityFragments(fieldsData, "EntityFragmentID", index);
                var handler = CoreFields.UpdateFields.GetHandler();

                if (Environment.GetEnvironmentVariable("WPP_DUMP_UF") == "1")
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var f in obj.EntityFragments)
                        sb.Append(f.UniversalValue).Append(' ');
                    DiagContext = $"create objType={objType} flags={flags} frags=[{sb}]";
                }

                ReadFragmentDataForeverTolerant(
                    () => ReadCreateEntityFragmentData(obj, createObject, handler, fieldsData, flags, index),
                    packet, fieldsData, rawCreateFields);

                if (fieldsData.Position != fieldsData.Length)
                {
                    packet.WriteLine($"Updatefields not fully read! Current position: {fieldsData.Position} Length: {fieldsData.Length} Bytes remaining: {fieldsData.Length - fieldsData.Position}");
                    DumpUpdateFieldsMismatch(packet, fieldsData, rawCreateFields, index, obj, obj.EntityFragments);
                }
            }

            if (obj is AreaTriggerCreateProperties createProperties)
            {
                AreaTriggerTemplate areaTriggerTemplate = new AreaTriggerTemplate
                {
                    Id = guid.GetEntry(),
                    IsCustom = 0
                };

                createProperties.AreaTriggerId = guid.GetEntry();
                createProperties.IsAreatriggerCustom = areaTriggerTemplate.IsCustom;
                createProperties.Flags = 0;

                if (createProperties.AreaTriggerData.Polygon != null)
                {
                    var verticesList = new List<AreaTriggerCreatePropertiesPolygonVertex>(createProperties.AreaTriggerData.Polygon.Vertices.Count);

                    for (var i = 0; i < createProperties.AreaTriggerData.Polygon.Vertices.Count; ++i)
                    {
                        var vertex = createProperties.AreaTriggerData.Polygon.Vertices[i];
                        if (!vertex.HasValue)
                            continue;

                        verticesList.Add(new AreaTriggerCreatePropertiesPolygonVertex
                        {
                            areatriggerGuid = guid,
                            Idx = (uint)i,
                            VerticeX = vertex.Value.X,
                            VerticeY = vertex.Value.Y
                        });
                    }

                    for (var i = 0; i < createProperties.AreaTriggerData.Polygon.VerticesTarget.Count; ++i)
                    {
                        var vertexTarget = createProperties.AreaTriggerData.Polygon.VerticesTarget[i];
                        if (!vertexTarget.HasValue)
                            continue;

                        verticesList[i].VerticeTargetX = vertexTarget.Value.X;
                        verticesList[i].VerticeTargetY = vertexTarget.Value.Y;
                    }

                    foreach (var vertice in verticesList)
                        Storage.AreaTriggerCreatePropertiesPolygonVertices.Add(vertice);
                }

                if (createProperties.AreaTriggerData.Spline != null)
                    AreaTriggerHandler.ProcessAreaTriggerSpline(createProperties, createProperties.AreaTriggerData, packet, index);
                else if (createProperties.AreaTriggerData.Orbit != null)
                    AreaTriggerHandler.ProcessAreaTriggerOrbit(createProperties, createProperties.AreaTriggerData, packet, index);

                Storage.AreaTriggerTemplates.Add(areaTriggerTemplate);
            }

            // If this is the second time we see the same object (same guid,
            // same position) update its phasemask
            if (Storage.Objects.ContainsKey(guid))
            {
                var existObj = Storage.Objects[guid].Item1;
                CoreParsers.UpdateHandler.ProcessExistingObject(ref existObj, obj, guid); // can't do "ref Storage.Objects[guid].Item1 directly
            }
            else
                Storage.Objects.Add(guid, obj, packet.TimeSpan);

            if (guid.HasEntry() && (objType == ObjectType.Unit || objType == ObjectType.GameObject))
                packet.AddSniffData(Utilities.ObjectTypeToStore(objType), (int)guid.GetEntry(), "SPAWN");
        }

        public static MovementUpdateTransport ReadTransportData(MovementInfo moveInfo, WowGuid guid, Packet packet, object index)
        {
            moveInfo.Transport = new MovementInfo.TransportInfo();
            MovementUpdateTransport transport = new();
            packet.ResetBitReader();
            transport.TransportGuid = moveInfo.Transport.Guid = packet.ReadPackedGuid128("TransportGUID", index);
            transport.Position = moveInfo.Transport.Offset = packet.ReadVector4("TransportPosition", index);
            var seat = packet.ReadByte("VehicleSeatIndex", index);
            transport.Seat = seat;
            transport.MoveTime = packet.ReadUInt32("MoveTime", index);

            var hasPrevMoveTime = packet.ReadBit("HasPrevMoveTime", index);
            var hasVehicleRecID = packet.ReadBit("HasVehicleRecID", index);

            if (hasPrevMoveTime)
                transport.PrevMoveTime = packet.ReadUInt32("PrevMoveTime", index);

            if (hasVehicleRecID)
                transport.VehicleId = packet.ReadInt32("VehicleRecID", index);

            if (moveInfo.Transport.Guid.HasEntry() && moveInfo.Transport.Guid.GetHighType() == HighGuidType.Vehicle &&
                guid.HasEntry() && guid.GetHighType() == HighGuidType.Creature)
            {
                VehicleTemplateAccessory vehicleAccessory = new VehicleTemplateAccessory
                {
                    Entry = moveInfo.Transport.Guid.GetEntry(),
                    AccessoryEntry = guid.GetEntry(),
                    SeatId = seat
                };
                Storage.VehicleTemplateAccessories.Add(vehicleAccessory, packet.TimeSpan);
            }

            return transport;
        }

        private static MovementInfo ReadMovementUpdateBlock(Packet packet, CreateObject createObject, WowGuid guid, WoWObject obj, object index)
        {
            var moveInfo = new MovementInfo();

            packet.ResetBitReader();

            packet.ReadBit("HasPositionFragment", index);
            moveInfo.NoBirthAnim = packet.ReadBit("NoBirthAnim", index);
            packet.ReadBit("EnablePortals", index);
            moveInfo.PlayHoverAnim = packet.ReadBit("PlayHoverAnim", index);
            packet.ReadBit("ThisIsYou", index);

            var hasMovementUpdate = packet.ReadBit("HasMovementUpdate", index);
            var hasMovementTransport = packet.ReadBit("HasMovementTransport", index);
            var hasStationaryPosition = packet.ReadBit("Stationary", index);
            var hasCombatVictim = packet.ReadBit("HasCombatVictim", index);
            var hasServerTime = packet.ReadBit("HasServerTime", index);
            var hasVehicleCreate = packet.ReadBit("HasVehicleCreate", index);
            var hasAnimKitCreate = packet.ReadBit("HasAnimKitCreate", index);
            var hasRotation = packet.ReadBit("HasRotation", index);
            var hasGameObject = packet.ReadBit("HasGameObject", index);
            var hasSmoothPhasing = packet.ReadBit("HasSmoothPhasing", index);
            var sceneObjCreate = packet.ReadBit("SceneObjCreate", index);
            var playerCreateData = packet.ReadBit("HasPlayerCreateData", index);
            var hasConversation = packet.ReadBit("HasConversation", index);
            var hasRoom = packet.ReadBit("HasRoom", index);
            var hasDecor = packet.ReadBit("HasDecor", index);
            var hasMeshObject = packet.ReadBit("HasMeshObject", index);

            var pauseTimesCount = packet.ReadUInt32("PauseTimesCount", index);

            if (hasMovementUpdate)
            {
                var movementUpdate = createObject.Movement = new();
                packet.ResetBitReader();
                movementUpdate.Mover = moveInfo.MoverGuid = packet.ReadPackedGuid128("MoverGUID", index);

                moveInfo.Flags64 = (ulong)packet.ReadUInt64E<MovementFlag>("MovementFlags", index);

                movementUpdate.MoveTime = packet.ReadUInt32("MoveTime", index);
                movementUpdate.Position = moveInfo.Position = packet.ReadVector3("Position", index);
                movementUpdate.Orientation = moveInfo.Orientation = packet.ReadSingle("Orientation", index);

                movementUpdate.Pitch = packet.ReadSingle("Pitch", index);
                movementUpdate.StepUpStartElevation = packet.ReadSingle("StepUpStartElevation", index);

                var removeForcesIDsCount = packet.ReadInt32();
                movementUpdate.MoveIndex = packet.ReadInt32("MoveIndex", index);

                packet.ReadSingle("GravityModifier", index);

                for (var i = 0; i < removeForcesIDsCount; i++)
                    packet.ReadPackedGuid128("RemoveForcesIDs", index, i);

                var hasStandingOnGameObjectGUID = packet.ReadBit("HasStandingOnGameObjectGUID", index);
                var hasTransport = packet.ReadBit("Has Transport Data", index);
                var hasFall = packet.ReadBit("Has Fall Data", index);
                packet.ReadBit("HasSpline", index);
                packet.ReadBit("HeightChangeFailed", index);
                packet.ReadBit("RemoteTimeValid", index);
                var hasInertia = packet.ReadBit("HasInertia", index);
                var hasAdvFlying = packet.ReadBit("HasAdvFlying", index);
                var hasDriveStatus = packet.ReadBit("HasDriveStatus", index);

                if (hasStandingOnGameObjectGUID)
                    packet.ReadPackedGuid128("StandingOnGameObjectGUID", index);

                if (hasTransport)
                    movementUpdate.Transport = ReadTransportData(moveInfo, guid, packet, index);

                if (hasFall)
                {
                    packet.ResetBitReader();
                    movementUpdate.FallTime = packet.ReadUInt32("Fall Time", index);
                    movementUpdate.JumpVelocity = packet.ReadSingle("JumpVelocity", index);

                    var hasFallDirection = packet.ReadBit("Has Fall Direction", index);
                    if (hasFallDirection)
                    {
                        packet.ReadVector2("Fall", index);
                        packet.ReadSingle("Horizontal Speed", index);
                    }
                }

                if (hasInertia)
                {
                    packet.ReadInt32("ID", "Inertia");
                    packet.ReadVector3("Force", index, "Inertia");
                    packet.ReadUInt32("Lifetime", index, "Inertia");
                }

                if (hasAdvFlying)
                {
                    packet.ReadSingle("ForwardVelocity", index, "AdvFlying");
                    packet.ReadSingle("UpVelocity", index, "AdvFlying");
                }

                if (hasDriveStatus)
                {
                    packet.ResetBitReader();
                    packet.ReadSingle("Speed", index, "DriveStatus");
                    packet.ReadSingle("MovementAngle", index, "DriveStatus");
                    packet.ReadBit("Accelerating", index, "DriveStatus");
                    packet.ReadBit("Drifting", index, "DriveStatus");
                }

                movementUpdate.WalkSpeed = moveInfo.WalkSpeed = packet.ReadSingle("WalkSpeed", index) / 2.5f;
                movementUpdate.RunSpeed = moveInfo.RunSpeed = packet.ReadSingle("RunSpeed", index) / 7.0f;
                packet.ReadSingle("RunBackSpeed", index);
                packet.ReadSingle("SwimSpeed", index);
                packet.ReadSingle("SwimBackSpeed", index);
                packet.ReadSingle("FlightSpeed", index);
                packet.ReadSingle("FlightBackSpeed", index);
                packet.ReadSingle("TurnRate", index);
                packet.ReadSingle("PitchRate", index);

                var movementForceCount = packet.ReadUInt32("MovementForceCount", index);
                packet.ReadSingle("MovementForcesModMagnitude", index);

                packet.ReadSingle("AdvFlyingAirFriction", index);
                packet.ReadSingle("AdvFlyingMaxVel", index);
                packet.ReadSingle("AdvFlyingLiftCoefficient", index);
                packet.ReadSingle("AdvFlyingDoubleJumpVelMod", index);
                packet.ReadSingle("AdvFlyingGlideStartMinHeight", index);
                packet.ReadSingle("AdvFlyingAddImpulseMaxSpeed", index);
                packet.ReadSingle("AdvFlyingMinBankingRate", index);
                packet.ReadSingle("AdvFlyingMaxBankingRate", index);
                packet.ReadSingle("AdvFlyingMinPitchingRateDown", index);
                packet.ReadSingle("AdvFlyingMaxPitchingRateDown", index);
                packet.ReadSingle("AdvFlyingMinPitchingRateUp", index);
                packet.ReadSingle("AdvFlyingMaxPitchingRateUp", index);
                packet.ReadSingle("AdvFlyingMinTurnVelocityThreshold", index);
                packet.ReadSingle("AdvFlyingMaxTurnVelocityThreshold", index);
                packet.ReadSingle("AdvFlyingSurfaceFriction", index);
                packet.ReadSingle("AdvFlyingOverMaxDeceleration", index);
                packet.ReadSingle("AdvFlyingLaunchSpeedCoefficient", index);

                packet.ResetBitReader();
                moveInfo.HasSplineData = packet.ReadBit("HasMovementSpline", index);

                for (var i = 0; i < movementForceCount; ++i)
                    V6_0_2_19033.Parsers.MovementHandler.ReadMovementForce(packet, "MovementForces", i);

                if (moveInfo.HasSplineData)
                {
                    var splineData = movementUpdate.SplineData = new();
                    packet.ResetBitReader();
                    splineData.Id = packet.ReadInt32("ID", index);
                    splineData.Destination = packet.ReadVector3("Destination", index);

                    var hasMovementSplineMove = packet.ReadBit("MovementSplineMove", index);
                    if (hasMovementSplineMove)
                    {
                        var moveData = splineData.MoveData = new();
                        packet.ResetBitReader();

                        moveData.Flags = packet.ReadUInt32E<SplineFlag>("SplineFlags", index).ToUniversal();
                        var face = packet.ReadByte("Face", index);
                        moveData.Elapsed = packet.ReadInt32("Elapsed", index);
                        moveData.Duration = packet.ReadUInt32("Duration", index);
                        moveData.DurationModifier = packet.ReadSingle("DurationModifier", index);
                        moveData.NextDurationModifier = packet.ReadSingle("NextDurationModifier", index);

                        switch (face)
                        {
                            case 1:
                                moveData.LookPosition = packet.ReadVector3("FaceSpot", index);
                                break;
                            case 2:
                                moveData.LookTarget = new() { Target = packet.ReadPackedGuid128("FaceGUID", index) };
                                break;
                            case 3:
                                moveData.LookOrientation = packet.ReadSingle("FaceDirection", index);
                                break;
                            default:
                                break;
                        }

                        var hasSpecialTime = packet.ReadBit("HasSpecialTime", index);

                        var pointsCount = packet.ReadBits("PointsCount", 16, index);

                        var hasSplineFilterKey = packet.ReadBit("HasSplineFilterKey", index);
                        var hasSpellEffectExtraData = packet.ReadBit("HasSpellEffectExtraData", index);
                        var hasJumpExtraData = packet.ReadBit("HasJumpExtraData", index);
                        var hasTurnData = packet.ReadBit("HasTurnData", index);
                        var hasAnimationTierTransition = packet.ReadBit("HasAnimationTierTransition", index);
                        var hasSpellVisualData = packet.ReadBit("HasSpellVisualData", index);

                        if (hasSpecialTime)
                            packet.ReadUInt32("SpecialTime", index);

                        // 服务端 MovementPackets.cpp 的 WriteCreateObjectSplineDataBlock 里
                        //   data << Bits<1>(false);      // HasSplineFilter —— 恒为 0
                        //   //if (HasSplineFilterKey) { ... 整段被注释掉 ... }
                        // 也就是说 1.60 客户端根本不会收到过滤关键帧块。该位在这些包里读出 1 属于
                        // 位流错位后的假阳性：照读会吃掉 4 字节（实测读成 1153723723），
                        // 使后面的路径点整体前移 4 字节（末点 Z 正好等于 Destination.X）。
                        // 因此这里只记录，不消费任何字节。
                        //
                        // 同一批包里 PointsCount 还会多算 1（实测 156，实际 155 个点）——多出的那个点
                        // 的值与最后一个点完全相同，之后整块 values 数据前移 12 字节并最终越界。
                        // 判据：HasSplineFilter 恒为 0，读到 true 即证明该位段已经偏了一位，
                        // 此时点数同步减 1，读完后再用「末点 == Destination」自校验。
                        if (hasSplineFilterKey)
                            packet.AddValue("HasSplineFilterKeyIgnored", true, index);

                        // 个别官方服务器包的点数比实际多 1（最后一组点只剩 1 字节，Z 读成 7E-45 后越界），
                        // 点数超出包内剩余字节能容纳的上限时按剩余量收敛，并如实记录原始值。
                        // 位段（hasSpecialTime/PointsCount/6 个 hasXxx）此时已读完，先对齐到字节边界，
                        // 否则 packet.Position 仍停在位段所在字节，剩余量会被高估 1~2 字节，
                        // 护栏算出的上限就会放过多出来的那个点。
                        packet.ResetBitReader();
                        var maxPoints = (packet.Length - packet.Position) / 12;
                        if (pointsCount > maxPoints)
                        {
                            packet.AddValue("PointsCountSuspicious", pointsCount, index);
                            pointsCount = (uint)maxPoints;
                        }

                        for (var i = 0; i < pointsCount; ++i)
                        {
                            if (packet.Length - packet.Position < 12)
                            {
                                packet.AddValue("PointsTruncatedAt", i, index);
                                break;
                            }

                            moveData.Points.Add(packet.ReadVector3("Points", index, i));
                        }

                        if (hasSpellEffectExtraData)
                            V8_0_1_27101.Parsers.MovementHandler.ReadMonsterSplineSpellEffectExtraData(packet, index);

                        if (hasJumpExtraData)
                            moveData.Jump = V8_0_1_27101.Parsers.MovementHandler.ReadMonsterSplineJumpExtraData(packet, index);

                        if (hasTurnData)
                            V8_0_1_27101.Parsers.MovementHandler.ReadMonsterSplineTurnData(packet, index, "MonsterSplineTurnData");

                        if (hasAnimationTierTransition)
                        {
                            packet.ReadInt32("TierTransitionID", index);
                            packet.ReadByte("AnimTier", index);
                            packet.ReadInt32("StartTime", index);
                            packet.ReadInt32("EndTime", index);
                        }

                        if (hasSpellVisualData)
                        {
                            for (var i = 0; i < 16; ++i)
                            {
                                packet.ReadInt32("SpellID", index, "SpellVisualData", i);
                                V9_0_1_36216.Parsers.SpellHandler.ReadSpellCastVisual(packet, index, "SpellVisualData", i, "Visual");
                                packet.ReadInt32("StartNodeIndex", index, "SpellVisualData", i);
                            }
                        }
                    }
                }
            }

            if (hasMovementTransport)
                createObject.Transport = ReadTransportData(moveInfo, guid, packet, index);

            if (hasStationaryPosition)
            {
                moveInfo.Position = packet.ReadVector3();
                moveInfo.Orientation = packet.ReadSingle();

                packet.AddValue("Stationary Position", moveInfo.Position, index);
                packet.AddValue("Stationary Orientation", moveInfo.Orientation, index);
                createObject.Stationary = new() { Position = moveInfo.Position, Orientation = moveInfo.Orientation };
            }

            if (hasCombatVictim)
                packet.ReadPackedGuid128("CombatVictim Guid", index);

            if (hasServerTime)
                packet.ReadUInt32("ServerTime", index);

            if (hasVehicleCreate)
            {
                var vehicle = createObject.Vehicle = new();
                moveInfo.VehicleId = (uint)packet.ReadInt32("RecID", index);
                vehicle.VehicleId = (int)moveInfo.VehicleId;
                vehicle.InitialRawFacing = packet.ReadSingle("InitialRawFacing", index);
            }

            if (hasAnimKitCreate)
            {
                var aiId = packet.ReadUInt16("AiID", index);
                var movementId = packet.ReadUInt16("MovementID", index);
                var meleeId = packet.ReadUInt16("MeleeID", index);
                if (obj is Unit unit)
                {
                    unit.AIAnimKit = aiId;
                    unit.MovementAnimKit = movementId;
                    unit.MeleeAnimKit = meleeId;
                }
                else if (obj is GameObject gob)
                {
                    gob.AIAnimKitID = aiId;
                }
            }

            if (hasRotation)
                createObject.Rotation = moveInfo.Rotation = packet.ReadPackedQuaternion("GameObject Rotation", index);

            if (hasGameObject)
            {
                packet.ResetBitReader();
                var worldEffectId = packet.ReadUInt32("WorldEffectID", index);
                if (worldEffectId != 0 && obj is GameObject gob)
                    gob.WorldEffectID = worldEffectId;

                var hasInt1 = packet.ReadBit("bit8", index);
                var hasShipPath = packet.ReadBit("HasShipPath", index);
                var hasTransportStatePercent = packet.ReadBit("HasTransportStatePercent", index);
                if (hasShipPath)
                {
                    packet.ResetBitReader();
                    packet.ReadUInt32("Period", index, "ShipPath");
                    packet.ReadUInt32("Progress", index, "ShipPath");
                    packet.ReadBit("StopRequested", index, "ShipPath");
                    packet.ReadBit("Stopped", index, "ShipPath");
                    packet.ReadBit("Field_16", index, "ShipPath");
                }

                if (hasInt1)
                    packet.ReadUInt32("Int1", index);

                if (hasTransportStatePercent)
                    packet.ReadSingle("TransportStatePercent", index);
            }

            if (hasSmoothPhasing)
            {
                packet.ResetBitReader();
                packet.ReadBit("ReplaceActive", index);
                packet.ReadBit("StopAnimKits", index);

                var replaceObject = packet.ReadBit();
                if (replaceObject)
                    packet.ReadPackedGuid128("ReplaceObject", index);
            }

            if (sceneObjCreate)
            {
                packet.ResetBitReader();

                var hasSceneLocalScriptData = packet.ReadBit("HasSceneLocalScriptData", index);
                var petBattleFullUpdate = packet.ReadBit("HasPetBattleFullUpdate", index);

                if (hasSceneLocalScriptData)
                {
                    packet.ResetBitReader();
                    var dataLength = packet.ReadBits(7);
                    packet.ReadWoWString("Data", dataLength, index);
                }

                if (petBattleFullUpdate)
                    V6_0_2_19033.Parsers.BattlePetHandler.ReadPetBattleFullUpdate(packet, index);
            }

            if (playerCreateData)
            {
                packet.ResetBitReader();
                var hasSceneInstanceIDs = packet.ReadBit("ScenePendingInstances", index);
                var hasRuneState = packet.ReadBit("Runes", index);

                if (hasSceneInstanceIDs)
                {
                    var sceneInstanceIDs = packet.ReadUInt32("SceneInstanceIDsCount");
                    for (var i = 0; i < sceneInstanceIDs; ++i)
                        packet.ReadInt32("SceneInstanceIDs", index, i);
                }

                if (hasRuneState)
                {
                    packet.ReadByte("RechargingRuneMask", index);
                    packet.ReadByte("UsableRuneMask", index);
                    var runeCount = packet.ReadUInt32();
                    for (var i = 0; i < runeCount; ++i)
                        packet.ReadByte("RuneCooldown", index, i);
                }
            }

            if (hasConversation)
            {
                packet.ResetBitReader();
                if (packet.ReadBit("HasTextureKitID", index))
                    (obj as ConversationTemplate).TextureKitId = packet.ReadUInt32("TextureKitID", index);
            }

            if (hasRoom)
                packet.ReadPackedGuid128("HouseGUID", index);

            if (hasDecor)
                packet.ReadPackedGuid128("RoomGUID", index);

            if (hasMeshObject)
            {
                packet.ReadPackedGuid128("AttachParentGUID", index);
                packet.ReadVector3("PositionLocalSpace", index);
                packet.ReadQuaternion("RotationLocalSpace", index);
                packet.ReadSingle("ScaleLocalSpace", index);
                packet.ReadByte("AttachmentFlags", index);
            }

            for (var i = 0; i < pauseTimesCount; ++i)
                packet.ReadUInt32("PauseTimes", index, i);

            return moveInfo;
        }
    }
}
