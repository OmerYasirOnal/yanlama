using UnityEngine;

namespace Yanlama
{
    public class MeshLibrary : ScriptableObject
    {
        [TextArea]
        public string meta;
        public long stamp;
        public Mesh[] meshes;
    }
}
