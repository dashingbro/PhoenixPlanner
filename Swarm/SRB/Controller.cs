namespace MissionPlanner.Swarm.SRB
{
    public class Controller
    {
        public DroneGroup DG = new DroneGroup();
        bool threadrun;

        public void Start()
        {
            if (threadrun == true)
            {
                threadrun = false;
                return;
            }

            DG.Drones.Clear();
            foreach (var vehicle in SwarmVehicles.All())
            {
                DG.Drones.Add(new Drone() {MavState = vehicle.Mav});
            }

            new System.Threading.Thread(mainloop) { IsBackground = true }.Start();

            DG.CurrentMode = DroneGroup.Mode.idle;
        }

        public void Stop()
        {
            threadrun = false;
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
