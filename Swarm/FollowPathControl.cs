using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace MissionPlanner.Swarm
{
    public partial class FollowPathControl : Form
    {
        FollowPath SwarmInterface = null;
        bool threadrun = false;
        Dictionary<string, MAVState> mavStates = new Dictionary<string, MAVState>();

        public FollowPathControl()
        {
            InitializeComponent();

            SwarmInterface = new FollowPath();

            RefreshVehicleList();

            MessageBox.Show("this is beta, use at own risk");

            MissionPlanner.Utilities.Tracking.AddPage(this.GetType().ToString(), this.Text);
        }

        private void RefreshVehicleList()
        {
            var selected = CMB_mavs.SelectedValue as MAVState;
            var map = new Dictionary<string, MAVState>();

            foreach (var vehicle in SwarmVehicles.All())
            {
                var key = SwarmVehicles.Label(vehicle.Port, vehicle.Mav);
                var unique = key;
                var n = 1;
                while (map.ContainsKey(unique))
                    unique = key + " #" + (++n);
                map[unique] = vehicle.Mav;
            }

            var same = map.Count == mavStates.Count &&
                       map.All(kv => mavStates.TryGetValue(kv.Key, out var old) && old == kv.Value);
            if (same)
                return;

            mavStates = map;
            bindingSource1.DataSource = mavStates;
            CMB_mavs.DataSource = bindingSource1;
            CMB_mavs.ValueMember = "Value";
            CMB_mavs.DisplayMember = "Key";

            if (selected != null)
            {
                foreach (var kv in mavStates)
                {
                    if (kv.Value == selected)
                    {
                        CMB_mavs.SelectedValue = selected;
                        break;
                    }
                }
            }
        }

        private void CMB_mavs_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!(CMB_mavs.SelectedValue is MAVState mav) || mav.parent == null)
                return;

            MainV2.comPort = mav.parent;
            mav.parent.sysidcurrent = mav.sysid;
            mav.parent.compidcurrent = mav.compid;
        }

        private void BUT_Start_Click(object sender, EventArgs e)
        {
            if (threadrun == true)
            {
                threadrun = false;
                BUT_Start.Text = Strings.Start;
                return;
            }

            if (SwarmInterface != null)
            {
                new System.Threading.Thread(mainloop) { IsBackground = true }.Start();
                BUT_Start.Text = Strings.Stop;
            }
        }

        void mainloop()
        {
            threadrun = true;

            while (threadrun && !this.IsDisposed)
            {
                // update leader pos
                SwarmInterface.Update();

                // update other mavs
                SwarmInterface.SendCommand();

                // 5 hz
                System.Threading.Thread.Sleep(200);
            }
        }

        private void BUT_Arm_Click(object sender, EventArgs e)
        {
            if (SwarmInterface != null)
            {
                SwarmInterface.Arm();
            }
        }

        private void BUT_Disarm_Click(object sender, EventArgs e)
        {
            if (SwarmInterface != null)
            {
                SwarmInterface.Disarm();
            }
        }

        private void BUT_Takeoff_Click(object sender, EventArgs e)
        {
            if (SwarmInterface != null)
            {
                SwarmInterface.Takeoff();
            }
        }

        private void BUT_Land_Click(object sender, EventArgs e)
        {
            if (SwarmInterface != null)
            {
                SwarmInterface.Land();
            }
        }

        private void BUT_leader_Click(object sender, EventArgs e)
        {
            if (SwarmInterface != null)
            {
                SwarmInterface.setLeader(MainV2.comPort.MAV);
                BUT_Start.Enabled = true;
            }
        }

        private void BUT_connect_Click(object sender, EventArgs e)
        {
            Comms.CommsSerialScan.Scan(true);

            DateTime deadline = DateTime.Now.AddSeconds(50);

            while (Comms.CommsSerialScan.foundport == false)
            {
                System.Threading.Thread.Sleep(100);

                if (DateTime.Now > deadline)
                {
                    CustomMessageBox.Show("Timeout waiting for autoscan/no mavlink device connected");
                    return;
                }
            }

            bindingSource1.ResetBindings(false);
        }

        private void Control_FormClosing(object sender, FormClosingEventArgs e)
        {
            threadrun = false;
        }

        private void timer_status_Tick(object sender, EventArgs e)
        {
            RefreshVehicleList();
            var vehicles = SwarmVehicles.All();

            // clean up old
            foreach (var ctl in PNL_status.Controls.Cast<Control>().ToArray())
            {
                var match = ctl.Tag is MAVState state && vehicles.Any(v => v.Mav == state);
                if (!match)
                {
                    PNL_status.Controls.Remove(ctl);
                    ctl.Dispose();
                }
            }

            // setup new
            foreach (var vehicle in vehicles)
            {
                var mav = vehicle.Mav;
                var status = PNL_status.Controls.OfType<Status>().FirstOrDefault(ctl => ctl.Tag == mav);
                if (status == null)
                {
                    status = new Status {Tag = mav};
                    PNL_status.Controls.Add(status);
                }

                status.GPS.Text = mav.cs.gpsstatus >= 3 ? "OK" : "Bad";
                status.Armed.Text = mav.cs.armed.ToString();
                status.Mode.Text = mav.cs.mode;
                status.MAV.Text = SwarmVehicles.Label(vehicle.Port, mav);
                status.Guided.Text = mav.GuidedMode.x / 1e7 + "," + mav.GuidedMode.y / 1e7 + "," +
                                     mav.GuidedMode.z;
                status.Location1.Text = mav.cs.lat + "," + mav.cs.lng + "," + mav.cs.alt;
            }
        }
    }
}