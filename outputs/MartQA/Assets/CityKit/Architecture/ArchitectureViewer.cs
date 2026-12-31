using UnityEngine;
using UnityEngine.InputSystem;

namespace Dawn.City
{
    // Only attached to the sample scene camera. Building prefabs have no runtime dependencies.
    [RequireComponent(typeof(Camera))]
    public sealed class ArchitectureViewer : MonoBehaviour
    {
        public LODGroup[] buildings;
        public GameObject street;
        public Vector3 streetPosition, streetTarget;
        public float streetFov = 48;
        private int selected, forced = -1;
        private Vector3 focus;
        private float azimuth, elevation, radius, initialDistance;
        Camera lens;

        void Start() => SelectView(0);

        public void SelectView(int index)
        {
            lens = GetComponent<Camera>();
            selected = Mathf.Clamp(index, 0, buildings.Length);
            if (street) street.SetActive(selected == 0);
            lens.clearFlags = selected == 0 ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.71f,.80f,.85f);
            lens.nearClipPlane = selected == 4 ? 1.6f : .18f;
            for (int i = 0; i < buildings.Length; i++)
                buildings[i].gameObject.SetActive(selected == 0 || selected == i + 1);

            if (selected == 0)
            {
                lens.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(streetFov * .5f * Mathf.Deg2Rad) * Mathf.Max(1f, 1.58f / lens.aspect)) * Mathf.Rad2Deg;
                transform.position = streetPosition;
                transform.LookAt(streetTarget);
                return;
            }
            var lod = buildings[selected - 1];
            var detail = lod.GetLODs()[0].renderers;
            var bounds = detail[0].bounds;
            foreach (var part in detail) bounds.Encapsulate(part.bounds);
            focus = bounds.center;
            lens.fieldOfView = 36;
            azimuth = selected == 10 ? 202 : selected == 11 ? 202 : selected == 12 ? 160 : selected == 8 ? -24 : selected == 1 ? 26 : 35;
            elevation = selected == 1 ? 14 : 12;
            float half = lens.fieldOfView * Mathf.Deg2Rad * .5f;
            float height = bounds.extents.y + bounds.extents.z * .28f;
            float width = (bounds.extents.x + .68f * bounds.extents.z) / lens.aspect;
            initialDistance = Mathf.Max(height, width) * 1.24f / Mathf.Tan(half) + bounds.extents.z * .6f;
            radius = initialDistance;
            Orbit();
        }

        public void Force(int level)
        {
            forced = level;
            foreach (var group in buildings) group.ForceLOD(Mathf.Min(level, group.lodCount - 1));
        }

        void Orbit()
        {
            transform.position = focus + Quaternion.Euler(-elevation, -azimuth, 0) * Vector3.forward * radius;
            transform.LookAt(focus);
        }

        void Update()
        {
            var key = Keyboard.current;
            if (key != null)
            {
                if (key.digit0Key.wasPressedThisFrame || key.escapeKey.wasPressedThisFrame) SelectView(0);
                if (key.digit1Key.wasPressedThisFrame) SelectView(1);
                if (key.digit2Key.wasPressedThisFrame) SelectView(2);
                if (key.digit3Key.wasPressedThisFrame) SelectView(3);
                if (key.digit4Key.wasPressedThisFrame) SelectView(4);
                if (key.digit5Key.wasPressedThisFrame && buildings.Length >= 5) SelectView(5);
                if (key.digit6Key.wasPressedThisFrame && buildings.Length >= 6) SelectView(6);
                if (key.digit7Key.wasPressedThisFrame && buildings.Length >= 7) SelectView(7);
                if (key.digit8Key.wasPressedThisFrame && buildings.Length >= 8) SelectView(8);
                if (key.digit9Key.wasPressedThisFrame && buildings.Length >= 9) SelectView(9);
                if (key.zKey.wasPressedThisFrame && buildings.Length >= 10) SelectView(10);
                if (key.xKey.wasPressedThisFrame && buildings.Length >= 11) SelectView(11);
                if (key.cKey.wasPressedThisFrame && buildings.Length >= 12) SelectView(12);
                if (key.rKey.wasPressedThisFrame) SelectView(selected);
                if (key.lKey.wasPressedThisFrame) Force(forced == 1 ? -1 : forced + 1);
            }
            var mouse = Mouse.current;
            if (selected == 0 || mouse == null) return;
            if (mouse.leftButton.isPressed)
            {
                var delta = mouse.delta.ReadValue();
                azimuth -= delta.x * .28f;
                elevation = Mathf.Clamp(elevation - delta.y * .25f, -7, 89);
            }
            float scroll = Mathf.Clamp(mouse.scroll.ReadValue().y, -120, 120);
            if (scroll != 0) radius = Mathf.Clamp(radius * Mathf.Exp(-Mathf.Sign(scroll) * .115f),
                .19f * initialDistance, 2.2f * initialDistance);
            Orbit();
        }

        void OnGUI()
        {
            var label = selected == 0 ? "STREET" : buildings[selected-1].name;
            GUI.Box(new Rect(14, Screen.height-42, Mathf.Min(Screen.width-28,790), 29),
                label + "   |   0 Street    1–9 Buildings    Z/X/C Fire    Drag / Wheel    R Reset    L " +
                (forced < 0 ? "Auto" : forced == 0 ? "Detail" : "Lite"));
        }
    }
}
