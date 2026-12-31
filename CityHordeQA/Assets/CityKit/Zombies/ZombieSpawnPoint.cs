using UnityEngine;

namespace Dawn.City {
    [DisallowMultipleComponent]
    public sealed class ZombieSpawnPoint : MonoBehaviour {
        public enum State { 待机, 游荡, 直接追击 }
        [InspectorName("僵尸数量"), Min(1)] public int count = 20;
        [InspectorName("追击速度 (m/s)"), Range(0,15)] public float speed = 3.5f;
        [InspectorName("分布半径 (m)"), Min(0)] public float radius = 4;
        [InspectorName("最小间距 (m)"), Min(.6f)] public float spacing = .65f;
        [InspectorName("警戒距离 (m)"), Min(0)] public float wakeDistance = 12;
        [InspectorName("初始状态")] public State state;
        [InspectorName("随机种子")] public int seed = 1;
    }
}
