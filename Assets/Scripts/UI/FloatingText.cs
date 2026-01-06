using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;


public class FloatingText : MonoBehaviour
{
    public TextMeshProUGUI tmp;
    private float timeToLive = 3f;

    private void Start()
    {
        Destroy(gameObject, timeToLive);
    }

    public void setText(string text)
    {
        tmp.text = text;
    }
}
