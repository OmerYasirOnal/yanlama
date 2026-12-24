using UnityEngine;

namespace Yanlama
{
    /// Bir saatin gökyüzü resmi. Resources/Gok altında durur: oyun yalnız o anki saatinkini yükler (her biri 32 MB).
    public class Gok : ScriptableObject
    {
        public Cubemap kup;
    }
}
