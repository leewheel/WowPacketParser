using WowPacketParser.Enums;
using WowPacketParser.Misc;
using WowPacketParser.Parsing;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;
using CoreParsers = WowPacketParser.Parsing.Parsers;

namespace WowPacketParserModule.V1_60_1_69876.Parsers
{
    public static class ActionBarHandler
    {
        // SMSG_UPDATE_ACTION_BUTTONS (0x470083) 2881 字节实证布局：
        //   360 × u64 槽位 + 尾部 1 字节 Reason = 2881，字节级精确闭合
        //   - 每槽 u64：低 56 bit = Action，最高 8 bit = Type（与 12.1.0 官方解析同一编码）
        //   - 官方 12.1.0 同包为 1441 = 180 × 8 + 尾部 Reason，逐槽同构；Forever 把槽数扩到 360
        //     （前后各 180 槽疑似两组动作栏，第二组与第一组同一批 Action/Type 值不同排布）
        //   - dump 实测非零槽：[0-4][9-11][72-74] + [180][182-183][196][198-199]，1594 字节后全零
        //     （固定全量数组、大部分槽为空，与官方 12.1.0 形态一致）
        //   - 尾字节 Reason = 0；注意 0x5A0 处的 0x78 是槽 180 Action=20600(0x5078) 的低位字节，
        //     旧 180 槽 handler 尾随读到的 "Reason=120" 系半包截断误读
        [Parser(Opcode.SMSG_UPDATE_ACTION_BUTTONS)]
        public static void HandleActionButtons(Packet packet)
        {
            const int buttonCount = 360;

            for (int i = 0; i < buttonCount; ++i)
            {
                var packedData = packet.ReadUInt64();

                if (packedData == 0)
                    continue;

                var actionVal = packedData & 0xFFFFFFFFFFFFFFu;
                var type = (byte)((packedData >> 56) & 0xFF);

                packet.AddValue("Action", actionVal, i);
                packet.AddValue("Type", type, i);

                if (type != 0)
                    continue;

                if (CoreParsers.SessionHandler.LoginGuid != null)
                {
                    WoWObject character;
                    if (Storage.Objects.TryGetValue(CoreParsers.SessionHandler.LoginGuid, out character))
                    {
                        Player player = character as Player;
                        if (player != null && player.FirstLogin)
                        {
                            var action = new PlayerCreateInfoAction
                            {
                                Button = (uint)i,
                                Action = (uint)actionVal,
                                Race = player.Race,
                                Class = player.Class,
                                Type = (ActionButtonType)type
                            };

                            Storage.StartActions.Add(action, packet.TimeSpan);
                        }
                    }
                }
            }

            packet.ReadByte("Reason");
        }
    }
}
