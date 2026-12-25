using System;
using System.Collections.Generic;
using System.IO;
using Siemens.Engineering;
using Siemens.Engineering.HW;
using Siemens.Engineering.HW.Features;
using Siemens.Engineering.SW;
using Siemens.Engineering.SW.Alarm;

namespace DotNetSiemensPLCToolBoxLibrary.Projectfiles
{
    // Compiled against each supported version of the Openness API.
    internal static class PlcAlarmExport
    {
        private static IEnumerable<Device> Devices(Siemens.Engineering.Project project)
        {
            foreach (var device in project.Devices) yield return device;
            foreach (var device in project.UngroupedDevicesGroup.Devices) yield return device;
            var groups = new Stack<DeviceUserGroup>(project.DeviceGroups);
            while (groups.Count > 0)
            {
                var group = groups.Pop();
                foreach (var device in group.Devices) yield return device;
                foreach (var child in group.Groups) groups.Push(child);
            }
        }

        internal static void Export(Siemens.Engineering.Project project, string projectName, string exportPath)
        {
            var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var device in Devices(project))
            foreach (var item in device.DeviceItems)
            {
                var container = ((IEngineeringServiceProvider)item).GetService<SoftwareContainer>();
                if (!(container?.Software is PlcSoftware plc)) continue;
                var provider = plc.GetService<PlcAlarmTextProvider>();
                if (provider == null) continue;

                var directory = Path.Combine(exportPath, Component(projectName), Component(device.Name), Component(item.Name), "plcalarms");
                var target = Path.Combine(directory, "PLC-Meldetexte.xlsx");
                if (!targets.Add(target))
                    throw new InvalidOperationException($"Duplicate PLC alarm export path for {item.Name}.");
                Directory.CreateDirectory(directory);
                var temp = new FileInfo(Path.Combine(directory, Guid.NewGuid().ToString("N") + ".xlsx"));
                try
                {
                    // An empty language selection requests every available project language.
                    var result = provider.ExportInstanceTextsToXlsx(temp, new List<Language>(), PlcAlarmTextXlsxExportOption.None);
                    if (result.State == PlcAlarmTextXlsxResultState.Error)
                        throw new InvalidOperationException($"Alarm export failed for {item.Name}. See {result.LogFilePath}");
                    if (result.State == PlcAlarmTextXlsxResultState.Warning)
                        Console.Error.WriteLine($"Alarm export warning for {item.Name}. See {result.LogFilePath}");
                    if (File.Exists(target)) File.Replace(temp.FullName, target, null);
                    else File.Move(temp.FullName, target);
                }
                finally
                {
                    File.Delete(temp.FullName);
                }
            }
        }

        private static string Component(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.TrimEnd('.', ' ');
            if (name.Length == 0) throw new InvalidDataException("Empty alarm export folder name.");
            return name;
        }
    }
}
