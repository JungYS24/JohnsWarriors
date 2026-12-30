using System;
using System.Collections.Generic;
namespace JohnsWarriors.Domain
{
    [Serializable] public class RoomCell
    {
        public int x,y,wall,floor,role;
        public List<Furnishing> items=new();
    }
    [Serializable] public class Furnishing
    {
        public int kind;
        public float x,y;
    }
    [Serializable] public class RoomPlan
    {
        public List<RoomCell> cells=new(){new RoomCell{role=(int)Activity.Wait}};
        public int Find(int x,int y)=>cells.FindIndex(c=>c.x==x && c.y==y);
        public int Destination(Activity a){
            int i=cells.FindIndex(c=>c.role==(int)a);
            return Math.Max(0,i);
        }
    }
    public partial class SimulationRunner
    {
        public RoomPlan headquarters=new();
    }
}
