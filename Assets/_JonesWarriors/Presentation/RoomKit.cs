using UnityEngine;
namespace JohnsWarriors.Presentation
{
    public sealed class RoomKit : ScriptableObject
    {
        public Texture2D room,lantern,sky;
        public GameObject[] props;
        // Stable order within each set is part of the save format.
        public GameObject[] normalP2,crystalP2;
        public Material pulse;
        public Texture2D[] wallpapers, floors;
    }
}
