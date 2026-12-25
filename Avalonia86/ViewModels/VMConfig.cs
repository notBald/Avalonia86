using Avalonia86.Core;
using Avalonia86.Localization;
using Avalonia86.Tools;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Avalonia86.ViewModels;

/// <summary>
/// The parsed configuration for the machine
/// </summary>
/// <remarks>
/// These objects are short-lived/recreated when swaping between machines. 
/// </remarks>
public class VMConfig : ReactiveObject
{
    private readonly RawConfig _config;
    Dictionary<string, string> _machine, _other, _video, _sound, _floppy, _hdd, _input;

    public bool IsDefault => _config.Count == 0;

    public VMConfig() : this(new RawConfig()) { }
    internal VMConfig(RawConfig config)
    {
        _config = config;
        _isa_memory = new(ReadIsaMemory);
        _network = new(ReadNetwork);
        CreateDicts();
    }

    private void CreateDicts()
    {
        if (!_config.TryGetValue("Machine", out _machine))
            _machine = new Dictionary<string, string>();
        if (!_config.TryGetValue("Other peripherals", out _other))
            _other = new Dictionary<string, string>();
        if (!_config.TryGetValue("Video", out _video))
            _video = new Dictionary<string, string>();
        if (!_config.TryGetValue("Sound", out _sound))
            _sound = new Dictionary<string, string>();
        if (!_config.TryGetValue("Floppy and CD-ROM drives", out _floppy))
            _floppy = new Dictionary<string, string>();
        if (!_config.TryGetValue("Hard disks", out _hdd))
            _hdd = new Dictionary<string, string>();
        if (!_config.TryGetValue("Input devices", out _input))
            _input = new Dictionary<string, string>();
    }

    private string SystemInternal
    {
        get
        {
            string machine;

            if (!_machine.TryGetValue("machine", out machine))
                machine = "ibmpc";

            return machine;
        }
    }

    public string SystemMachine
    {
        get
        {
            string machine = SystemInternal;

            if (HWDB.Machines.TryGetValue(machine, out var full_name))
                return full_name.Value;

            return machine;
        }
    }

    public string SystemType
    {
        get
        {
            string machine = SystemInternal;

            if (HWDB.Machines.TryGetValue(machine, out var full_name))
                return full_name.Type;

            return "8088";
        }
    }

    /// <summary>
    /// Memory on the motherboard
    /// </summary>
    private int BoardMemoryKb
    {
        get
        {
            if (_machine.TryGetValue("mem_size", out string mem) &&
                int.TryParse(mem, NumberStyles.Integer, CultureInfo.InvariantCulture, out int kb) &&
                kb >= 0)
            {
                return kb;
            }

            return 64;
        }
    }

    /// <summary>
    /// Null if there are no ISA memory cards. Only created once, as this object is recreated when the config changes.
    /// </summary>
    private readonly Lazy<IsaMemorySummary> _isa_memory;

    private IsaMemorySummary ReadIsaMemory() => IsaMem.Read(_config, BoardMemoryKb, Is286);

    /// <summary>
    /// If the CPU is a 286 or better, and can thus have extended memory.
    /// </summary>
    private bool Is286
    {
        get
        {
            //86Box always writes the CPU, so the machine type is only needed for incomplete config files.
            if (!_machine.TryGetValue("cpu_family", out string cpu))
                return SystemType is not ("8088" or "8086" or "80186" or "V20");

            //There are variants of these, like "8088_europc"
            return cpu.Split('_')[0] is not ("8088" or "80c88" or "8086" or "80188" or "80186" or "necv20" or "necv30");
        }
    }

    /// <summary>
    /// Memory on the motherboard and ISA cards, not including EMS and upper memory.
    /// </summary>
    public string SystemMemory => FormatKb(_isa_memory.Value?.TotalKb ?? BoardMemoryKb);

    /// <summary>
    /// The ISA memory cards are set up in a way that is probably not intended. See MemoryDetails for the reason.
    /// </summary>
    public bool HasMemoryProblem => _isa_memory.Value?.Problems.Count > 0;

