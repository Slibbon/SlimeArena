using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    private const int MAX_CONTENDERS = 49;
    public static List<Contender> winners = new List<Contender>();

    public GameObject npc;
    public GameObject[] spawnPositions;
    public GameObject[] outerSpawnPositions;
    public GameObject[] midSpawnPositions;

    [Header("UI Components")]
    public Transform contenderGrid;
    public GameObject contenderObj;
    public TextMeshProUGUI menuTitle;
    public TextMeshProUGUI perksTitle;
    public TextMeshProUGUI perksContender;
    public TextMeshProUGUI perkPanel1;
    public TextMeshProUGUI perkPanel2;
    public TextMeshProUGUI perkPanel3;
    public GameObject winsGrid;
    public GameObject winsTextPrefab;
    public GameObject[] finishPanels = new GameObject[3];
    public GameObject speedButton;
    public GameObject playIcon;
    public GameObject speedIcon;
    public GameObject stopButton;

    [Header("Menu Objects")]
    public GameObject menu;
    public GameObject perkMenu;
    public GameObject finishMenu;
    public GameObject autoplayMenu;

    [Header("Autoplay Objects")]
    public TMP_InputField numberOfGamesInput;
    public TMP_InputField numberOfWinsInput;
    public Toggle[] autoplayToggles;

    private List<Contender> contenders = new List<Contender>();
    private PerkManager perkManager;
    private List<Perk> availablePerks = new List<Perk>();
    private int perksChosen;
    private int timescaleModifier = 10;

    private MenuState menuState;
    private bool perkMode = false;
    private bool autoMode = false;
    private bool stoppedAuto = false;
    private AutoplayOption autoplayOption;
    private int autoplayOptionCount = -1;
    private int autoplayGamesPlayed = 0;

    private float menuDisplayTimer = 4f;
    private float menuDisplayCount = 0f;

    // Start is called before the first frame update
    void Start()
    {
        toggleSpeed(true);

        clearWinners();
        perkManager = GetComponent<PerkManager>();
        stopButton.SetActive(false);
        changeMenu(menu);
        spawnPositions = GameObject.FindGameObjectsWithTag("Spawn");
        outerSpawnPositions = GameObject.FindGameObjectsWithTag("OuterSpawn");
        midSpawnPositions = GameObject.FindGameObjectsWithTag("MidSpawn");
        perksChosen = 0;
        addContender();
        addContender();
    }

    void Update()
    {
        // Show stop button if automode
        if (menuState == MenuState.FIGHTING) { 
            if (autoMode && !stoppedAuto) stopButton.SetActive(true);
            speedButton.SetActive(true);
        } else
        {
            speedButton.SetActive(false);
        }

        if (menuState == MenuState.PERKS)
        {
            perksTitle.text = "Perk Selection (" + (perksChosen + 1) + "/" + contenders.Count.ToString() + ")";
            perksContender.text = contenders[perksChosen].contenderName != "" ? contenders[perksChosen].contenderName : "Contender " + (perksChosen + 1);
        }

        GameObject[] npcs = GameObject.FindGameObjectsWithTag("NPC");
        if (menuState == MenuState.FIGHTING && npcs.Length <= 1 && menu.activeSelf == false)
        {
            // Activate menu after the timer is complete
            menuDisplayCount += Time.deltaTime;
            if (menuDisplayCount >= menuDisplayTimer)
            {
                if (npcs.Length == 1) { 
                    winners.Insert(0, npcs[0].GetComponent<NpcController>().contender);
                    winners[0].addWin();
                }
                foreach (GameObject npc in npcs)
                {
                    // Delete remaining npcs
                    Destroy(npc);
                }
                finish();
                perksChosen = 0;
            }
        }
        else menuDisplayCount = 0f;
    }

    public void addContender()
    {
        if (contenders.Count < MAX_CONTENDERS)
        {
            GameObject contender = Instantiate(contenderObj, new Vector3(0, 0, 0), Quaternion.identity);
            contender.transform.SetParent(contenderGrid);
            contenders.Add(contender.GetComponent<Contender>());
            menuTitle.text = "Contenders (" + contenders.Count + ")";
        }
    }

    public void removeContender(Contender contender)
    {
        contenders.Remove(contender);
        menuTitle.text = "Contenders (" + contenders.Count + ")";
    }

    public bool canRemoveContender()
    {
        return contenders.Count > 2;
    }

    public void startFight()
    {
        updateWins();
        if (perkMode && menuState == MenuState.MAIN && !autoMode)
        {
            // Perk selection
            menuState = MenuState.PERKS;
            perksChosen = 0;
            randomisePerks();
            changeMenu(perkMenu);
        } 
        else if (autoMode && menuState == MenuState.MAIN)
        {
            // Autoplay option selection
            menuState = MenuState.AUTOPLAY_OPTIONS;
            changeMenu(autoplayMenu);
        }
        else
        {
            if (menuState == MenuState.AUTOPLAY_OPTIONS) setupAutomode();
            else if (!autoMode) clearWinners(); // Clear winners each game if not automode

            // Start fight
            System.Random random = new System.Random();
            List<GameObject> spawns = spawnPositions.ToList();
            if (contenders.Count > spawnPositions.Length)
            {
                // Add middle spawn positions
                spawns.AddRange(midSpawnPositions);
                if (contenders.Count > spawns.Count)
                {
                    // Add the outer spawn points to the spawn point pool if there are more than 25 contenders
                    spawns.AddRange(outerSpawnPositions);
                }
            }
            // Randomise the spawn locations
            GameObject[] shuffledSpawns = spawns.OrderBy(x => random.Next()).ToArray();
            for (int i = 0; i < contenders.Count; i++)
            {
                Contender contender = contenders[i];
                if (contender.contenderName == "")
                {
                    // Set default name but don't show it in game
                    contender.hideName = true;
                    contender.contenderName = "Contender " + (i + 1).ToString();
                }
                // Spawn NPCs
                GameObject spawned = Instantiate(npc, shuffledSpawns[i].transform.position, Quaternion.identity);
                NpcController controller = spawned.GetComponent<NpcController>();
                if (controller != null)
                {
                    controller.setup(contender);
                }
            }
            changeMenu(null);
            menuState = MenuState.FIGHTING;
        }
    }

    private void clearWinners()
    {
        winners.Clear();
        foreach (Contender contender in contenders)
        {
            contender.wins = 0;
        }
        updateWins();
    }

    private void setupAutomode()
    {
        clearWinners();
        if (perkMode && autoMode)
        {
            // Give random perks if perkmode is selected too
            foreach (Contender contender in contenders)
            {
                contender.perk = perkManager.randomPerk();
            }
        }

        autoplayGamesPlayed = 0;
        autoplayOption = getSelectedAutoplayOption();
        switch (autoplayOption)
        {
            // Set up number of wins or games needing to be played
            case AutoplayOption.UNTIL_GAMES:
                autoplayOptionCount = int.Parse(numberOfGamesInput.text);
                break;
            case AutoplayOption.UNTIL_WINS:
                autoplayOptionCount = int.Parse(numberOfWinsInput.text);
                break;
        }
    }

    private void finish()
    {
        updateWins();
        if (autoMode)
        {
            autoplayGamesPlayed++;
            switch (autoplayOption)
            {
                case AutoplayOption.UNTIL_GAMES:
                    // Stop if designated number of games is reached
                    if (autoplayGamesPlayed >= autoplayOptionCount) stopAutoplay();
                    break;
                case AutoplayOption.UNTIL_WINS:
                    foreach (Contender contender in winners)
                    {
                        // Stop if wins are reached
                        if (contender.wins >= autoplayOptionCount)
                        {
                            stopAutoplay();
                            break;
                        }
                    }
                    break;
            }

            if (stoppedAuto)
            {
                // Reset variables and change menu
                toggleSpeed(true);
                changeMenu(menu);
                menuState = MenuState.MAIN;
                stoppedAuto = false;
            } 
            else
            {
                startFight();
            }
            return;
        }

        for (int i = 0; i < finishPanels.Length; i++)
        {
            // Hide panels, if there are at least 3 winners they will be shown again
            finishPanels[i].SetActive(false);
            Contender winner = winners.ElementAtOrDefault(i);
            if (winner != null)
            {
                TextMeshProUGUI[] textComponents = finishPanels[i].GetComponentsInChildren<TextMeshProUGUI>();
                textComponents[1].text = winner.contenderName;
                textComponents[2].text = "Damage Dealt: " + winner.damageDealt.ToString();
                finishPanels[i].SetActive(true);
            }
        }

        toggleSpeed(true);
        changeMenu(finishMenu);
        menuState = MenuState.FINISHED;
    }

    private void randomisePerks()
    {
        availablePerks.Clear();
        PerkType[] options = perkManager.allPerks.Keys.ToArray();

        int chosenIndex = 0;
        for (int i = 0; i < 3; i++)
        {
            // Choose 3 random perks, remove selected ones from the array
            chosenIndex = UnityEngine.Random.Range(0, options.Length);
            availablePerks.Add(perkManager.allPerks[options[chosenIndex]]);
            options = options.Where(x => x != options[chosenIndex]).ToArray();
        }
        // Add a random perk as 4th option (random button)
        availablePerks.Add(perkManager.randomPerk());

        // Set panel text
        perkPanel1.text = availablePerks[0].name;
        perkPanel2.text = availablePerks[1].name;
        perkPanel3.text = availablePerks[2].name;
    }

    public void exitMenu()
    {
        changeMenu(menu);
        menuState = MenuState.MAIN;
    }

    private void changeMenu(GameObject showMenu)
    {
        menu.SetActive(false);
        perkMenu.SetActive(false);
        finishMenu.SetActive(false);
        autoplayMenu.SetActive(false);

        if (showMenu != null) showMenu.SetActive(true);
    }

    private void updateWins()
    {
        if (winsGrid != null && contenders.Count > 0)
        {
            // Filter so that there are only named contenders with wins in order of most wins
            List<Contender> winners = contenders
                .Where(contender => contender.wins > 0 && contender.contenderName != "") // && !contender.hideName
                .OrderByDescending(contender => contender.wins).ToList();

            // Hide text objects if not needed
            TextMeshProUGUI[] winTexts = winsGrid.GetComponentsInChildren<TextMeshProUGUI>(true);
            List<TextMeshProUGUI> allWinTexts = winTexts.ToList();
            Image[] icons = winsGrid.GetComponentsInChildren<Image>(true);

            if (winners.Count > allWinTexts.Count)
            {
                int diff = winners.Count - allWinTexts.Count;
                for (int i = 0; i < diff; i++)
                {
                    GameObject newText = Instantiate(winsTextPrefab);
                    newText.transform.SetParent(winsGrid.transform, false);
                    allWinTexts.Add(newText.GetComponent<TextMeshProUGUI>());
                }
            }

            for (int i = 0; i < allWinTexts.Count; i++)
            {
                allWinTexts[i].gameObject.SetActive(false);
                if (i < icons.Length) icons[i].gameObject.SetActive(false);
            }

            for (int i = 0; i < winners.Count; i++)
            {
                allWinTexts[i].gameObject.SetActive(true);
                if (i <= 2)
                {
                    icons[i].gameObject.SetActive(true);
                }
                allWinTexts[i].text = winners[i].contenderName + " (" + winners[i].wins + ")";
            }
        }
    }

    public void choosePerk(int index)
    {
        contenders[perksChosen].perk = availablePerks[index];
        randomisePerks();

        perksChosen++;
        if (perksChosen >= contenders.Count)
        {
            startFight();
        }
        EventSystem.current.GetComponent<EventSystem>().SetSelectedGameObject(null);
    }

    public void togglePerkMode()
    {
        perkMode = !perkMode;
    }

    public void toggleAutoMode()
    {
        autoMode = !autoMode;
    }

    public void stopAutoplay()
    {
        stoppedAuto = true;
        stopButton.SetActive(false);
    }

    public void toggleSpeed(bool reset = false)
    {
        playIcon.SetActive(false);
        speedIcon.SetActive(false);
        
        if (!reset && Time.timeScale == 1)
        {
            playIcon.SetActive(true);
            Time.timeScale = timescaleModifier;
        } 
        else
        {
            speedIcon.SetActive(true);
            Time.timeScale = 1;
        }
    }

    public void clickAutoplayOption(int index)
    {
        foreach (Toggle toggle in autoplayToggles)
        {
            toggle.SetIsOnWithoutNotify(false);
        }
        autoplayToggles[index].SetIsOnWithoutNotify(true);
    }

    private AutoplayOption getSelectedAutoplayOption()
    {
        AutoplayOption[] autoplayOptions = Enum.GetValues(typeof(AutoplayOption)).Cast<AutoplayOption>().ToArray();
        for (int i = 0; i < autoplayToggles.Length; i++)
        {
            Toggle toggle = autoplayToggles[i];
            if (toggle.isOn) return autoplayOptions[i];
        }
        return AutoplayOption.UNTIL_STOPPED;
    }

    public void updateNumberOfWinsInput(int change)
    {
        try
        {
            int current = int.Parse(numberOfWinsInput.text);
            numberOfWinsInput.text = (current + change).ToString();
        } 
        catch (FormatException)
        {
            numberOfWinsInput.text = "1";
        }
    }

    public void changeNumberOfWinsInput(string change)
    {
        try
        {
            int current = int.Parse(change);
            if (current < 1) throw new FormatException("Low");
            else if (current > 999) throw new FormatException("High");
        }
        catch (FormatException ex)
        {
            if (ex.Message == "Low") numberOfWinsInput.text = "1";
            else if (ex.Message == "High") numberOfWinsInput.text = "999";
        }
    }

    public void updateNumberOfGamesInput(int change)
    {
        try
        {
            int current = int.Parse(numberOfGamesInput.text);
            numberOfGamesInput.text = (current + change).ToString();
        }
        catch (FormatException)
        {
            numberOfGamesInput.text = "1";
        }
    }

    public void changeNumberOfGamesInput(string change)
    {
        try
        {
            int current = int.Parse(change);
            if (current < 1) throw new FormatException("Low");
            else if (current > 999) throw new FormatException("High");
        }
        catch (FormatException ex)
        {
            if (ex.Message == "Low") numberOfGamesInput.text = "1";
            else if (ex.Message == "High") numberOfGamesInput.text = "999";
        }
    }

}
