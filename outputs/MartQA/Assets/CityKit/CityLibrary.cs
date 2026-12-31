using UnityEngine;
namespace Dawn.City {
    public sealed class CityLibrary:ScriptableObject {
        [System.Serializable] public class Part {
            public string id;
            public Vector3 size;
            public GameObject prefab;
        }
        public Part[] parts;
    }
}