    /// <summary>
    /// What kind of memory the machine has, and what's wrong with it. Null when there are no ISA memory cards.
    /// </summary>
    public string MemoryDetails
    {
        get
        {
            var mem = _isa_memory.Value;
            if (mem == null)
                return null;

            var lines = new List<string>();

            add_size("HW.Mem.Conventional", mem.ConventionalKb);
            add_size("HW.Mem.Upper", mem.UpperKb);
            add_size("HW.Mem.Extended", mem.ExtendedKb);
            add_size("HW.Mem.Ems", mem.EmsKb);
            add_size("HW.Mem.Software", mem.SoftwareConfiguredKb);

            foreach (var card in mem.UnknownCards)
                lines.Add(string.Format(L.T("HW.Mem.Unknown"), card));

            if (mem.Problems.Count > 0)
            {
                lines.Add("");
                foreach (var problem in mem.Problems)
                    lines.Add(Describe(problem));
            }

            return string.Join(Environment.NewLine, lines);

            void add_size(string text, int kb)
            {
                if (kb > 0)
                    lines.Add(string.Format(L.T(text), FormatKb(kb)));
            }
        }
    }

    private static string Describe(MemoryProblem p)
    {
        return p.Type switch
        {
            MemoryProblemType.Gap => string.Format(L.T("HW.Mem.Gap"), p.Range.Start, p.Range.End),
            MemoryProblemType.Overlap => string.Format(L.T("HW.Mem.Overlap"), p.Range.Start, p.Range.End,
                p.Card, p.OtherCard ?? L.T("HW.Mem.Motherboard")),
            _ => string.Format(L.T("HW.Mem.Unused"), p.Card)
        };
    }

    private static string FormatKb(int kb) => FolderSizeCalculator.ConvertBytesToReadableSize(kb * 1024L);

    public string CPU
    {
        get
        {
            if (_machine.TryGetValue("cpu_family", out string cpu_str)
                && HWDB.Cpus.TryGetValue(cpu_str, out var vt))
            {
                return $"{vt.Type} {vt.Value}";
            }

            return "Intel 8088";
        }
    }

    public double Clockspeed
    {
        get
        {
            double mhz = 4.77;

            if (_machine.TryGetValue("cpu_speed", out string speed) && int.TryParse(speed, out int mh))
                mhz = mh / 1000000d;

            return mhz;
        }
    }

    public string CPUandMHz
    {
        get
        {
            return $"{CPU} / {Clockspeed:0.##} MHz";
        }
    }

    public string System2D
    {
        get
        {
            string int_name = "cga";

            if (_video.TryGetValue("gfxcard", out string gpu))
                int_name = gpu;

            if (HWDB.Video.TryGetValue(int_name, out string full_name))
                return full_name;

            return int_name;
        }
    }

    public string System3D
    {
        get
        {
            string int_name = "None";

            if (_video.TryGetValue("voodoo", out string gpu))
            {
                if (gpu == "1")
                {
                    int_name = "3Dfx Voodoo";

                    if (_config.TryGetValue("3Dfx Voodoo Graphics", out var dict))
                    {
                        if (dict.TryGetValue("type", out string type))
                        {
                            if (type == "1")
                            {
                                int_name = "Obsidian SB50";
                            }
                            else if (type == "2")
                            {
                                int_name += " 2";
                            }
                        }

                        if (dict.TryGetValue("sli", out string sli))
                        {
                            if (sli == "1")
                                int_name += " SLI";
                        }
                    }
                }
            }

            if (HWDB.Video.TryGetValue(int_name, out string full_name))
                return full_name;

            return int_name;
        }
    }

    public string SystemAud
    {
        get
        {
            string int_name = "None";

            if (_sound.TryGetValue("sndcard", out string snd))
                int_name = snd;

            if (HWDB.Sound.TryGetValue(int_name, out string full_name))
                return full_name;

            return int_name;
        }
    }

    public string SystemMidi
    {
        get
        {
            string int_name = "None";

            if (_sound.TryGetValue("midi_device", out string midi))
                int_name = midi;

            if (HWDB.Sound.TryGetValue(int_name, out string full_name))
                return full_name;

            return int_name;
        }
    }

