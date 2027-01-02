using MissionPlanner.Mavlink;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MissionPlanner.Utilities
{
    /// <summary>
    /// Finds the other autopilots on a link. A vehicle at the end of a MAVLink chain doesn't pass its own telemetry
    /// back to the ground station until traffic for it has been seen, so the ground station has to ask each expected
    /// system for its version; the reply (and the heartbeats that follow) add it to the link's vehicle list.
    /// </summary>
    public static class VehicleDiscovery
    {
        /// <summary>The highest system id probed on a normal connect, where the vehicles aren't counted.</summary>
        public const uint DefaultMaxSysId = 10;

        /// <summary>The link's autopilot system ids (component 1).</summary>
        public static List<uint> KnownSysIds(MAVLinkInterface port)
        {
            if (port == null)
                return new List<uint>();

            var ids = new List<uint>();
            foreach (var id in port.MAVlist.GetRawIDS())
            {
                var sysid = (uint) (id >> 8);
                var compid = (byte) (id & 0xff);
                if (sysid != 0 && compid == (byte) MAVLink.MAV_COMPONENT.MAV_COMP_ID_AUTOPILOT1)
                    ids.Add(sysid);
            }

            return ids;
        }

        /// <summary>System ids from 1 to maxSysId that aren't in the list yet, in order.</summary>
        public static List<uint> MissingSysIds(IEnumerable<uint> present, uint maxSysId)
        {
            var known = new HashSet<uint>(present ?? Enumerable.Empty<uint>());
            var missing = new List<uint>();
            for (uint sysid = 1; sysid <= maxSysId; sysid++)
            {
                if (!known.Contains(sysid))
                    missing.Add(sysid);
            }
            return missing;
        }

        /// <summary>
        /// Probes for missing autopilots in the background for a few seconds. A later call for the same port replaces
        /// its probe.
        /// </summary>
        public static void EnsureProbed(MAVLinkInterface port, uint maxSysId = DefaultMaxSysId)
        {
            if (port == null || maxSysId == 0)
                return;

            lock (_lock)
            {
                if (_runs.TryGetValue(port, out var previous))
                    previous.Cancel();

                var cts = new CancellationTokenSource();
                _runs[port] = cts;
                Task.Run(() => ProbeLoop(port, maxSysId, cts));
            }
        }

        private static readonly object _lock = new object();
        private static readonly Dictionary<MAVLinkInterface, CancellationTokenSource> _runs =
            new Dictionary<MAVLinkInterface, CancellationTokenSource>();

        private static void ProbeLoop(MAVLinkInterface port, uint maxSysId, CancellationTokenSource cts)
        {
            var token = cts.Token;
            try
            {
                for (var round = 0; round < 20 && !cts.IsCancellationRequested; round++)
                {
                    if (port.BaseStream == null || !port.BaseStream.IsOpen)
                        return;

                    var missing = MissingSysIds(KnownSysIds(port), maxSysId);
                    if (missing.Count == 0)
                        return;

                    foreach (var sysid in missing)
                    {
                        if (cts.IsCancellationRequested)
                            return;
                        port.ProbeSystem(sysid);
                    }

                    token.WaitHandle.WaitOne(400);
                }
            }
            catch (Exception ex)
            {
                log.Warn("Probing vehicles failed", ex);
            }
            finally
            {
                lock (_lock)
                {
                    if (_runs.TryGetValue(port, out var current) && ReferenceEquals(current, cts))
                        _runs.Remove(port);
                }
                cts.Dispose();
            }
        }

        private static readonly log4net.ILog log =
            log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
    }
}
