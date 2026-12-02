using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura
{
    public sealed class YokaiVitals : MonoBehaviour
    {
        const float Width = .84f;
        EnemyBrain brain;
        Camera view;
        LineRenderer health, posture;
        public void Bind(EnemyBrain source)
        {
            brain = source;
            view = Camera.main;
            Track("HP track", .035f, Palette.MoonShadow, .07f);
            Track("Posture track", -.033f, Palette.MoonShadow, .046f);
            health = Track("HP", .035f, Palette.ToriiVermilion, .052f);
            posture = Track("Posture", -.033f, Palette.KaguraGold, .028f);
            health.sortingOrder = posture.sortingOrder = 1;
        }
        LineRenderer Track(string title, float y, Color tint, float thickness)
        {
            var t = MaterialLibrary.Group(transform, title, Vector3.up*y);
            var line = t.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = Resources.Load<Material>("SpiritParticles");
            line.useWorldSpace = false;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startColor = line.endColor = tint;
            line.widthMultiplier = thickness;
            line.SetPosition(0, Vector3.left * (Width / 2));
            line.SetPosition(1, Vector3.right * (Width / 2));
            return line;
        }
        void LateUpdate()
        {
            if (!view) view = Camera.main;
            if (view) transform.rotation = view.transform.rotation;
            health.SetPosition(1, Vector3.right * (Width * (brain.Hp/brain.MaxHp-.5f)));
            posture.SetPosition(1, Vector3.right * (Width * (brain.Posture/brain.Limit-.5f)));
        }
    }
}