    public string Floppy1
    {
        get
        {
            string int_name = "525_2dd";

            if (_floppy.TryGetValue("fdd_01_type", out string fdd))
                int_name = fdd;

            if (HWDB.FDD.TryGetValue(int_name, out string full_name))
                return full_name;

            return int_name;
        }
    }

    public string Floppy2
    {
        get
        {
            string int_name = "525_2dd";

            if (_floppy.TryGetValue("fdd_02_type", out string fdd))
                int_name = fdd;

            if (HWDB.FDD.TryGetValue(int_name, out string full_name))
                return full_name;

            return int_name;
        }
    }

    public string Floppy
    {
        get
        {
            return $"{Floppy1}, {Floppy2}";
        }
    }

    public string HardDisk
    {
        get
        {
            int hdd_id = 1;
            long bytes = 0;
            while(_hdd.TryGetValue($"hdd_{hdd_id:00}_parameters", out string pars))
            {
                string[] values = pars.Split(',');
                if (values.Length > 3)
                {
                    int s, h, c;
                    if (int.TryParse(values[0], out s) && int.TryParse(values[1], out h) && int.TryParse(values[2], out c))
                    {
                        bytes += s * h * c * 512L;
                    }
                }

                hdd_id++;
            }

            if (bytes != 0)
                return FolderSizeCalculator.ConvertBytesToReadableSize(bytes);

            return "None";
        }
    }

    public string CDROM
    {
        get
        {
            string int_name = "None";

            if (_floppy.TryGetValue("cdrom_01_parameters", out string cd))
            {
                int_name = "Yes";
            }

            return int_name;
        }
    }

    public string Mouse
    {
        get
        {
            string int_name = "None";

            if (_input.TryGetValue("mouse_type", out string mouse))
            {
                int_name = mouse;

                if (HWDB.Device.TryGetValue(int_name, out string full_name))
                    return full_name;
            }

            return int_name;
        }
    }

    public string Joystick
    {
        get
        {
            string int_name = "None";

            if (_input.TryGetValue("joystick_type", out string joystick))
            {
                int_name = joystick;

                if (HWDB.Device.TryGetValue(int_name, out string full_name))
                    return full_name;
            }

            return int_name;
        }
    }

    private readonly Lazy<List<NetworkDevice>> _network;

    /// <summary>
    /// If there is something to show in the network section
    /// </summary>
    public bool HasNetwork => _network.Value.Count > 0;

    /// <summary>
    /// Network cards and modems. Empty if there are none.
    /// </summary>
    public IReadOnlyList<NetworkDevice> Network => _network.Value;

    private List<NetworkDevice> ReadNetwork()
    {
        var found = NetworkDevices.Find(_config);
        var devices = new List<NetworkDevice>(found.Count);

        //The number is only of interest when there's more than one
        bool one_card = found.Count(d => d.Type == NetworkDeviceType.Card) == 1;

        foreach (var device in found)
        {
            string name = device.InternalName;

            if (name == "internal")
                name = L.T("HW.Net.Onboard");
            else if (HWDB.Network.TryGetValue(name, out string full_name) || HWDB.Char.TryGetValue(name, out full_name)
                || HWDB.Pcmcia.TryGetValue(name, out full_name))
                name = full_name;

            string label = device.Type switch
            {
                NetworkDeviceType.Modem => L.T("HW.Net.Modem"),
                NetworkDeviceType.PcCard => L.T("HW.Net.PcCard"),
                _ => one_card ? L.T("HW.Net.Card") : string.Format(L.T("HW.Net.CardNr"), device.Nr)
            };

            if (device.Type == NetworkDeviceType.Modem)
                name = $"{name} (COM{device.Nr})";

            devices.Add(new NetworkDevice(label, name));
        }

        return devices;
    }

    public bool IsSameDict(RawConfig config) => ReferenceEquals(config, _config);
}

/// <summary>
/// A line in the network section
/// </summary>
public sealed record NetworkDevice(string Label, string Name);
