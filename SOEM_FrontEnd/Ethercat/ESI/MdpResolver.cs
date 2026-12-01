using System;
using System.Collections.Generic;
using System.Linq;
using static SOEM_FrontEnd.Ethercat.ESI.ESIXMLData;

namespace SOEM_FrontEnd.Ethercat.ESI
{
    internal sealed class MdpResolver(
        ESIDevice device,
        IReadOnlyDictionary<uint, ESIModule> localModules,
        ILookup<uint, KeyValuePair<uint, ESIModule>> vendorModules)
    {
        internal uint? SlotIndexIncrement => device.SlotIndexIncrement;

        internal MdpLayout Resolve(IReadOnlyList<uint> moduleIdents, uint? onlineIndexDistance,
            Action<int, uint, string> reportSlot)
        {
            var layout = new MdpLayout();
            AddPdoEntries(layout, device.RxPdos, 0, 0, 0);
            AddPdoEntries(layout, device.TxPdos, 0, 0, 0);

            for (int slot = 0; slot < moduleIdents.Count; slot++)
            {
                uint ident = moduleIdents[slot];
                if (ident == 0)
                    continue;

                var module = FindModule(ident);
                reportSlot(slot + 1, ident, module?.Name);
                if (module == null)
                    continue;

                uint? indexIncrement = SlotIndexIncrement ?? onlineIndexDistance;
                foreach (var obj in module.SDOObjects.Values)
                {
                    uint? increment = IsPdoMappingIndex(obj.Index) ? device.SlotPdoIncrement : indexIncrement;
                    ushort? index = ResolveIndex(obj.Index, obj.DependOnSlot, obj.DependOnSlotGroup, slot, increment);
                    if (index is not ushort address || device.SDOObjects.ContainsKey(address.ToString()))
                        continue;

                    if (!module.Datatypes.TryGetValue(obj.DataType, out var dataType))
                        device.Datatypes.TryGetValue(obj.DataType, out dataType);
                    layout.SdoObjects.TryAdd(address, (obj, dataType));
                }

                AddPdoEntries(layout, module.RxPdos, slot, device.SlotPdoIncrement, indexIncrement);
                AddPdoEntries(layout, module.TxPdos, slot, device.SlotPdoIncrement, indexIncrement);
            }

            return layout;
        }

        private ESIModule FindModule(uint ident)
        {
            if (localModules.TryGetValue(ident, out var localModule))
                return localModule;

            return vendorModules[ident].Take(2).ToArray() is [{ Value: var module }] ? module : null;
        }

        private static void AddPdoEntries(MdpLayout layout, IEnumerable<ESIPDO> pdos, int slot,
            uint? pdoIncrement, uint? indexIncrement)
        {
            foreach (var pdo in pdos)
            {
                ushort? pdoIndex = ResolveIndex(pdo.Index, pdo.DependOnSlot, pdo.DependOnSlotGroup, slot, pdoIncrement);
                if (pdoIndex is not ushort mappingIndex)
                    continue;

                foreach (var entry in pdo.Entries)
                {
                    ushort? index = ResolveIndex(entry.Index, entry.DependOnSlot, entry.DependOnSlotGroup, slot, indexIncrement);
                    if (index is not ushort address || address == 0)
                        continue;

                    uint mapping = ((uint)address << 16) | ((uint)entry.SubIndex << 8) | entry.BitLength;
                    layout.PdoEntries.TryAdd((mappingIndex, mapping), entry);
                }
            }
        }

        private static bool IsPdoMappingIndex(ushort index) =>
            index is >= 0x1600 and <= 0x17FF or >= 0x1A00 and <= 0x1BFF;

        private static ushort? ResolveIndex(ushort index, bool dependOnSlot, bool dependOnSlotGroup,
            int slot, uint? increment)
        {
            if (dependOnSlotGroup)
                return null;
            if (!dependOnSlot || slot == 0)
                return index;
            if (increment is not uint distance)
                return null;

            long address = index + (long)slot * distance;
            return address <= ushort.MaxValue ? (ushort)address : null;
        }
    }

    internal sealed class MdpLayout
    {
        internal Dictionary<ushort, (ESISDOObject Object, ESIDataType DataType)> SdoObjects { get; } = new();
        internal Dictionary<(ushort PdoIndex, uint Mapping), ESIPDOEntry> PdoEntries { get; } = new();
        internal List<ESIPDOEntry> RxPdoMetadata { get; } = new();
        internal List<ESIPDOEntry> TxPdoMetadata { get; } = new();
    }
}
