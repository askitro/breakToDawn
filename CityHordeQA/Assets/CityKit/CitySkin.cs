using UnityEngine;
namespace Dawn.City {
    // Editor-authored placement data only. No runtime generator, colliders or Update loop.
    [DisallowMultipleComponent,RequireComponent(typeof(MeshRenderer))]
    public sealed class CitySkin:MonoBehaviour {
        [HideInInspector] public GameObject visual;
        [HideInInspector] public string model;
        [HideInInspector] public int yaw;
        [HideInInspector] public bool originalVisible;
        [HideInInspector] public bool clipAtRoad;
    }
}
