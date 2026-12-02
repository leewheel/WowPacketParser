using Google.Protobuf.WellKnownTypes;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net;
using System.Text;
using WowPacketParser.Enums;
using WowPacketParser.Enums.Version;
using WowPacketParser.Proto;
using WowPacketParser.Store;
using WowPacketParser.Store.Objects;

namespace WowPacketParser.Misc
{
    public sealed partial class Packet : BinaryReader
    {
        private static readonly bool SniffData = Settings.SQLOutputFlag.HasAnyFlagBit(SQLOutput.SniffData) || Settings.DumpFormat == DumpFormatType.SniffDataOnly;
        private static readonly bool SniffDataOpcodes = Settings.SQLOutputFlag.HasAnyFlagBit(SQLOutput.SniffDataOpcodes) || Settings.DumpFormat == DumpFormatType.SniffDataOnly;

        private static DateTime _firstPacketTime;

        public static int UtcTimeOffset = 0; // in seconds

        [SuppressMessage("Microsoft.Reliability", "CA2000", Justification = "MemoryStream is disposed in ClosePacket().")]
        public Packet(byte[] input, int opcode, DateTime time, Direction direction, int number, StringBuilder writer, string fileName)
            : base(new MemoryStream(input, 0, input.Length), Encoding.UTF8)
        {
            Opcode = opcode;
            Time = time;
            Direction = direction;
            Number = number;
            Writer = writer;
            FileName = fileName;
            Status = ParsedStatus.None;
            WriteToFile = true;

            if (number == 0)
                _firstPacketTime = Time;

            TimeSpan = Time - _firstPacketTime;

            Holder = new PacketHolder()
            {
                BaseData = new PacketBase()
                {
                    Number = number,
                    Time = Timestamp.FromDateTime(DateTime.SpecifyKind(time, DateTimeKind.Utc)),
                    Opcode = Opcodes.GetOpcodeName(Opcode, Direction, false)
                }
            };
        }

        [SuppressMessage("Microsoft.Reliability", "CA2000", Justification = "MemoryStream is disposed in ClosePacket().")]
        public Packet(byte[] input, int opcode, DateTime time, Direction direction, int number, string fileName)
            : this(input, opcode, time, direction, number, null, fileName)
        {
        }

        public int Opcode { get; set; } // setter can't be private because it's used in multiple_packets
        public DateTime Time { get; }
        public TimeSpan TimeSpan { get; }
        public Direction Direction { get; }
        public int Number { get; }
        public StringBuilder Writer { get; private set; }
        public string FileName { get; }
        public ParsedStatus Status { get; set; }
        public bool WriteToFile { get; private set; }
        public int ConnectionIndex { get; set; }
        public IPEndPoint EndPoint { get; set; }

        public PacketHolder Holder { get; set; }

        public void AddSniffData(StoreNameType type, int id, string data)
        {
            if (type == StoreNameType.None)
                return;

            if (id == 0 && type != StoreNameType.Map)
                return; // Only maps can have id 0

            if (type == StoreNameType.Opcode && !SniffDataOpcodes)
                return; // Don't add opcodes if its config is not enabled

            if (type != StoreNameType.Opcode && !SniffData)
                return;

            SniffData item = new SniffData
            {
                SniffName = FileName,
                ObjectType = type,
                Id = id,
                Data = data
            };

            Storage.SniffData.Add(item, TimeSpan);
        }

        public void ResetInflateStream() => ZLibHelper.ResetInflateStream(ConnectionIndex);

        public Packet Inflate(int inflatedSize, bool keepStream = true)
        {
            var arr = ReadToEnd();
            var newarr = new byte[inflatedSize];

            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V4_3_0_15005))
                keepStream = false;

            if (keepStream)
            {
                int idx = ConnectionIndex;
                while (!ZLibHelper.TryInflate(inflatedSize, idx, arr, ref newarr) && idx <= 4)
                    idx += 1;
            }
            else
            {
                ZLibHelper.Inflate(inflatedSize, arr, newarr);
            }

