using UnityEngine;
namespace CrimsonKagura
{
    public static class Ease
    {
        public static float OutCubic(float t) => 1-Mathf.Pow(1-Mathf.Clamp01(t),3);
        public static float OutBack(float t){float x=Mathf.Clamp01(t)-1;return 1+2.70158f*x*x*x+1.70158f*x*x;}
    }
}
