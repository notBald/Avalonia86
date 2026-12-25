using Avalonia86.Core;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Avalonia86.Tools;

internal enum NetworkDeviceType
{
    Card,

    /// <summary>
    /// A network card in a PC Card (PCMCIA) socket
    /// </summary>
    PcCard,

    Modem
}

/// <param name="Nr">Slot number of the network card or PC Card, or the number of the COM port. Starts from 1.</param>
/// <param name="InternalName">The name used in 86Box.cfg</param>
internal readonly record struct NetworkDeviceInfo(NetworkDeviceType Type, int Nr, string InternalName);

/// <summary>
/// Finds the network cards and modems in a 86Box.cfg
/// </summary>
internal static class NetworkDevices
{
    //Limits in 86Box (NET_CARD_MAX, PCMCIA_SOCKETS and SERIAL_MAX - 1)
    private const int MAX_CARDS = 4, MAX_SOCKETS = 2, MAX_COM_PORTS = 7;

    //Modems used to be network cards. Newer versions of 86Box have them as a device on a COM port instead.
    private const string OLD_MODEM = "modem", COM_MODEM = "char_modem";

    /// <summary>
    /// Network cards come first, then PC Cards and modems.
    /// </summary>
    public static List<NetworkDeviceInfo> Find(RawConfig config)
    {
        var devices = new List<NetworkDeviceInfo>();
        var modems = new List<NetworkDeviceInfo>();

        if (config.TryGetValue("Network", out var network))
        {
            for (int nr = 1; nr <= MAX_CARDS; nr++)
            {
                string card = null;

                //Versions of 86Box that only supported one card
                if (nr == 1)
                    network.TryGetValue("net_card", out card);

                if (card == null)
                    network.TryGetValue($"net_{nr:00}_card", out card);

                if (IsNone(card))
                    continue;

                if (card == OLD_MODEM)
                    modems.Add(new NetworkDeviceInfo(NetworkDeviceType.Modem, OldModemPort(config, nr), COM_MODEM));
                else
                    devices.Add(new NetworkDeviceInfo(NetworkDeviceType.Card, nr, card));
            }
        }

        //The cards stay in the config when the controller is removed
        if (config.TryGetValue("PCMCIA", out var pcmcia) && pcmcia.TryGetValue("controller", out var controller)
            && !IsNone(controller) && controller != "0")
        {
            for (int nr = 1; nr <= MAX_SOCKETS; nr++)
            {
                //There are also PC Cards for storage and SCSI
                if (pcmcia.TryGetValue("socket_" + (char)('a' + nr - 1), out var card) && IsNetworkPcCard(card))
                    devices.Add(new NetworkDeviceInfo(NetworkDeviceType.PcCard, nr, card));
            }
        }

        if (config.TryGetValue("Ports (COM & LPT)", out var ports))
        {
            for (int nr = 1; nr <= MAX_COM_PORTS; nr++)
            {
                if (ports.TryGetValue($"serial{nr}_device", out var device) && device == COM_MODEM && IsPortEnabled(ports, nr))
                    modems.Add(new NetworkDeviceInfo(NetworkDeviceType.Modem, nr, COM_MODEM));
            }
        }

        devices.AddRange(modems);

        return devices;
    }

    private static bool IsNone(string name) => string.IsNullOrEmpty(name) || name == "none";

    private static bool IsNetworkPcCard(string name) => name is "3c589d" or "te100pc16";

    /// <remarks>
    /// 86Box only writes this setting when it's not the default, which is that COM1 and COM2 are enabled.
    /// </remarks>
    private static bool IsPortEnabled(Dictionary<string, string> ports, int nr)
    {
        return ports.TryGetValue($"serial{nr}_enabled", out var enabled) ? enabled != "0" : nr <= 2;
    }

    private static int OldModemPort(RawConfig config, int nr)
    {
        if (config.TryGetValue($"Standard Hayes-compliant Modem #{nr}", out var modem)
            && modem.TryGetValue("port", out var value)
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int port))
        {
            return port + 1;
        }

        return 1;
    }
}
