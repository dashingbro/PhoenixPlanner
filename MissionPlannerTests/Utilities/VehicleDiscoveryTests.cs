using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MissionPlanner.Utilities.Tests
{
    [TestClass]
    public class VehicleDiscoveryTests
    {
        [TestMethod]
        public void MissingSystemsAreTheIdsNotOnTheLinkYet()
        {
            CollectionAssert.AreEqual(new uint[] {2, 3, 4},
                VehicleDiscovery.MissingSysIds(new uint[] {1}, 4).ToArray());
            CollectionAssert.AreEqual(new uint[] {1, 3},
                VehicleDiscovery.MissingSysIds(new uint[] {2, 4}, 4).ToArray());
            CollectionAssert.AreEqual(new uint[0],
                VehicleDiscovery.MissingSysIds(new uint[] {1, 2, 3}, 3).ToArray());
            CollectionAssert.AreEqual(new uint[] {1, 2},
                VehicleDiscovery.MissingSysIds(null, 2).ToArray());
        }
    }
}
