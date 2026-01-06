using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Contender : MonoBehaviour
{
    public TextMeshProUGUI votesText;

    private UIManager manager;

    [HideInInspector]
    public bool hideName;
    [HideInInspector]
    public string contenderName;
    [HideInInspector]
    public int votes;
    [HideInInspector]
    public Perk perk;
    [HideInInspector]
    public int damageDealt;

    [HideInInspector]
    public bool wonLast;
    [HideInInspector]
    public int wins;

    private void Start()
    {
        manager = FindObjectOfType<UIManager>();

        wonLast = false;
        wins = 0;
        hideName = false;
        damageDealt = 0;
        votes = 0;
        if (votesText != null) votesText.text = votes.ToString();
    }
    public void updateName(string name)
    {
        contenderName = name;

        // Reset stats if changing name
        wonLast = false;
        wins = 0;
        hideName = false;
    }

    public void addVote() 
    {
        if (votes < 20) votes++;
        votesText.text = votes.ToString();
    }

    public void removeVote() 
    {
        if (votes > 0) votes--;
        votesText.text = votes.ToString();
    }

    public void deleteContender()
    {
        if (manager != null && manager.canRemoveContender())
        {
            manager.removeContender(this);
            Destroy(gameObject);
        }
    }

    public void addWin()
    {
        wins++;
        wonLast = true;
    }
}
