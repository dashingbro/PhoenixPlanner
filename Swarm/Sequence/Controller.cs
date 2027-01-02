using log4net;
using System.Threading;

namespace MissionPlanner.Swarm.Sequence
{
    public class Controller
    {
        private static readonly ILog log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public DroneGroup DG;

        bool threadrun;
        private Thread thread;

        public void Start()
        {
            if (threadrun == true)
            {
                return;
            }

            DG = new DroneGroup();

            foreach (var vehicle in SwarmVehicles.All())
            {
                log.Debug("Add Drone " + vehicle.Mav);
                DG.Drones.Add(new Drone() {MavState = vehicle.Mav});
            }

            thread = new Thread(mainloop) { IsBackground = true };
            thread.Start();

            DG.CurrentMode = DroneGroup.Mode.idle;
        }

        public void Stop()
        {
            threadrun = false;
            if (thread != null)
                thread.Join();
            thread = null;
        }

        private void mainloop()
        {
            threadrun = true;

            while (threadrun)
            {
                DG.UpdatePositions();

                System.Threading.Thread.Sleep(100);
            }
        }
    }
}
