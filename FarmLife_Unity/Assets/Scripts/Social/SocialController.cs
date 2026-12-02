using UnityEngine;

namespace FarmLife.Social
{
    public class SocialController : MonoBehaviour
    {
        public SocialService Service { get; private set; }

        private void Awake()
        {
            Service = GetComponent<SocialService>() ?? gameObject.AddComponent<SocialService>();
        }
    }
}
