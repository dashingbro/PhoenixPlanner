using MissionPlanner.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MissionPlanner.Swarm
{
    /// <summary>One autopilot on one of the links, as the swarm tools command it.</summary>
    public sealed class SwarmVehicle
    {
        public MAVLinkInterface Port;
        public MAVState Mav;
    }

    /// <summary>
    /// The autopilots the swarm tools work with, from every open link. Only component 1 autopilots are included, not
    /// the cameras, gimbals and other components a link can also report.
    /// </summary>
    public static class SwarmVehicles
    {
        public static List<SwarmVehicle> All()
        {
            var vehicles = new List<SwarmVehicle>();
            try
            {
                foreach (var port in MainV2.Comports.ToArray())
                {
                    if (port == null || port.MAVlist == null)
                        continue;

                    foreach (var mav in port.MAVlist)
                    {
                        if (!VehicleParamLoader.Eligible(port, mav))
                            continue;

                        vehicles.Add(new SwarmVehicle {Port = port, Mav = mav});
                    }
                }
            }
            catch
            {
            }

            return vehicles;
        }

        /// <summary>Makes the drone list match the vehicles on the links, keeping those already in it.</summary>
        public static void SyncDrones<T>(IList<T> drones, Func<MAVState, T> create) where T : DroneBase
        {
            var vehicles = All().Select(v => v.Mav).ToList();
            for (var i = drones.Count - 1; i >= 0; i--)
            {
                if (!vehicles.Contains(drones[i].MavState))
                    drones.RemoveAt(i);
            }

            foreach (var mav in vehicles)
            {
                if (!drones.Any(d => d.MavState == mav))
                    drones.Add(create(mav));
            }
        }

        public static string Label(MAVLinkInterface port, MAVState mav)
        {
            string name = "";
            try
            {
                if (port?.BaseStream != null)
                    name = port.BaseStream.PortName;
            }
            catch
            {
            }

            if (string.IsNullOrEmpty(name))
                name = port?.ToString() ?? "";

            return "MAV " + mav.sysid + " on " + name;
        }
    }
}
