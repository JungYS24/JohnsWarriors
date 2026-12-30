using UnityEngine;
namespace JohnsWarriors.Presentation
{
    public sealed class RoomKit : ScriptableObject
    {
        public Texture2D room,lantern,sky;
        public GameObject[] props;
        public Material pulse;
        public Texture2D[] wallpapers, floors;
    }
}
