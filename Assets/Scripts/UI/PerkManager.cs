using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PerkManager : MonoBehaviour
{
    public Dictionary<PerkType, Perk> allPerks = new Dictionary<PerkType, Perk>();
    private bool checkMissing = false;

    void Start()
    {
        //allPerks[PerkType.ENRAGE] = new Perk("Enrage", PerkType.ENRAGE); // Chance to get buffed when hit
        //allPerks[PerkType.MARTYRDOM] = new Perk("Martyrdom", PerkType.MARTYRDOM);
        //allPerks[PerkType.BUFF] = new Perk("Frenzy", PerkType.BUFF); //  Buff when killing
        allPerks[PerkType.FOCUS_TARGET] = new Perk("Predator", PerkType.FOCUS_TARGET, "", 1.3f);
        allPerks[PerkType.CRIT_CHANCE] = new Perk("+20% Crit Chance", PerkType.CRIT_CHANCE, "", 0.2f);
        allPerks[PerkType.CRIT_MULTI] = new Perk("+100% Crit Damage", PerkType.CRIT_MULTI, "", 1f);
        allPerks[PerkType.ATT_SPEED] = new Perk("+15% Attack Speed", PerkType.ATT_SPEED, "", 0.15f);
        allPerks[PerkType.DAMAGE] = new Perk("+20% Damage", PerkType.DAMAGE, "", 1.2f);
        allPerks[PerkType.DODGE] = new Perk("+15% Dodge Chance", PerkType.DODGE, "", 0.15f);
        allPerks[PerkType.HEALTH] = new Perk("+25% Health", PerkType.HEALTH, "", 1.25f);

        if (checkMissing)
        {
            // Check if any perks were missed and log a message if they were
            List<PerkType> keys = new List<PerkType>(allPerks.Keys);
            IEnumerable<PerkType> allPerkTypes = Enum.GetValues(typeof(PerkType)).Cast<PerkType>();
            foreach (PerkType type in allPerkTypes)
            {
                if (!keys.Contains(type)) Debug.LogWarning("Perk " + type + " missing contructor in PerkManager");
            }
        }
    }

    public Perk randomPerk()
    {
        return allPerks.Values.ToArray()[UnityEngine.Random.Range(0, allPerks.Values.Count)];
    }
}
