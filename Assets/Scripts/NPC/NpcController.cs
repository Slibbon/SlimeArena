using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Utility;

public class NpcController : MonoBehaviour
{
    [HideInInspector]
    public Contender contender;
    private SkinnedMeshRenderer skinRenderer;
    private NavMeshAgent agent;
    private float powerMultiplier = 0.25f;
    private float scaleMultiplier = 0.25f;
    private int votes = 0;

    private float speed = 3f;
    private int attackDamage = 20;
    private float attackCooldown = 2f;
    private int health = 120;
    private float dodgeChance = 0.2f;
    private float critChance = 0.1f;
    private float critMultiplier = 2f;

    //public GameObject floatingText;
    public GameObject critParticles;
    public GameObject bloodParticles;
    public GameObject deathEffect;
    public Transform particleSpawnPos;
    public Image healthBar;
    public GameObject crownIcon;

    private float changeToAttackerChance = 0.15f;
    private float changeToCloseChance = 0.6f;
    private Timer changeTargetTimer;
    private Timer fleeTimer;

    private Transform attackerPos;
    private GameObject attacker;
    private float fleeChance = 0.2f;
    private float fleeChanceVariance = 0.13f;
    private float fleeChanceThreshold = 0.5f;
    private float fleeChanceThresholdVariance = 0.25f;
    private float fleeSpeedMultiplier = 1.2f;

    private bool predatorPerk;

    private NpcState state;
    private GameObject target;
    private List<GameObject> aliveEnemies;
    private float attackCooldownTimer = 0f;
    private Animator animator;
    private int maxHealth;
    private List<Collider> collidersInRange = new List<Collider>();

    public void setup(Contender contender)
    {
        this.contender = contender;

        crownIcon.SetActive(false);
        if (contender.wonLast)
        {
            crownIcon.SetActive(true);
            contender.wonLast = false;
        }

        contender.damageDealt = 0;
        predatorPerk = false;

        // Set name
        TextMeshProUGUI text = GetComponentInChildren<TextMeshProUGUI>();
        if (text != null) text.text = contender.hideName == true ? "" : contender.contenderName;

        // Change material if material with name exists in resource folder
        Material nameMat = Resources.Load<Material>(contender.contenderName);
        if (skinRenderer != null && nameMat != null)
        {
            skinRenderer.material = nameMat;
        }

        votes = contender.votes;
        if (votes > 0)
        {
            // Set multipliers
            float multiplier = (votes * powerMultiplier) + 1;
            attackDamage = (int)(attackDamage * multiplier);
            health = (int)(health * multiplier);
            fleeChanceThreshold -= multiplier * 0.05f; // 0.3 reduction with 20 votes (at 0.25 powerMultiplier)

            // Individual multipliers
            speed -= votes * 0.05f;
            transform.localScale = transform.localScale * ((votes * scaleMultiplier) + 1);
        }

        maxHealth = health;
        agent.speed = speed;

        if (contender.perk != null)
        {
            Debug.Log(contender.contenderName);
            // Modify stats based on perk
            switch (contender.perk.type)
            {
                case PerkType.DAMAGE:
                    Debug.Log("Damage Before: " + attackDamage);
                    attackDamage = (int)(attackDamage * contender.perk.multiplier);
                    Debug.Log("Damage After: " + attackDamage);
                    break;
                case PerkType.ATT_SPEED:
                    Debug.Log("Att Spd Before: " + attackCooldown);
                    attackCooldown = attackCooldown - (attackCooldown * contender.perk.multiplier);
                    Debug.Log("Att Spd After: " + attackCooldown);
                    break;
                case PerkType.DODGE:
                    Debug.Log("Dodge Before: " + dodgeChance);
                    dodgeChance += contender.perk.multiplier;
                    Debug.Log("Dodge After: " + dodgeChance);
                    break;
                case PerkType.HEALTH:
                    Debug.Log("Health Before: " + maxHealth);
                    maxHealth = (int)(maxHealth * contender.perk.multiplier);
                    health = maxHealth;
                    Debug.Log("Health After: " + maxHealth);
                    break;
                case PerkType.CRIT_CHANCE:
                    Debug.Log("Crit Before: " + critChance);
                    critChance += contender.perk.multiplier;
                    Debug.Log("Crit After: " + critChance);
                    break;
                case PerkType.CRIT_MULTI:
                    Debug.Log("Crit Mutli Before: " + critMultiplier);
                    critMultiplier += contender.perk.multiplier;
                    Debug.Log("Crit Mutli After: " + critMultiplier);
                    break;
                case PerkType.FOCUS_TARGET:
                    // Predators don't change targets, are immune to flee and move faster
                    predatorPerk = true;
                    Debug.Log("Speed Before: " + speed);
                    speed = speed * contender.perk.multiplier;
                    agent.speed = speed;
                    Debug.Log("Speed After: " + speed);
                    break;
                case PerkType.MARTYRDOM:
                case PerkType.ENRAGE:
                case PerkType.BUFF:
                default:
                    Debug.LogWarning("Perk of type " + contender.perk.type + " missing in NpcController setup");
                    break;
            }
        }
    }

