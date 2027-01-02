using MissionPlanner.Utilities;
using ProjNet.CoordinateSystems;
using ProjNet.CoordinateSystems.Transformations;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using GeoAPI.CoordinateSystems;
using GeoAPI.CoordinateSystems.Transformations;

namespace MissionPlanner.Swarm
{
    public partial class FormationControl : Form
    {
        Formation SwarmInterface = null;
        bool threadrun = false;
        Dictionary<string, MAVState> mavStates = new Dictionary<string, MAVState>();

        public FormationControl()
        {
            InitializeComponent();

            SwarmInterface = new Formation();

            TopMost = true;

            RefreshVehicleList();

            updateicons();

            this.MouseWheel += new MouseEventHandler(FollowLeaderControl_MouseWheel);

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

        void FollowLeaderControl_MouseWheel(object sender, MouseEventArgs e)
        {
            if (e.Delta < 0)
            {
                grid1.setScale(grid1.getScale() + 4);
            }
            else
            {
                grid1.setScale(grid1.getScale() - 4);
            }
        }

        void updateicons()
        {
            bindingSource1.ResetBindings(false);

            foreach (var vehicle in SwarmVehicles.All())
            {
                var mav = vehicle.Mav;
                if (mav == SwarmInterface.getLeader())
                {
                    ((Formation) SwarmInterface).setOffsets(mav, 0, 0, 0);
                    var vector = SwarmInterface.getOffsets(mav);
                    grid1.UpdateIcon(mav, (float) vector.x, (float) vector.y, (float) vector.z, false);
                }
                else
                {
                    var vector = SwarmInterface.getOffsets(mav);
                    grid1.UpdateIcon(mav, (float) vector.x, (float) vector.y, (float) vector.z, true);
                }
            }
            grid1.Invalidate();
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

            // make sure leader is high freq updates
            SwarmInterface.Leader.parent.requestDatastream(MAVLink.MAV_DATA_STREAM.POSITION, 10, SwarmInterface.Leader.sysid, SwarmInterface.Leader.compid);
            SwarmInterface.Leader.cs.rateposition = 10;
            SwarmInterface.Leader.cs.rateattitude = 10;

            while (threadrun && !this.IsDisposed)
            {
                // update leader pos
                SwarmInterface.Update();

                // update other mavs
                SwarmInterface.SendCommand();

                // 10 hz
                System.Threading.Thread.Sleep(100);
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
                var vectorlead = SwarmInterface.getOffsets(MainV2.comPort.MAV);

                foreach (var vehicle in SwarmVehicles.All())
                {
                    var mav = vehicle.Mav;
                    var vector = SwarmInterface.getOffsets(mav);

                    SwarmInterface.setOffsets(mav, (float) (vector.x - vectorlead.x),
                        (float) (vector.y - vectorlead.y),
                        (float) (vector.z - vectorlead.z));
                }

                SwarmInterface.setLeader(MainV2.comPort.MAV);
                updateicons();
                BUT_Start.Enabled = true;
                BUT_Updatepos.Enabled = true;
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

        public Vector3 getOffsetFromLeader(MAVState leader, MAVState mav)
        {
            //convert Wgs84ConversionInfo to utm
            CoordinateTransformationFactory ctfac = new CoordinateTransformationFactory();

            IGeographicCoordinateSystem wgs84 = GeographicCoordinateSystem.WGS84;

            int utmzone = (int)((leader.cs.lng - -186.0) / 6.0);

            IProjectedCoordinateSystem utm = ProjectedCoordinateSystem.WGS84_UTM(utmzone,
                leader.cs.lat < 0 ? false : true);

            ICoordinateTransformation trans = ctfac.CreateFromCoordinateSystems(wgs84, utm);

            double[] masterpll = { leader.cs.lng, leader.cs.lat };

            // get leader utm coords
            double[] masterutm = trans.MathTransform.Transform(masterpll);

            double[] mavpll = { mav.cs.lng, mav.cs.lat };

            //getLeader follower utm coords
            double[] mavutm = trans.MathTransform.Transform(mavpll);

            var heading = -leader.cs.yaw;

            var norotation = new Vector3(masterutm[1] - mavutm[1], masterutm[0] - mavutm[0], 0);

            norotation.x *= -1;
            norotation.y *= -1;

            return new Vector3(norotation.x * Math.Cos(heading * MathHelper.deg2rad) - norotation.y * Math.Sin(heading * MathHelper.deg2rad), norotation.x * Math.Sin(heading * MathHelper.deg2rad) + norotation.y * Math.Cos(heading * MathHelper.deg2rad), 0);
        }

        private void grid1_UpdateOffsets(MAVState mav, float x, float y, float z, Grid.icon ico)
        {
            if (mav == SwarmInterface.Leader)
            {
                CustomMessageBox.Show("Can not move Leader");
                ico.z = 0;
            }
            else
            {
                ((Formation)SwarmInterface).setOffsets(mav, x, y, z);
            }
        }

        private void Control_FormClosing(object sender, FormClosingEventArgs e)
        {
            threadrun = false;
        }

        private void BUT_Updatepos_Click(object sender, EventArgs e)
        {
            foreach (var vehicle in SwarmVehicles.All())
            {
                var mav = vehicle.Mav;
                mav.cs.UpdateCurrentSettings(null, true, vehicle.Port, mav);

                if (mav == SwarmInterface.Leader)
                    continue;

                Vector3 offset = getOffsetFromLeader(((Formation) SwarmInterface).getLeader(), mav);

                if (Math.Abs(offset.x) < 200 && Math.Abs(offset.y) < 200)
                {
                    grid1.UpdateIcon(mav, (float) offset.y, (float) offset.x, (float) offset.z, true);
                    ((Formation) SwarmInterface).setOffsets(mav, offset.y, offset.x, offset.z);
                }
            }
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

                if (mav == SwarmInterface.Leader)
                {
                    status.ForeColor = Color.Red;
                }
                else
                {
                    status.ForeColor = Color.Black;
                }
            }
        }

        private void but_guided_Click(object sender, EventArgs e)
        {
            if (SwarmInterface != null)
            {
                SwarmInterface.GuidedMode();
            }
        }

        private void but_auto_Click(object sender, EventArgs e)
        {
            if (SwarmInterface != null)
            {
                SwarmInterface.AutoMode();
            }
        }
    }
}