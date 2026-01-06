using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Perk
{
    public string name;
    public PerkType type;
    public float multiplier;
    public string description;
    public Perk(string name, PerkType type, string description, float multiplier)
    {
        this.name = name;
        this.type = type;
        this.multiplier = multiplier;
        this.description = description;

    }
}