    // Start is called before the first frame update
    void Awake()
    {
        skinRenderer = GetComponentInChildren<SkinnedMeshRenderer>();
        agent = GetComponent<NavMeshAgent>();

        state = NpcState.IDLE;
        animator = GetComponent<Animator>();

        changeTargetTimer = new Timer(10f, 5f);
        changeTargetTimer.TargetReached += Timer_ChangeTarget;

        fleeTimer = new Timer(4f, 1.5f);
        fleeTimer.TargetReached += Timer_StopFlee;
        fleeChance = UnityEngine.Random.Range(fleeChance - fleeChanceVariance, fleeChance + fleeChanceVariance);
        fleeChanceThreshold = UnityEngine.Random.Range(fleeChanceThreshold - fleeChanceThresholdVariance, fleeChanceThreshold + fleeChanceThresholdVariance);
    }

    // Update is called once per frame
    void Update()
    {
        if (attackCooldownTimer < attackCooldown)
        {
            attackCooldownTimer += Time.deltaTime;
        }

        if (health <= 0)
        {
            death();
            return;
        }

        updateState();
        performAction();
    }

    private void updateState()
    {
        // Do nothing if fleeing, state will be changed when fleeing ends
        if (state == NpcState.FLEE) return;

        getAliveEnemies();
        if (aliveEnemies == null)
        {
            // Game is over
            state = NpcState.IDLE;
            return;
        }
        else if (
            aliveEnemies != null && aliveEnemies.Count > 0 && target == null
        )
        {
            // Set new target
            setTarget();
        }

        if (target != null)
        {
            bool inRange = false;
            foreach (Collider collider in collidersInRange)
            {
                if (collider != null && collider.gameObject == target)
                {
                    inRange = true;
                    break;
                }
            }

            // Attack if in range, otherwise move closer
            if (inRange)
            {
                state = NpcState.ATTACKING;
            }
            else
            {
                state = NpcState.MOVING;
            }
        }
    }

    private void performAction()
    {
        switch (state)
        {
            case NpcState.FLEE:
                fleeTimer.updateTime(Time.deltaTime);
                if (attackerPos != null)
                {
                    Vector3 dirToAttacker = transform.position - attackerPos.position;
                    Vector3 newPos = transform.position + dirToAttacker;
                    agent.SetDestination(newPos);
                } 
                else
                {
                    if (agent != null) agent.ResetPath();
                    fleeTimer.completeTimer();
                }
                break;
            case NpcState.MOVING:
                agent.SetDestination(target.transform.position);
                if (!predatorPerk) changeTargetTimer.updateTime(Time.deltaTime);
                break;
            case NpcState.ATTACKING:
                agent.ResetPath();
                facePosition(target.transform.position);
                attack();
                break;
        }
    }

    private void Timer_ChangeTarget(object sender, EventArgs e)
    {
        setTarget();
    }

    private void Timer_StopFlee(object sender, EventArgs e)
    {
        state = NpcState.MOVING;
        agent.speed = speed;
    }

    private void setTarget(GameObject targ = null)
    {
        agent.ResetPath();
        if (targ != null)
        {
            // Change to specific target
            target = targ;
        }
        else
        {
            // Change to random or close target
            if (aliveEnemies.Count == 1) target = aliveEnemies[0];
            else if (aliveEnemies.Count > 1)
            {
                List<GameObject> filtered = aliveEnemies.Where(el => el != target).ToList();
                if (roll(changeToCloseChance)) {
                    GameObject closest = null;
                    float closestDistance = -1f;
                    foreach (GameObject npc in filtered)
                    {
                        float distance = Vector3.Distance(npc.transform.position, transform.position);
                        if (closest == null || distance < closestDistance) { 
                            closest = npc;
                            closestDistance = distance;
                        }
                    }
                    target = closest;
                } else {
                    target = filtered[UnityEngine.Random.Range(0, filtered.Count)];
                }
                
            }
        }
    }

