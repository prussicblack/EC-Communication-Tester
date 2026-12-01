using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Microsoft.Extensions.Logging;
using SOEM_FrontEnd.Ethercat.ESI;
using SOEM_FrontEnd.Model;
using SOEM_FrontEnd.Util;
using SOEM_FrontEnd.Util.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using static SOEM_FrontEnd.Ethercat.ESI.ESIXMLData;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace SOEM_FrontEnd.DataMap
{
    public enum DeviceMode
    {
        None = 0,
        NormalIO = 1,
        NormalPPMode = 2,

        //되는대로 추가.
    }


    //SlaveInfo 저장용 클래스.
    public sealed class SlaveInfo : INotifyPropertyChanged
    {
        //추가필요.

        public event PropertyChangedEventHandler PropertyChanged;

        public int SlaveNo { get; private set; }

        private string _name;
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public uint VendorId { get; set; }
        public uint ProductCode { get; set; }
        public uint RevisionNo { get; set; }
        public uint SerialNo { get; set; }

        public ushort Alias { get; set; }
        public ushort ConfigAddress { get; set; }

        private string _stateText;
        public string StateText
        {
            get => _stateText;
            set => SetProperty(ref _stateText, value);
        }

        private ushort _alStatusCode;
        public ushort AlStatusCode
        {
            get => _alStatusCode;
            set => SetProperty(ref _alStatusCode, value);
        }

        private string _alStatusText;
        public string AlStatusText
        {
            get => _alStatusText;
            set => SetProperty(ref _alStatusText, value);
        }

        private byte _coeDetails;
        public byte CoEDetails
        {
            get => _coeDetails;
            set => SetProperty(ref _coeDetails, value);
        }

        private byte _foeDetails;
        public byte FoEDetails
        {
            get => _foeDetails;
            set => SetProperty(ref _foeDetails, value);
        }

        private byte _eoeDetails;
        public byte EoEDetails
        {
            get => _eoeDetails;
            set => SetProperty(ref _eoeDetails, value);
        }

        private byte _soeDetails;
        public byte SoEDetails
        {
            get => _soeDetails;
            set => SetProperty(ref _soeDetails, value);
        }

        private bool _blockLRW;
        public bool BlockLRW
        {
            get => _blockLRW;
            set => SetProperty(ref _blockLRW, value);
        }

        private int _iBytes;
        public int IBytes
        {
            get => _iBytes;
            set => SetProperty(ref _iBytes, value);
        }

        private int _oBytes;
        public int OBytes
        {
            get => _oBytes;
            set => SetProperty(ref _oBytes, value);
        }

        private ushort _ebusCurrentmA;
        public ushort EbusCurrentmA
        {
            get => _ebusCurrentmA;
            set => SetProperty(ref _ebusCurrentmA, value);
        }

        private DateTime _lastUpdatedUtc;
        public DateTime LastUpdatedUtc
        {
            get => _lastUpdatedUtc;
            set => SetProperty(ref _lastUpdatedUtc, value);
        }

        //SlaveInfo Text표기용.
        private string _displayText;
        public string DisplayText
        {
            get
            {
                return _displayText;
            }
            private set
            {
                if (_displayText == value)
                    return;

                _displayText = value;
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        public SlaveInfo(int slaveNo)
        {
            SlaveNo = slaveNo;
            Name = "";
            StateText = "";
            AlStatusText = "";
            LastUpdatedUtc = DateTime.MinValue;
        }


        public string GetSlaveInfo()
        {
            return
                $"Slave {SlaveNo}: {Name}\n" +
                $"Alias={Alias}, StationAddress=0x{ConfigAddress:X4}\n" +
                $"Vendor=0x{VendorId:X8}, Product=0x{ProductCode:X8}, Revision=0x{RevisionNo:X8}\n" +
                $"State={StateText}\n" +
                $"AL=0x{AlStatusCode:X4} {AlStatusText}\n" +
                $"I={IBytes} bytes, O={OBytes} bytes\n" +
                $"CoE=0x{CoEDetails:X2}, FoE=0x{FoEDetails:X2}, EoE=0x{EoEDetails:X2}, SoE=0x{SoEDetails:X2}\n" +
                $"BlockLRW={BlockLRW}, EBus={EbusCurrentmA} mA\n" +
                $"LastUpdated={LastUpdatedUtc:HH:mm:ss}";
        }

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        public void UpdateStatus(SoemSlaveStatus status, string alStatusText)
        {
            StateText = GetStateText(status.State);
            AlStatusCode = status.AlStatus;
            AlStatusText = alStatusText ?? string.Empty;
            OBytes = status.OBytes;
            IBytes = status.IBytes;
            CoEDetails = status.CoEDetails;
            FoEDetails = status.FoEDetails;
            EoEDetails = status.EoEDetails;
            SoEDetails = status.SoEDetails;
            BlockLRW = status.BlockLRW != 0;
            EbusCurrentmA = status.EbusCurrentmA;
            LastUpdatedUtc = DateTime.UtcNow;

            DisplayText = GetSlaveInfo();
        }

        public static string GetStateText(ushort state)
        {
            return state switch
            {
                0x0001 => "INIT",
                0x0002 => "PRE-OP",
                0x0004 => "SAFE-OP",
                0x0008 => "OP",
                _ => $"0x{state:X4}",
            };
        }

    }




    //---UI표기 및 Flat클래스.
    public sealed class SDOFlatObject : INotifyPropertyChanged
    {
        public int SlaveNo { get; set; }
        public ushort Index { get; set; }
        public byte SubIndex { get; set; }

        public string IndexName { get; set; } = "";
        public string SubName { get; set; } = "";    //SubIndex가 있다면.
        public string DataType { get; set; } = "";   // SubIndex가 있다면 SubIndex의 타입이 우선.
        public ushort BitSize { get; set; }          // SubIndex에 있으면 SubIndex의 크기가 우선

        public bool HasSubIndex { get; set; } //서브 인덱스가 있을경우. 없으면 False, true의 경우 UI에서 읽고 쓰기 금지.

        public Flags Flags { get; set; }

        // 런타임 값(=SDOStore overlay)
        private string _currentValueText = "";
        public string CurrentValueText
        {
            get { return _currentValueText; }
            set
            {
                if (_currentValueText == value) return;
                _currentValueText = value;
                OnPropertyChanged(nameof(CurrentValueText));
            }
        }

        private string _currentValueRawHexText = "";

        public string CurrentValueRawHexText
        {
            get { return _currentValueRawHexText; }
            set
            {
                if (_currentValueRawHexText == value) return;
                _currentValueRawHexText = value;
                OnPropertyChanged(nameof(CurrentValueRawHexText));
            }

        }

        private SDOReadStatus _Readstatus;
        public SDOReadStatus ReadStatus
        {
            get { return _Readstatus; }
            set
            {
                if (_Readstatus == value) return;
                _Readstatus = value;
                OnPropertyChanged(nameof(ReadStatus));
            }
        }

        private SDOWriteStatus _Writestatus;
        public SDOWriteStatus WriteStatus
        {
            get { return _Writestatus; }
            set
            {
                if (_Writestatus == value) return;
                _Writestatus = value;
                OnPropertyChanged(nameof(WriteStatus));
            }
        }

        private string _lastErrorText = "";
        public string LastErrorText
        {
            get { return _lastErrorText; }
            set
            {
                if (_lastErrorText == value) return;
                _lastErrorText = value;
                OnPropertyChanged(nameof(LastErrorText));
            }
        }


        // ===== UI 편의 파생 =====
        public bool CanReadWrite
        {
            get { return HasSubIndex == false; } // 그룹행은 금지
        }

        public double RowOpacity
        {
            get { return HasSubIndex ? 0.45 : 1.0; } // “회색”을 opacity로 처리
        }

        public Thickness NameMargin
        {
            get { return HasSubIndex ? new Thickness(0) : new Thickness(16, 0, 0, 0); }
        }

        public string AddressText
        {
            get { return "0x" + Index.ToString("X4") + ":0x" + SubIndex.ToString("X2"); }
        }

        public string DisplayName
        {
            get
            {
                // 그룹행: IndexName만
                if (HasSubIndex) return IndexName;

                // 실제행: IndexName / SubName (SubName 없으면 IndexName만)
                if (!string.IsNullOrWhiteSpace(SubName)) return IndexName + " / " + SubName;
                return IndexName;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string name)
        {
            var handler = PropertyChanged;
            if (handler == null) return;
            handler(this, new PropertyChangedEventArgs(name));
        }


    }


    public sealed class FlatIndex
    {
        private readonly Dictionary<SDOKey, SDOFlatObject> _byKey = new Dictionary<SDOKey, SDOFlatObject>();

        public void Rebuild(IEnumerable<SDOFlatObject> rows)
        {
            _byKey.Clear();

            foreach (var r in rows)
            {
                if (r.HasSubIndex) continue; // 그룹행은 store 연동 제외

                var key = new SDOKey(r.SlaveNo, r.Index, r.SubIndex);
                _byKey[key] = r;
            }
        }

        public bool TryGet(SDOKey key, out SDOFlatObject row)
        {
            return _byKey.TryGetValue(key, out row);
        }
    }


  public struct SDOKey : IEquatable<SDOKey>
    {
        public int SlaveNo { get; }
        public ushort Index { get; }
        public byte SubIndex { get; }

        public SDOKey(int slaveNo, ushort index, byte subIndex)
        {
            SlaveNo = slaveNo;
            Index = index;
            SubIndex = subIndex;
        }

        public bool Equals(SDOKey other)
        {
            return SlaveNo == other.SlaveNo && Index == other.Index && SubIndex == other.SubIndex;
        }

        public override bool Equals(object obj)
        {
            if (!(obj is SDOKey)) return false;
            return Equals((SDOKey)obj);
        }

        public override int GetHashCode()
        {
            return SlaveNo ^ (Index << 8) ^ SubIndex;
        }
    }

    public enum SDOReadStatus
    {
        None,
        Pending,
        Ok,
        Abort,
        Timeout,
        Error
    }

    public enum SDOWriteStatus
    {
        None,
        Pending,
        Ok,
        Abort,
        Timeout,
        Error
    }


    public sealed class SDOPoint
    {
        public volatile byte[] LastRaw;

        public string DataType;

        public DateTime LastUpdateUtc;
        public long Seq;

        public volatile SDOReadStatus ReadStatus;
        public volatile uint AbortCode;

        public volatile string Error;

        //읽기상태 기록
        public volatile SDOWriteStatus WriteStatus;

    }

    public sealed class SDOStore
    {
        private readonly object _lock = new object();
        private readonly Dictionary<SDOKey, SDOPoint> _dic = new Dictionary<SDOKey, SDOPoint>();
        private readonly Dictionary<SDOKey, SDOFlatObject> _leafRowByKey = new Dictionary<SDOKey, SDOFlatObject>();

        private List<SDOKey> _cachedKeys;
        private List<SDOFlatObject> _moduleRows = new();

        private long _seq;

        // DataGrid ItemsSource로 사용
        public ObservableCollection<SDOFlatObject> Rows { get; } = new ObservableCollection<SDOFlatObject>();

        // (선택) 업데이트를 UI단에서 처리하고 싶으면 이벤트로 넘김
        public event Action<SDOKey, SDOPoint, SDOFlatObject> PointUpdated;

        private readonly ILogger _log;


        public SDOStore(ESIDevice Device, int Slaveno) 
        {
            _log = OPLogger.CreateLogger("SOEM_FrontEnd");

            if (Device == null) throw new ArgumentNullException(nameof(Device));

            // 1) datatype name -> ESIDataType
            var dtByName = new Dictionary<string, ESIDataType>(StringComparer.OrdinalIgnoreCase);
            foreach (var key in Device.Datatypes)
            {
                var dt = key.Value;
                if (dt == null) continue;
                if (string.IsNullOrWhiteSpace(dt.Name)) continue;

                if (!dtByName.ContainsKey(dt.Name))
                    dtByName.Add(dt.Name, dt);
            }

            // 2) SDO objects
            foreach (var kv in Device.SDOObjects)
            {
                var obj = kv.Value;
                if (obj == null) continue;

                if (!dtByName.TryGetValue(obj.DataType, out var dataType) && !Device.SupportsMdp)
                    throw new InvalidOperationException("Datatype not found: " + obj.DataType + " @ Index 0x" + obj.Index.ToString("X4"));
                AddObject(Rows, Slaveno, obj.Index, obj, dataType, dtByName);
            }
        }

        private void AddObject(ICollection<SDOFlatObject> rows, int slaveNo, ushort index,
            ESISDOObject obj, ESIDataType dataType, IReadOnlyDictionary<string, ESIDataType> dataTypes = null)
        {
            if (dataType?.SubType == null || dataType.SubType.Count == 0)
            {
                ushort bitSize = dataType?.BitSize is > 0 ? dataType.BitSize : obj.BitSize;
                AddLeaf(rows, slaveNo, index, 0, obj.Name, "", obj.DataType, bitSize, obj.Flags);
                return;
            }

            AddGroupRow(rows, slaveNo, index, obj.Name, obj.DataType, obj.BitSize, obj.Flags);
            foreach (var sub in dataType.SubType)
            {
                string subType = string.IsNullOrWhiteSpace(sub.Type) ? obj.DataType : sub.Type;
                Flags flags = MergeFlags(obj.Flags, sub.Flag);
                if ((index is 0xF030 or 0xF050) &&
                    dataTypes != null && dataTypes.TryGetValue(subType, out var array) &&
                    array.ArrayLowerBound is >= 1 and <= 255 && array.ArrayLength is >= 1 and <= 255 &&
                    array.BitSize == 32 * array.ArrayLength && !string.IsNullOrWhiteSpace(array.BaseType))
                {
                    int end = Math.Min(256, array.ArrayLowerBound + array.ArrayLength);
                    for (int slot = array.ArrayLowerBound; slot < end; slot++)
                        AddLeaf(rows, slaveNo, index, (byte)slot, obj.Name, "SubIndex " + slot.ToString("D3"), array.BaseType, 32, flags);
                    continue;
                }

                string subName = string.IsNullOrWhiteSpace(sub.Name) ? "SubIndex " + sub.SubIndex.ToString("D3") : sub.Name;
                AddLeaf(rows, slaveNo, index, sub.SubIndex, obj.Name, subName, subType, sub.BitSize, flags);
            }
        }

        internal void ReplaceModuleObjects(int slaveNo, MdpLayout layout)
        {
            lock (_lock)
            {
                var oldRows = _moduleRows;
                var newRows = new List<SDOFlatObject>();
                foreach (var row in oldRows)
                {
                    if (!row.HasSubIndex)
                    {
                        var key = new SDOKey(slaveNo, row.Index, row.SubIndex);
                        _dic.Remove(key);
                        _leafRowByKey.Remove(key);
                    }
                }

                foreach (var (index, description) in layout.SdoObjects)
                    AddObject(newRows, slaveNo, index, description.Object, description.DataType);

                _moduleRows = newRows;
                _cachedKeys = null;
                Dispatcher.UIThread.Post(() =>
                {
                    foreach (var row in oldRows)
                        Rows.Remove(row);
                    foreach (var row in newRows)
                        Rows.Add(row);
                });
            }
        }


        public SDOStore(int slaveNo)
        {
            _log = OPLogger.CreateLogger("SOEM_FrontEnd");
        }

        private static void AddGroupRow(ICollection<SDOFlatObject> rows, int slaveno, ushort index,
            string indexName, string dataType, ushort bitSize, Flags flags)
        {
            var row = new SDOFlatObject
            {
                SlaveNo = slaveno,
                Index = index,
                SubIndex = 0,
                HasSubIndex = true,      // 그룹행
                IndexName = indexName,
                SubName = "",
                DataType = dataType,
                BitSize = bitSize,
                Flags = flags
            };

            rows.Add(row);
        }

        private void AddLeaf(ICollection<SDOFlatObject> rows, int slaveno, ushort index, byte subIndex,
            string indexName, string subName, string dataType, ushort bitSize, Flags flags)
        {
            SDOKey key = new SDOKey(slaveno, index, subIndex);

            // 1.Point 등록(런타임)
            if (!_dic.TryGetValue(key, out var point))
            {
                point = new SDOPoint();
                _dic.Add(key, point);
            }
            point.DataType = dataType;

            // 2.Row 등록(UI)
            SDOFlatObject row = new SDOFlatObject
            {
                SlaveNo = slaveno,
                Index = index,
                SubIndex = subIndex,
                HasSubIndex = false,     // leaf
                IndexName = indexName,
                SubName = subName,
                DataType = dataType,
                BitSize = bitSize,
                Flags = flags
            };

            rows.Add(row);
            _leafRowByKey[key] = row;
        }

        private static Flags MergeFlags(Flags parent, Flags sub)
        {
            if (sub == null) return parent;
            if (parent == null) return sub;

            Flags flags = new Flags();

            // sub 쪽이 값이 있으면 sub 우선
            flags.Access = !string.IsNullOrWhiteSpace(sub.Access) ? sub.Access : parent.Access;
            flags.WriteRestrictions = !string.IsNullOrWhiteSpace(sub.WriteRestrictions) ? sub.WriteRestrictions : parent.WriteRestrictions;
            flags.Category = !string.IsNullOrWhiteSpace(sub.Category) ? sub.Category : parent.Category;
            flags.PDOMapping = !string.IsNullOrWhiteSpace(sub.PDOMapping) ? sub.PDOMapping : parent.PDOMapping;

            return flags;
        }

        public void UpdateOk(SDOKey key, byte[] raw, bool isRead)
        {
            if (raw == null) return;

            var copy = new byte[raw.Length];
            Buffer.BlockCopy(raw, 0, copy, 0, raw.Length);

            SDOPoint p;
            lock (_lock)
            {
                if (!_dic.TryGetValue(key, out p))
                {
                    // 예상 밖 키면 새로 만들되, DataType은 나중에 채워도 됨
                    p = new SDOPoint();
                    _dic[key] = p;
                }

                if (isRead == true)
                {
                    _seq++;
                    p.Seq = _seq;
                    p.LastUpdateUtc = DateTime.Now;
                    p.LastRaw = copy;
                    p.ReadStatus = SDOReadStatus.Ok;

                    p.AbortCode = 0;
                    p.Error = null;
                }
                else
                {
                    _seq++;
                    p.Seq = _seq;
                    p.LastUpdateUtc = DateTime.Now;
                    p.LastRaw = copy;
                    p.WriteStatus = SDOWriteStatus.Ok;

                    p.AbortCode = 0;
                    p.Error = null;
                }
            }

            //Row 갱신은 UIThread에서 하는 게 안전하므로, 이벤트로 던짐
            SDOFlatObject row = TryGetRow(key);

            var handler = PointUpdated;
            if (handler != null) handler(key, p, row);


            // Row 갱신(leaf만)
            if (row != null)
            {
                ApplyPointToRowOnUIThread(p, row, isRead);
            }

        }

        public void UpdateError(SDOKey key, string error, uint abortCode, bool isRead)
        {
            SDOPoint p;
            lock (_lock)
            {
                if (!_dic.TryGetValue(key, out p))
                {
                    p = new SDOPoint();
                    _dic[key] = p;
                }

                if (isRead == true)
                {
                    _seq++;
                    p.Seq = _seq;
                    p.LastUpdateUtc = DateTime.Now;
                    p.LastRaw = null;
                    p.ReadStatus = SDOReadStatus.Error; //abortCode 로 나중에 들어오면 코드로 변경.

                    p.AbortCode = abortCode;
                    p.Error = error;
                }
                else
                {
                    _seq++;
                    p.Seq = _seq;
                    p.LastUpdateUtc = DateTime.Now;
                    p.LastRaw = null;
                    p.WriteStatus = SDOWriteStatus.Error; //abortCode 로 나중에 들어오면 코드로 변경.

                    p.AbortCode = abortCode;
                    p.Error = error;

                }
            }

            SDOFlatObject row = TryGetRow(key);

            var handler = PointUpdated;
            if (handler != null) handler(key, p, row);

            if (row != null)
            {
                ApplyPointToRowOnUIThread(p, row, isRead);
            }
        }

        public void UpdatePending(SDOKey key, bool isRead)
        {
            SDOPoint p;
            lock (_lock)
            {
                if (!_dic.TryGetValue(key, out p))
                {
                    p = new SDOPoint();
                    _dic[key] = p;
                }

                _seq++;
                p.Seq = _seq;
                p.LastUpdateUtc = DateTime.Now;
                p.AbortCode = 0;
                p.Error = null;

                if (isRead == true)
                {
                    p.ReadStatus = SDOReadStatus.Pending;
                }
                else
                {
                    p.WriteStatus = SDOWriteStatus.Pending;
                }
            }

            SDOFlatObject row = TryGetRow(key);

            Action<SDOKey, SDOPoint, SDOFlatObject> handler = PointUpdated;
            if (handler != null)
            {
                handler(key, p, row);
            }

            if (row != null)
            {
                ApplyPointToRowOnUIThread(p, row, isRead);
            }
        }


        public IReadOnlyList<SDOKey> GetAllSDOKeyList()
        {
            lock (_lock)
            {
                _cachedKeys ??= new List<SDOKey>(_dic.Keys);
                return _cachedKeys;
            }
        }

        internal SDOFlatObject TryGetRow(SDOKey key)
        {
            lock (_lock)
                return _leafRowByKey.GetValueOrDefault(key);
        }


        public SDOPoint TryGetPoint(SDOKey key)
        {
            lock (_lock)
            {
                SDOPoint p;
                if (_dic.TryGetValue(key, out p)) return p;
                return null;
            }
        }

        public SDOPoint AddRuntimePoint(int slaveNo, ushort index, byte subIndex, string dataType, ushort bitSize)
        {
            SDOKey key = new SDOKey(slaveNo, index, subIndex);

            lock (_lock)
            {
                SDOPoint existingPoint;

                if (_dic.TryGetValue(key, out existingPoint))
                {
                    return existingPoint;
                }

                SDOPoint point = new SDOPoint();

                point.LastRaw = Array.Empty<byte>();
                point.DataType = dataType ?? "";
                point.LastUpdateUtc = DateTime.MinValue;
                point.Seq = 0;
                point.ReadStatus = SDOReadStatus.None;
                point.WriteStatus = SDOWriteStatus.None;
                point.AbortCode = 0;
                point.Error = null;

                _dic.Add(key, point);

                if (_cachedKeys != null)
                {
                    _cachedKeys = null;
                }

                if (_leafRowByKey.ContainsKey(key) == false)
                {
                    SDOFlatObject row = new SDOFlatObject();

                    row.SlaveNo = slaveNo;
                    row.Index = index;
                    row.SubIndex = subIndex;
                    row.HasSubIndex = false;

                    row.IndexName = MakeRuntimeName(index);
                    row.SubName = "SubIndex " + subIndex.ToString("D2");

                    row.DataType = dataType ?? "";
                    row.BitSize = bitSize;
                    row.Flags = new Flags
                    {
                        Access = "rw",
                        Category = "Runtime",
                        WriteRestrictions = "",
                        PDOMapping = ""
                    };

                    row.ReadStatus = SDOReadStatus.None;
                    row.WriteStatus = SDOWriteStatus.None;
                    row.LastErrorText = "";

                    Rows.Add(row);
                    _leafRowByKey.Add(key, row);
                }

                return point;
            }
        }

        private static string MakeRuntimeName(ushort index)
        {
            return "Runtime SDO 0x" + index.ToString("X4");
        }


        private void ApplyPointToRowOnUIThread(SDOPoint p, SDOFlatObject row, bool isread)
        {
            //UI 갱신은 반드시 UIThread에서
            Dispatcher.UIThread.Post(() =>
            {
                if (isread == true)
                {
                    row.ReadStatus = p.ReadStatus;
                    row.LastErrorText = p.Error ?? "";

                    if (p.ReadStatus == SDOReadStatus.Ok)
                    {
                        //Raw Hex값
                        row.CurrentValueRawHexText = FormatValueText(p, row);

                        //타입에 따라 변환된값.
                        row.CurrentValueText = FormatValueTextByType(p, row);
                    }
                    else if (p.ReadStatus == SDOReadStatus.Abort)
                    {
                        //에러값 Value 에 기록금지.
                        //row.CurrentValueText = "ABORT 0x" + p.AbortCode.ToString("X8");
                        //Console.WriteLine(row.CurrentValueRawHexText);

                        //_log.LogInformation(row.CurrentValueRawHexText);

                        _log.LogWarning("SDO read Aborted. Slave={Slave}, Index=0x{Index:X4}, Sub=0x{Sub:X2}, Status={Status}, Error={Error}", row.SlaveNo, row.Index, row.SubIndex, p.ReadStatus, p.Error ?? "");

                    }
                    else if (p.ReadStatus == SDOReadStatus.Timeout)
                    {
                        //에러값 Value 에 기록금지.
                        //row.CurrentValueText = "TIMEOUT";
                        //Console.WriteLine(row.CurrentValueRawHexText);
                        //_log.LogInformation(row.CurrentValueRawHexText);

                        _log.LogWarning("SDO read Timeout. Slave={Slave}, Index=0x{Index:X4}, Sub=0x{Sub:X2}, Status={Status}, Error={Error}", row.SlaveNo, row.Index, row.SubIndex, p.ReadStatus, p.Error ?? "");

                    }
                    else if (p.ReadStatus == SDOReadStatus.Error)
                    {
                        //에러값 Value 에 기록금지.
                        //row.CurrentValueText = "ERROR: " + (p.Error ?? "");
                        //Console.WriteLine(row.CurrentValueRawHexText);
                        //_log.LogInformation(row.CurrentValueRawHexText);

                        _log.LogWarning("SDO read Error. Slave={Slave}, Index=0x{Index:X4}, Sub=0x{Sub:X2}, Status={Status}, Error={Error}", row.SlaveNo, row.Index, row.SubIndex, p.ReadStatus, p.Error ?? "");

                    }
                    else
                    {
                        row.CurrentValueRawHexText = "";
                    }
                }
                else
                {
                    row.WriteStatus = p.WriteStatus;
                    row.LastErrorText = p.Error ?? "";

                    if (p.WriteStatus == SDOWriteStatus.Ok)
                    {
                        //Raw Hex값
                        row.CurrentValueRawHexText = FormatValueText(p, row);

                        //타입에 따라 변환된값.
                        row.CurrentValueText = FormatValueTextByType(p, row);
                    }
                    else if (p.WriteStatus == SDOWriteStatus.Abort)
                    {
                        //에러값 Value 에 기록금지.
                        //row.CurrentValueText = "ABORT 0x" + p.AbortCode.ToString("X8");
                        //Console.WriteLine(row.CurrentValueRawHexText);

                        _log.LogInformation(row.CurrentValueRawHexText);
                    }
                    else if (p.WriteStatus == SDOWriteStatus.Timeout)
                    {
                        //에러값 Value 에 기록금지.
                        //row.CurrentValueText = "TIMEOUT";
                        //Console.WriteLine(row.CurrentValueRawHexText);
                        _log.LogInformation(row.CurrentValueRawHexText);

                    }
                    else if (p.WriteStatus == SDOWriteStatus.Error)
                    {
                        //에러값 Value 에 기록금지.
                        //row.CurrentValueText = "ERROR: " + (p.Error ?? "");
                        //Console.WriteLine(row.CurrentValueRawHexText);
                        _log.LogInformation(row.CurrentValueRawHexText);

                    }
                    else
                    {
                        row.CurrentValueRawHexText = "";
                    }

                }
            });
        }

        private static string FormatValueTextByType(SDOPoint p, SDOFlatObject row)
        {
            var raw = p.LastRaw;
            if (raw == null || raw.Length == 0) return "";

            string dt = row.DataType;
            if (string.IsNullOrWhiteSpace(dt)) dt = p.DataType;

            dt = NormalizeDataType(dt);


            try
            {
                if (dt == "BOOLEAN")
                {
                    bool b = raw[0] != 0;
                    return b ? "True" : "False";
                }

                if (dt == "INT8")
                {
                    sbyte v = unchecked((sbyte)raw[0]);
                    return v.ToString();
                }

                if (dt == "UINT8")
                {
                    byte v = raw[0];
                    return v.ToString();
                }

                if (dt == "INT16")
                {
                    if (raw.Length < 2) return BytesToHex(raw);
                    short v = ReadInt16LE(raw, 0);
                    return v.ToString(); // 필요하면 + HexSuffix16((ushort)v)
                }

                if (dt == "UINT16")
                {
                    if (raw.Length < 2) return BytesToHex(raw);
                    ushort v = ReadUInt16LE(raw, 0);
                    return v.ToString();
                }

                if (dt == "INT32")
                {
                    if (raw.Length < 4) return BytesToHex(raw);
                    int v = ReadInt32LE(raw, 0);
                    return v.ToString();
                }

                if (dt == "UINT32")
                {
                    if (raw.Length < 4) return BytesToHex(raw);
                    uint v = ReadUInt32LE(raw, 0);
                    return v.ToString();
                }

                if (dt == "INT64")
                {
                    if (raw.Length < 8) return BytesToHex(raw);
                    long v = ReadInt64LE(raw, 0);
                    return v.ToString();
                }

                if (dt == "UINT64")
                {
                    if (raw.Length < 8) return BytesToHex(raw);
                    ulong v = ReadUInt64LE(raw, 0);
                    return v.ToString();
                }

                if (dt == "REAL32")
                {
                    if (raw.Length < 4) return BytesToHex(raw);
                    float v = ReadSingleLE(raw, 0);
                    return v.ToString("G9");
                }

                if (dt == "REAL64")
                {
                    if (raw.Length < 8) return BytesToHex(raw);
                    double v = ReadDoubleLE(raw, 0);
                    return v.ToString("G17");
                }

                if (dt == "VISIBLE_STRING")
                {
                    int n = 0;
                    while (n < raw.Length && raw[n] != 0) n++;
                    return System.Text.Encoding.ASCII.GetString(raw, 0, n);
                }
            }
            catch
            {
                // fallthrough
            }

            return BytesToHex(raw);

        }

        private static string NormalizeDataType(string dt)
        {
            dt = (dt ?? "").Trim().ToUpperInvariant();

            // 흔한 alias 통일
            if (dt == "BOOL") return "BOOLEAN";

            if (dt == "SINT") return "INT8";
            if (dt == "USINT") return "UINT8";

            if (dt == "INT") return "INT16";
            if (dt == "UINT") return "UINT16";
            if (dt == "INTEGER16") return "INT16";
            if (dt == "UNSIGNED16") return "UINT16";

            if (dt == "DINT") return "INT32";
            if (dt == "UDINT") return "UINT32";
            if (dt == "INTEGER32") return "INT32";
            if (dt == "UNSIGNED32") return "UINT32";

            if (dt == "LINT") return "INT64";
            if (dt == "ULINT") return "UINT64";
            if (dt == "INTEGER64") return "INT64";
            if (dt == "UNSIGNED64") return "UINT64";

            if (dt == "REAL") return "REAL32";
            if (dt == "LREAL") return "REAL64";

            if (dt.Contains("STRING")) return "VISIBLE_STRING";

            //혹시 몰라서..
            if (dt == "USINT16") return "UINT16";
            if (dt == "SINT32") return "INT32";
            if (dt == "UDINT32") return "UINT32";

            return dt;
        }

        //플랫폼 독립 little-endian reader들
        private static short ReadInt16LE(byte[] b, int o)
        {
            return unchecked((short)ReadUInt16LE(b, o));
        }
        private static ushort ReadUInt16LE(byte[] b, int o)
        {
            return (ushort)(b[o] | (b[o + 1] << 8));
        }

        private static int ReadInt32LE(byte[] b, int o)
        {
            return unchecked((int)ReadUInt32LE(b, o));
        }
        private static uint ReadUInt32LE(byte[] b, int o)
        {
            return (uint)(b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24));
        }

        private static long ReadInt64LE(byte[] b, int o)
        {
            return unchecked((long)ReadUInt64LE(b, o));
        }
        private static ulong ReadUInt64LE(byte[] b, int o)
        {
            uint lo = ReadUInt32LE(b, o);
            uint hi = ReadUInt32LE(b, o + 4);
            return ((ulong)hi << 32) | lo;
        }

        private static float ReadSingleLE(byte[] b, int o)
        {
            // BitConverter는 엔디안 의존
            if (BitConverter.IsLittleEndian)
                return BitConverter.ToSingle(b, o);

            var tmp = new byte[4];
            tmp[0] = b[o + 3]; tmp[1] = b[o + 2]; tmp[2] = b[o + 1]; tmp[3] = b[o + 0];
            return BitConverter.ToSingle(tmp, 0);
        }

        private static double ReadDoubleLE(byte[] b, int o)
        {
            if (BitConverter.IsLittleEndian)
                return BitConverter.ToDouble(b, o);

            var tmp = new byte[8];
            tmp[0] = b[o + 7]; tmp[1] = b[o + 6]; tmp[2] = b[o + 5]; tmp[3] = b[o + 4];
            tmp[4] = b[o + 3]; tmp[5] = b[o + 2]; tmp[6] = b[o + 1]; tmp[7] = b[o + 0];
            return BitConverter.ToDouble(tmp, 0);
        }



        private static string FormatValueText(SDOPoint p, SDOFlatObject row)
        {
            var raw = p.LastRaw;
            if (raw == null || raw.Length == 0) return "";

            string dt = row.DataType;
            if (string.IsNullOrWhiteSpace(dt)) dt = p.DataType;

            dt = (dt ?? "").Trim().ToUpperInvariant();


            return "0x"+BytesToHex(raw);
        }

        private static string BytesToHex(byte[] raw)
        {
            //정방향 MSB
            //if (raw == null || raw.Length == 0) return "";
            //var sb = new System.Text.StringBuilder(raw.Length * 2);
            //for (int i = 0; i < raw.Length; i++)
            //    sb.Append(raw[i].ToString("X2"));
            // return sb.ToString();

            //역방향 LSB
            if (raw == null || raw.Length == 0) return "";

            var sb = new System.Text.StringBuilder(raw.Length * 2);
            for (int i = raw.Length - 1; i >= 0; i--)
            {
                sb.Append(raw[i].ToString("X2"));
            }
            return sb.ToString();

        }


    }

    public sealed class DeviceESIInfo : INotifyPropertyChanged
    {
        private ESIDevice _ESIDeviceInfo;
        public ESIDevice ESIDeviceInfo
        {
            get
            {
                return _ESIDeviceInfo;
            }

            set
            {
                if (_ESIDeviceInfo == value)
                    return;
                _ESIDeviceInfo = value;
                OnPropertyChanged(nameof(ESIDeviceInfo));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string name = null)
        {
            var h = PropertyChanged;
            if (h != null)
                h(this, new PropertyChangedEventArgs(name));
        }
    }




    public sealed class SlaveStore
    {
        public int SlaveNo { get; private set; }

        private readonly object _pdoLock = new object();
        //private byte[] _lastPdoInputImage; // 최신 프레임

        private readonly SDOStore _sdo;

        private readonly DeviceESIInfo _deviceInfo;
        internal MdpResolver MdpResolver => _deviceInfo.ESIDeviceInfo?.MdpResolver;
        internal MdpLayout MdpLayout { get; set; }


        //나중에 SlaveInfo 처리하면서 같이 할것.
        private readonly SlaveInfo _SlaveInfo;

        //public string SlaveInfo
        //{
            //get
            //{
                //return _SlaveInfo.GetSlaveInfo();
            //}
        //}

        private object _BaseProfile;

        public object BaseProfile
        {
            get
            {
                return _BaseProfile;
            }
            set
            {

                if (_BaseProfile == value) 
                    return;
                _BaseProfile = value;
                //OnPropertyChanged(nameof(BaseProfile));
            }
        }

        public DeviceMode DeviceMode;

        public SlaveInfo SlaveInfo
        {
            get
            {
                return _SlaveInfo;
            }
        }

        public SDOStore SdoStore
        {
            get
            {
                return _sdo;
            }
        }

        // (권장) UI가 바로 쓰기 쉬운 Rows도 한 번 더 노출
        public ObservableCollection<SDOFlatObject> SdoRows
        {
            get
            {
                return _sdo.Rows;
            }
        }

        private readonly Microsoft.Extensions.Logging.ILogger _log;

        public SlaveStore(int slaveNo, SoemSlaveInfo SlaveInfo)
        {
            _log = OPLogger.CreateLogger("SOEM_FrontEnd");

            SlaveNo = slaveNo;

            _deviceInfo = new DeviceESIInfo();
            _SlaveInfo = new SlaveInfo(slaveNo)
            {
                Name = SlaveInfo.name ?? string.Empty,
                
                Alias = SlaveInfo.alias,
                ConfigAddress = SlaveInfo.configadr,

                VendorId = SlaveInfo.vendor,
                ProductCode = SlaveInfo.product,
                RevisionNo = SlaveInfo.revision,
                SerialNo = 0


            };

            //_deviceInfo 생성. 생성 전에 미리 ESI를 읽어둬야 함.
            ESIDevice dev = ESICatalog.GetDeviceData(SlaveInfo.product, SlaveInfo.vendor, SlaveInfo.revision);
            if (dev == null)
            {
                _deviceInfo.ESIDeviceInfo = null;

                _log.LogInformation(
                    "ESI not found. Runtime SDOStore created. Slave={Slave}, Name={Name}, Vendor=0x{Vendor:X8}, Product=0x{Product:X8}, Revision=0x{Revision:X8}",
                    slaveNo,
                    SlaveInfo.name ?? "",
                    SlaveInfo.vendor,
                    SlaveInfo.product,
                    SlaveInfo.revision);

                _sdo = new SDOStore(slaveNo);

                return;
            }

            _deviceInfo.ESIDeviceInfo = dev;
            _sdo = new SDOStore(dev, SlaveNo);
        }


        public SDOPoint TryGetSdo(ushort index, byte sub)
        {
            return _sdo.TryGetPoint(new SDOKey(SlaveNo, index, sub));
        }

        public SDOPoint GetOrCreateSdo(ushort index, byte subIndex, string dataType, ushort bitSize)
        {
            if (_sdo == null)
            {
                return null;
            }

            SDOPoint point = TryGetSdo(index, subIndex);

            if (point != null)
            {
                return point;
            }

            return _sdo.AddRuntimePoint(SlaveNo, index, subIndex, dataType, bitSize);
        }



        //프로파일 reading용.
        public T GetProfile<T>() where T : class
        {
            return BaseProfile as T;
        }

        public bool TryGetProfile<T>(out T profile) where T : class
        {
            profile = BaseProfile as T;
            return profile != null;
        }





    }


    public class Datamap : Singleton<Datamap>
    {
        private SlaveStore[] _slaves;
        private bool _initialized;

        private readonly object _lock = new object();

        private readonly ILogger _log;

        public Datamap()
        {
            _log = OPLogger.CreateLogger("SOEM_FrontEnd");
        }


        public int SlaveCount
        {
            get 
            { 
                lock (_lock) 
                { 
                    return _slaves != null ? _slaves.Length : 0; 
                } 
            }
        }

        public bool IsInit()
        {
            return _initialized;
        }


        public void Init(List<SoemSlaveInfo> slaveInfos)
        {
            lock (_lock)
            {
                //재 이니셜 라이즈 가능하도록.
                if (_initialized)
                {
                    //throw new InvalidOperationException("Already initialized.");
                    //Console.WriteLine("Already initialized. ReInitializing"); //재 이니셜라이징 되었다고 콘솔로그만.
                    _log.LogInformation("Already initialized. ReInitializing"); //콘솔에서 로그로 변경.

                }

                _slaves = new SlaveStore[slaveInfos.Count];

                for (int i = 0; i < slaveInfos.Count; i++)
                {
                    if (i == 0)
                    {
                        _slaves[i] = null;
                    }
                    else
                    {
                        _slaves[i] = new SlaveStore(i, slaveInfos[i]);
                    }
                    //Slave는 1부터. 0은 전체라서 일단 없는걸로 처리.

                }

                _initialized = true;
            }
        }

        public SlaveStore GetSlave(int slaveNo)
        {
            if(slaveNo <= 0)
                return null;

            lock (_lock)
            {
                if (!_initialized)
                {
                    return null;
                }

                if (_slaves == null)
                {
                    return null;
                }

                if (slaveNo < 0)
                {
                    return null;
                }

                if (slaveNo >= _slaves.Length)
                {
                    return null;
                }

                return _slaves[slaveNo];
            }
        }

        public bool UpdateSlaveStatus(int slaveNo, SoemSlaveStatus status, string alStatusText)
        {
            var slave = GetSlave(slaveNo);
            if (slave == null || slave.SlaveInfo == null)
                return false;

            slave.SlaveInfo.UpdateStatus(status, alStatusText);
            return true;
        }

    }






}
