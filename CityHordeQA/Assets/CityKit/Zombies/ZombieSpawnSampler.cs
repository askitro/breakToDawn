using System.Collections.Generic;
using UnityEngine;

namespace Dawn.City {
    public sealed class ZombieSpawnSampler {
        public const int Limit = 5000;
        public readonly List<Vector2> positions = new();
        public readonly List<ZombieSpawnPoint> owners = new();
        public readonly Dictionary<ZombieSpawnPoint,int> counts = new();
        readonly Dictionary<Vector2Int,List<int>> bins = new();
        float largest;
        static Vector2Int Bin(Vector2 p) => Vector2Int.FloorToInt(p);

        public ZombieSpawnSampler(CityHordeNavigation nav, Vector2 start, ZombieSpawnPoint[] points) {
            nav.Target(start);
            foreach(var point in points) {
                counts[point]=0;
                if(!point.isActiveAndEnabled || Mathf.Abs(point.transform.position.y-nav.Ground)>.25f) continue;
                var center=CityHordeNavigation.Flat(point.transform.position);
                var rng=new System.Random(point.seed);
                float spacing=Mathf.Max(.6f,point.spacing);
                int target=Mathf.Min(point.count,Limit-positions.Count);
                int before=positions.Count;
                for(int j=0;j<target*40 && positions.Count-before<target;j++) {
                    var p=center;
                    if(j>0) {
                        if(target==1 || point.radius<=0) break;
                        float angle=(float)rng.NextDouble()*Mathf.PI*2;
                        p+=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*point.radius*Mathf.Sqrt((float)rng.NextDouble());
                    }
                    if(!nav.Reachable(nav.Cell(p)) || (p-start).sqrMagnitude<2.25f || !Clear(p,spacing)) continue;
                    var key=Bin(p);
                    if(!bins.TryGetValue(key,out var bin)) bins[key]=bin=new();
                    bin.Add(positions.Count);
                    largest=Mathf.Max(largest,spacing);
                    positions.Add(p);
                    owners.Add(point);
                }
                counts[point]=positions.Count-before;
            }
        }
        bool Clear(Vector2 p,float spacing) {
            var key=Bin(p);
            int r=Mathf.CeilToInt(Mathf.Max(largest,spacing));
            if(r>5) {
                for(int i=0;i<positions.Count;i++) if(TooNear(i)) return false;
                return true;
            }
            for(int y=-r;y<=r;y++) for(int x=-r;x<=r;x++)
                if(bins.TryGetValue(key+new Vector2Int(x,y),out var bin))
                    foreach(int i in bin) if(TooNear(i)) return false;
            return true;
            bool TooNear(int i) {
                float d=Mathf.Max(spacing,owners[i].spacing);
                return (positions[i]-p).sqrMagnitude<d*d;
            }
        }
    }
}