    private void facePosition(Vector3 pos)
    {
        Vector3 targetDirection = pos - transform.position;
        float step = 3f * Time.deltaTime;
        Vector3 newDirection = Vector3.RotateTowards(transform.forward, targetDirection, step, 0.0f);
        transform.rotation = Quaternion.LookRotation(newDirection);
    }

    private void attack()
    {
        if (attackCooldownTimer >= attackCooldown)
        {
            if (animator != null)
            {
                animator.Play("Base Layer.slime_attack", 0, 0.2f);
            }
            NpcController controller = target.transform.GetComponent<NpcController>();
            if (controller != null)
            {
                // Make target take damage
                bool isCrit = roll(critChance);
                int damage = isCrit ? (int)(attackDamage * critMultiplier) : attackDamage;

                controller.takeDamage(damage, transform, gameObject, isCrit);
                attackCooldownTimer = 0f;
            }
        }
    }

    public void takeDamage(int damage, Transform attackerPos, GameObject attacker, bool isCrit = false)
    {
        if (roll(dodgeChance))
        {
            // Dodge, take no damage
            return;
        }

        if (isCrit) playParticles(critParticles);

        
        // Take Damage
        health -= damage;
        // Add damage dealt to attacker
        if (attacker != null) attacker.GetComponent<NpcController>().contender.damageDealt += damage;

        // Update HP bar
        if (healthBar != null && health > 0)
        {
            healthBar.fillAmount = health / (float)maxHealth;
        }
        playParticles(bloodParticles);

        int fleeHealthThreshold = (int)(maxHealth * fleeChanceThreshold);
        if (!predatorPerk && health < fleeHealthThreshold && roll(fleeChance))
        {
            // Flee
            agent.speed = speed * fleeSpeedMultiplier;
            state = NpcState.FLEE;
            this.attackerPos = attackerPos;
            this.attacker = attacker;
        }

        if (!predatorPerk && roll(changeToAttackerChance))
        {
            setTarget(attacker);
        }
    }

    private void death()
    {
        if (contender != null) UIManager.winners.Insert(0, contender);
        playParticles(deathEffect, 8f);
        Destroy(gameObject);
    }

    private bool roll(float percent)
    {
        // Roll between 0 and 1, percent chance is a float less than 1
        // If the roll is less than or equal to the percent then it succeeds
        float rolled = UnityEngine.Random.Range(0f, 1f);
        return rolled <= percent ? true : false;
    }

    private void playParticles(GameObject particles, float destroyTime = 3.5f)
    {
        if (particles != null && particleSpawnPos != null)
        {
            GameObject objInstance = Utils.playEffect(particles, particleSpawnPos.position, Quaternion.identity, destroyTime);
            if (objInstance != null)
            {
                // Scale each transform of the particles
                Transform[] transforms = objInstance.GetComponentsInChildren<Transform>();
                foreach (Transform trans in transforms)
                {
                    trans.localScale = trans.transform.localScale * (1 + (votes * 0.05f));
                }

            }
        }
    }

    private void getAliveEnemies()
    {
        GameObject[] npcs = GameObject.FindGameObjectsWithTag("NPC");
        if (npcs.Length > 1)
        {
            List<GameObject> remaining = new List<GameObject>();
            foreach (GameObject npc in npcs)
            {
                if (npc != gameObject)
                {
                    remaining.Add(npc);
                }
            }
            aliveEnemies = remaining;
        }
        else
        {
            aliveEnemies = null;
        }
    }

    //called when something enters the trigger
    private void OnTriggerEnter(Collider col)
    {
        //if the object is not already in the list
        if (!collidersInRange.Contains(col))
        {
            //add the object to the list
            collidersInRange.Add(col);
        }
    }

    //called when something exits the trigger
    private void OnTriggerExit(Collider col)
    {
        //if the object is in the list
        if (collidersInRange.Contains(col))
        {
            //remove it from the list
            collidersInRange.Remove(col);
        }
    }
}
