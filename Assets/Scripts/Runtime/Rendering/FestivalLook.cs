using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonKagura
{
    // Indirection keeps the scene, the editor baker and the resource-based bootstrap on one URP profile.
    public sealed class FestivalLook : ScriptableObject
    {
        public VolumeProfile Profile;
    }
}