            // Cannot use "using" here
            var pkt = new Packet(newarr, Opcode, Time, Direction, Number, Writer, FileName)
            {
                ConnectionIndex = ConnectionIndex
            };
            return pkt;
        }

        public Packet Inflate(int arrSize, int inflatedSize, bool keepStream = true)
        {
            var arr = ReadBytes(arrSize);
            var newarr = new byte[inflatedSize];

            if (ClientVersion.RemovedInVersion(ClientVersionBuild.V4_3_0_15005))
                keepStream = false;

            if (keepStream)
            {
                int idx = ConnectionIndex;
                while (!ZLibHelper.TryInflate(inflatedSize, idx, arr, ref newarr) && idx <= 4)
                    idx += 1;
            }
            else
            {
                ZLibHelper.Inflate(inflatedSize, arr, newarr);
            }

            // Cannot use "using" here
            var pkt = new Packet(newarr, Opcode, Time, Direction, Number, Writer, FileName)
            {
                ConnectionIndex = ConnectionIndex
            };
            return pkt;
        }

        /// <summary>
        /// 取 [offset, 末尾) 的字节副本，且**不改变**当前游标。
        /// 注意：原实现用 SetPosition + ReadToEnd 有副作用 —— 若 offset 与当前 Position 相同，
        /// 两次 SetPosition 会互相抵消不掉，但 BinaryReader 内部缓冲会让 ReadToEnd 之后的
        /// Position 偏移，导致"取完副本游标就不对了"。这里直接在副本流上读，绝不碰原流。
        /// </summary>
        public byte[] GetStream(long offset)
        {
            var len = (int)(Length - offset);
            if (len <= 0)
                return System.Array.Empty<byte>();

            var pos = Position;
            SetPosition(offset);
            var buffer = new byte[len];
            var read = 0;
            while (read < len)
            {
                var n = BaseStream.Read(buffer, read, len - read);
                if (n <= 0)
                    break;
                read += n;
            }
            SetPosition(pos);

            if (read != len)
                System.Array.Resize(ref buffer, read);

            return buffer;
        }

        // BinaryReader.ReadBytes 内部直接 new byte[count] 并复制。当 count 来自包内的裸 u32/长度字段、
        // 又因为结构错位读成了天文数字时（70938 的 SMSG_UPDATE_OBJECT 实测出现过 4.29e9），
        // 进程会瞬间吃掉几十 GB 内存进而卡死整机。这里统一兜底：请求长度超过剩余字节一律抛异常，
        // 由 Handler 捕获记为 WithErrors，既不伪造数据也不会把内存吃爆。
        public override byte[] ReadBytes(int count)
        {
            if (count < 0)
                throw new System.IO.InvalidDataException($"ReadBytes: negative count {count}");

            var remaining = Length - Position;
            if (count > remaining)
                throw new System.IO.InvalidDataException($"ReadBytes: requested {count} bytes but only {remaining} remain");

            return base.ReadBytes(count);
        }

        public string GetHeader(bool isMultiple = false)
        {
            // ReSharper disable once UseStringInterpolation
            return string.Format("{0}: {1} (0x{2}) Length: {3} ConnIdx: {4}{5} Time: {6} Number: {7}{8}",
                Direction, Opcodes.GetOpcodeName(Opcode, Direction, false), Opcode.ToString("X4"),
                Length, ConnectionIndex, EndPoint != null ? " EP: " + EndPoint : "", Time.ToString("MM/dd/yyyy HH:mm:ss.fff"),
                Number, isMultiple ? " (part of another packet)" : "");
        }

        public long Position => BaseStream.Position;

        public void SetPosition(long val)
        {
            BaseStream.Position = val;
        }

        public long Length => BaseStream.Length;

        public bool CanRead()
        {
            return Position != Length;
        }

        public void Write(string value)
        {
            if (!Settings.DumpFormatWithText())
                return;

            Writer ??= new StringBuilder();
            Writer.Append(value);
        }

        public void Write(string format, params object[] args)
        {
            if (!Settings.DumpFormatWithText())
                return;

            Writer ??= new StringBuilder();
            Writer.AppendFormat(format, args);
        }

        public void WriteLine()
        {
            if (!Settings.DumpFormatWithText())
                return;

            Writer ??= new StringBuilder();
            Writer.AppendLine();
        }

        public void WriteLine(string value)
        {
            if (!Settings.DumpFormatWithText())
                return;

            Writer ??= new StringBuilder();
            Writer.AppendLine(value);
        }

        public void WriteLine(string format, params object[] args)
        {
            if (!Settings.DumpFormatWithText())
                return;

            Writer ??= new StringBuilder();
            Writer.AppendLine(string.Format(format, args));
        }

        public void ClosePacket(bool clearWriter = true)
        {
            if (clearWriter && Writer != null)
            {
                if (Settings.DumpFormatWithText())
                    Writer.Clear();
                Writer = null;
            }

            BaseStream.Close();

            Dispose(true);
        }

        private long _addValueCount;

        public T AddValue<T>(string name, T obj, params object[] indexes)
        {
            if (!Settings.DumpFormatWithText())
                return obj;

            if (Environment.GetEnvironmentVariable("WPP_DIAG_UO") == "1" &&
                ++_addValueCount % 100000 == 0)
                Console.Error.WriteLine($"ADDVALUE count={_addValueCount} name={name} pos={Position}/{Length} gc={GC.GetTotalMemory(false) / 1048576}MB");

            Writer ??= new StringBuilder();
            Writer.AppendObjectPropertyPath(indexes).Append(name).Append(": ").Append(obj).AppendLine();

            return obj;
        }

        public void AddLine(string value, params object[] indexes)
        {
            if (!Settings.DumpFormatWithText())
                return;

            Writer ??= new StringBuilder();
            Writer.AppendObjectPropertyPath(indexes).Append(value).AppendLine();
        }
    }
}
