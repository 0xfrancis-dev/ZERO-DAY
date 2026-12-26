using UnityEngine;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>
    /// Gives an NPC object its body at run time. Looks up the person's CharacterDesign by <see cref="designId"/> and builds the figure with CharacterFactory.
    /// If an artist-made prefab exists at Resources/Models/&lt;designId&gt; it is used instead (give it children named Torso, ArmL, ArmR, LegL, LegR to keep the idle animation).
    /// </summary>
    public sealed class NpcAvatar : MonoBehaviour
    {
        public string designId = "";
        public Color fallbackShirt = new Color(0.3f, 0.3f, 0.4f), fallbackSkin = new Color(0.6f, 0.45f, 0.35f);

        private void Awake()
        {
            if (transform.Find("Visual") != null) return;
            var prefab = Resources.Load<GameObject>("Models/" + designId);
            if (prefab != null)
            {
                var model = Object.Instantiate(prefab, transform);
                model.name = "Visual";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                return;
            }
            CharacterDesign design;
            if (!CharacterDesigns.TryGet(designId, out design))
            {
                design = CharacterDesigns.Pedestrian(designId == null ? 0 : designId.Length);
                design.TopHex = ToHex(fallbackShirt); design.SkinHex = ToHex(fallbackSkin);
            }
            CharacterFactory.Build(design, transform, false);
        }

        private static string ToHex(Color c)
        {
            return "#" + Mathf.RoundToInt(c.r * 255f).ToString("X2") + Mathf.RoundToInt(c.g * 255f).ToString("X2") + Mathf.RoundToInt(c.b * 255f).ToString("X2");
        }
    }
}
