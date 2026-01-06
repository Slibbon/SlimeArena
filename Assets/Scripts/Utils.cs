using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Utility
{
    public class Utils
    {
        public static GameObject playEffect(GameObject effect, Vector3 location, Quaternion rotation, float destroyTime = 3.5f)
        {
            if (effect != null)
            {
                GameObject effectInstance = Object.Instantiate(effect, location, rotation); // Last part changes rotation
                Object.Destroy (effectInstance, destroyTime);
                return effectInstance;
            }
            return null;
        }
    }
}
