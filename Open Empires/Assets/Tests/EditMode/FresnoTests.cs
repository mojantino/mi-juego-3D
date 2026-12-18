using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace OpenEmpires.Tests
{
    public class FresnoTests
    {
        SimulationConfig config;
        GameSimulation sim;
        MapData map;
        const int O=FresnoTerrain.Origin;
        [SetUp]
        public void SetUp()
        {
            config=ScriptableObject.CreateInstance<SimulationConfig>();
            config.MapType=MapType.Fresno;
            sim=new GameSimulation(config);
            map=sim.MapData;
            for(int p=0;p<2;p++)
            {
                var b=map.BasePositions[p];
                for(int i=0;i<4;i++) for(int j=0;j<4;j++)
                    Assert.IsTrue(map.IsBuildable(b.x+i,b.y+j));
                sim.CreateBuilding(p,BuildingType.TownCenter,b.x,b.y,false,true);
                sim.ResourceManager.AddResource(p,ResourceType.Wood,1000);
            }
            map.ComputeHoleMap();
        }

        [TearDown] public void Dispose() => Object.DestroyImmediate(config);

        UnitData Worker(int owner,int x,int z)
        {
            var u=sim.UnitRegistry.CreateUnit(owner,map.TileToWorldFixed(O+x,O+z),
                sim.ConfigToFixed32(config.UnitMoveSpeed),sim.ConfigToFixed32(config.UnitRadius),sim.ConfigToFixed32(config.VillagerMass));
            u.CurrentHealth=u.MaxHealth=config.VillagerMaxHealth;
            u.AttackDamage=config.VillagerAttackDamage;
            u.AttackRange=sim.ConfigToFixed32(config.VillagerAttackRange);
            u.AttackCooldownTicks=config.VillagerAttackCooldownTicks;
            u.CarryCapacity=config.VillagerCarryCapacity;
            u.IsVillager=true;
            return u;
        }
        void Execute(ICommand cmd,int ticks)
        {
            var list=new List<ICommand>{cmd};
            sim.Tick(list);
            list.Clear();
            for(int i=1;i<ticks;i++) sim.Tick(list);
        }

        [Test] public void EntireChannelAndFallRejectPathsAndFoundations()
        {
            for(int z=0;z<map.Height;z++)
            {
                float local=z-O+.5f;
                int x=O+Mathf.FloorToInt(map.Valley.Channel(local));
                Assert.AreEqual(TileType.River,map.Tiles[x,z]);
                Assert.IsFalse(map.IsWalkable(x,z));
                Assert.IsFalse(map.IsBuildableForFarm(x,z));
                Assert.IsFalse(map.IsBuildable(x,z));
            }
            foreach(var p in new[]{new Vector2Int(9,7),new Vector2Int(8,0),new Vector2Int(-3,7)})
            {
                Assert.IsFalse(map.IsWalkable(O+p.x,O+p.y));
                Execute(new PlaceBuildingCommand(0,BuildingType.House,O+p.x,O+p.y),1);
            }
            Assert.AreEqual(2,sim.BuildingRegistry.GetAllBuildings().Count());
        }

        [Test] public void SeedsShareRulesAndPreserveConnectedStarts()
        {
            float min=100,max=-100;
            for(int seed=0;seed<32;seed++)
            {
                var layout=new MapData(FresnoTerrain.Size,FresnoTerrain.Size);
                MapGenerator.GenerateValley(layout,MapType.FresnoGenerated,seed);
                float river=layout.Valley.Channel(-19);
                min=Mathf.Min(min,river);
                max=Mathf.Max(max,river);
                foreach(var b in layout.BasePositions)
                {
                    for(int i=0;i<4;i++) for(int j=0;j<4;j++) Assert.IsTrue(layout.IsBuildable(b.x+i,b.y+j));
                    for(int i=-2;i<=7;i++) Assert.IsTrue(layout.IsWalkable(b.x+i,b.y-3));
                }
                var goal=layout.BasePositions[1]+Vector2Int.up*4;
                var path=GridPathfinder.FindPath(layout,layout.BasePositions[0]+Vector2Int.down,goal);
                Assert.IsTrue(path.Count>0 && path.Last()==goal);
                for(int j=0;j<layout.Height;j++)
                {
                    int x=O+Mathf.FloorToInt(layout.Valley.Channel(j-O+.5f));
                    Assert.AreEqual(TileType.River,layout.Tiles[x,j]);
                }
                Assert.AreEqual(river,new FresnoTerrain(seed).Channel(-19));
            }
            Assert.Greater(max-min,2);
        }

        [Test] public void WorkerCrossesValleyBetweenTownCenters()
        {
            var u=Worker(0,-4,-4);
            var goal=map.TileToWorldFixed(O-4,O-19);
            Execute(new MoveCommand(0,new[]{u.Id},goal),450);
            Assert.Less(Vector3.Distance(u.SimPosition.ToVector3(),goal.ToVector3()),1.5f);
        }

        [Test] public void WorkerFinishesHouse()
        {
            var u=Worker(0,-3,-5);
            Execute(new PlaceBuildingCommand(0,BuildingType.House,O-6,O-9,new[]{u.Id}),1200);
            var house=sim.BuildingRegistry.GetAllBuildings().Single(b=>b.Type==BuildingType.House);
            Assert.IsFalse(house.IsUnderConstruction,$"state {u.State} unit {u.Id} pos {u.SimPosition.ToVector3()} target {u.ConstructionTargetBuildingId}, building {house.Id}, started {house.ConstructionStarted}, remaining {house.ConstructionTicksRemaining}");
        }

        [Test] public void WorkerHarvestsAndDelivers()
        {
            var u=Worker(0,-2,-4);
            var node=map.AddResourceNode(ResourceType.Gold,new Vector3(O+1,0,O-7),3000,2,2);
            int before=sim.ResourceManager.GetPlayerResources(0).Gold;
            Execute(new GatherCommand(0,new[]{u.Id},node.Id),900);
            Assert.Less(node.RemainingAmount,3000);
            Assert.Greater(sim.ResourceManager.GetPlayerResources(0).Gold,before);
        }

        [Test] public void AttackOrderDamagesOpponent()
        {
            var a=Worker(0,-4,-11);
            var b=Worker(1,-4,-13);
            Execute(new AttackUnitCommand(0,new[]{a.Id},b.Id),90);
            Assert.Less(b.CurrentHealth,b.MaxHealth);
        }
    }
}
