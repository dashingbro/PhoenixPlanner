using log4net;
using System.Reflection;

namespace MissionPlanner.Swarm
{
    abstract class Swarm
    {
        internal static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod().DeclaringType);
        internal MAVState Leader = null;

        public void setLeader(MAVState lead)
        {
            Leader = lead;
        }

        public MAVState getLeader()
        {
            return Leader;
        }

        public void Arm()
        {
            foreach (var vehicle in SwarmVehicles.All())
            {
                if (vehicle.Mav == Leader)
                    continue;

                vehicle.Port.doARM(vehicle.Mav.sysid, vehicle.Mav.compid, true);
            }
        }

        public void Disarm()
        {
            foreach (var vehicle in SwarmVehicles.All())
            {
                if (vehicle.Mav == Leader)
                    continue;

                vehicle.Port.doARM(vehicle.Mav.sysid, vehicle.Mav.compid, false);
            }
        }

        public void Takeoff()
        {
            foreach (var vehicle in SwarmVehicles.All())
            {
                if (vehicle.Mav == Leader)
                    continue;

                vehicle.Port.setMode(vehicle.Mav.sysid, vehicle.Mav.compid, "GUIDED");

                vehicle.Port.doCommand(vehicle.Mav.sysid, vehicle.Mav.compid, MAVLink.MAV_CMD.TAKEOFF, 0, 0, 0, 0,
                    0, 0, 5);
            }
        }

        public void Land()
        {
            foreach (var vehicle in SwarmVehicles.All())
            {
                vehicle.Port.setMode(vehicle.Mav.sysid, vehicle.Mav.compid, "Land");
            }
        }

        public void Stop()
        {
        }

        public void GuidedMode()
        {
            foreach (var vehicle in SwarmVehicles.All())
            {
                if (vehicle.Mav == Leader)
                    continue;

                vehicle.Port.setMode(vehicle.Mav.sysid, vehicle.Mav.compid, "GUIDED");
            }
        }

        public void AutoMode()
        {
            foreach (var vehicle in SwarmVehicles.All())
            {
                if (vehicle.Mav == Leader)
                    continue;

                vehicle.Port.setMode(vehicle.Mav.sysid, vehicle.Mav.compid, "AUTO");
            }
        }

        public abstract void Update();

        public abstract void SendCommand();
    }
}