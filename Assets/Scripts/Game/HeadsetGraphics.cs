using UnityEngine;

namespace SlipTrainer
{
    /// <summary>Cheaper lighting for the headset's own chip, which is far weaker than a PC graphics card.</summary>
    public static class HeadsetGraphics
    {
        /// <summary>A spare layer for the hall and crowd, so only the main light has to reach them.</summary>
        const int HallLayer = 8;

        public static void Lighten()
        {
            GameObject hall = GameObject.Find("Hall");
            if (hall != null)
            {
                foreach (Transform part in hall.GetComponentsInChildren<Transform>()) part.gameObject.layer = HallLayer;
                Transform beams = hall.transform.Find("Beams");
                if (beams != null) beams.gameObject.SetActive(false);
            }

            foreach (Light light in Object.FindObjectsByType<Light>())
            {
                if (light.shadows != LightShadows.None)
                {
                    light.shadows = LightShadows.Hard;
                    continue;
                }
                light.cullingMask = ~(1 << HallLayer);
                if (light.name == "Fill light") light.enabled = false;
            }
            // Makes up for the light that was switched off.
            RenderSettings.ambientSkyColor *= 1.25f;
            RenderSettings.ambientEquatorColor *= 1.25f;
        }
    }
}
