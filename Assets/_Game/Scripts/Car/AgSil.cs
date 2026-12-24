using UnityEngine;

namespace Yanlama
{
    /// Oyunda üretilen ağı, sahibi silinince bellekten de siler.
    public class AgSil : MonoBehaviour
    {
        public Mesh ag;

        void OnDestroy()
        {
            if (ag)
                Destroy(ag);
        }
    }
}
