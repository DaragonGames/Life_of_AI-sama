using System.Collections.Generic;
using UnityEngine;
using System.Collections;
using System.Text.RegularExpressions;

public class DialogueManager : MonoBehaviour
{
    private CharacterData characterData;
    private PromptGenerator promptGenerator;

    // State Variables 
    private bool smallTalkMode = true;
    public string unprocessedInput = "";
    List<ExpectedAnswer> options;
    string currentDialoguePartID = "";

    void Start()
    {
        GameManager.instance.InitiatingConversation += LoadCharacterData;
        promptGenerator = new PromptGenerator();
        AIManager.AIInternalResponse += ProcessResponseCheckResult;
    }

    void OnDestroy()
    {
        GameManager.instance.InitiatingConversation -= LoadCharacterData;
        AIManager.AIInternalResponse -= ProcessResponseCheckResult;
    }

    private void LoadCharacterData(string characterName)
    {
        string json = Resources.Load<TextAsset>(characterName).text;
        characterData = JsonUtility.FromJson<CharacterData>(json);
        characterData.dialougeParts = new Dictionary<string, DialogueNode>();
        foreach (DialogueNode part in characterData.dialougePartsSource)
        {
            characterData.dialougeParts.Add(part.id, part);
        }
        StartCoroutine(StartConversation());
    }

    public void HandleUserInput(string input)
    {      
        unprocessedInput = RemoveSpecialCharacters(input);
        Debug.Log("User Input: " + unprocessedInput);

        if (CheckConversationLength() && smallTalkMode)
        {
            EndConversation();
            return;
        }
        CheckForExpectedResponse(input);
    }

    public static string RemoveSpecialCharacters(string str)
    {
        return Regex.Replace(str, "[^a-zA-Z0-9.!?,+'=()&*:$€%#<>öäü@_;-]+", " ", RegexOptions.Compiled);
    }
    
    private void CheckForExpectedResponse(string input)
    {
        List<string> allPossibleAnswers = new List<string>();
        options = new List<ExpectedAnswer>();

        // Add default answers to List
        DialogueNode temp = characterData.dialougeParts["default"];
        foreach (ExpectedAnswer node in temp.allOptions)
        {
            if (node.conditionsRequired != null)
            {
                if (GameManager.instance.progression.CheckCondtions(node.conditionsRequired))
                {
                    continue;
                }
            }
            options.Add(node);
            foreach (string answer in node.possibleAnswer)
            {

                allPossibleAnswers.Add(answer);
            }            
        }

        // Add possible answers from Last Message to List
        if (currentDialoguePartID != "")
        {
            temp = characterData.dialougeParts[currentDialoguePartID];
            foreach (ExpectedAnswer node in temp.allOptions)
            {
                options.Add(node);
                foreach (string answer in node.possibleAnswer)
                {
                    allPossibleAnswers.Add(answer);
                }  
            }
        }

        string[] prompt = promptGenerator.checkingPrompt(input, allPossibleAnswers.ToArray());
        AIManager.TextRequest(prompt, true);
    }    
    
    public void ProcessResponseCheckResult(string s)
    {
        int id;
        try
        {
            id = int.Parse(s);
        }
        catch
        { 
            id = -1;
        }

        if (id > -1)
        {
            // Give pre written Answer
            GeneratePrewrittenResponse(id);  
        }
        else
        {
            if (!smallTalkMode && CheckConversationLength())
            {
                EndConversation();
            }
            else
            {
                GenerateSmallTalkResponse(unprocessedInput);
            }
            SetState("");
        }
    }

    private void SetState(string id)
    {
        currentDialoguePartID = id;
        smallTalkMode = id=="";
        unprocessedInput = "";
        options = null;
    }

    private void GenerateSmallTalkResponse(string input)
    {
        string[] prompt = promptGenerator.defaultChatPrompt(input, characterData);
        AIManager.TextRequest(prompt, false);
    }

    private void GeneratePrewrittenResponse(int id)
    {
        // Find the selected option
        int count = 0;
        ExpectedAnswer selected = options[0];
        foreach (ExpectedAnswer option in options)
        {
            count += option.possibleAnswer.Length;
            if (id < count)
            {
                selected = option;
                break;
            }
        }
        // Process the selected Answer
        string next = selected.leadsToID;
        string npcText = selected.npcResponse[Random.Range(0, selected.npcResponse.Length)];
        InternalDialogueResponse?.Invoke(npcText);
        SetState(next);
        // Check for unlocks
        if (selected.conditionsUnlocked != null)
        {
            foreach (string unlock in selected.conditionsUnlocked)
            {
                GameManager.instance.progression.UnlockSomething(unlock);
            }
        }
    }

    public static event System.Action<string> InternalDialogueResponse;
    public static event System.Action EndConversationEvent;

    private bool CheckConversationLength()
    {
        return promptGenerator.GetInteractionCount() > 9;
    }

    public IEnumerator StartConversation()
    {
        yield return new WaitForSeconds(0.2f);
        if (GameManager.instance.progression.charactersMeetCounter[characterData.name] == 2)
        {
            ExpectedAnswer answer = characterData.dialougeParts["hint"].allOptions[0];
            InternalDialogueResponse?.Invoke(answer.npcResponse[Random.Range(0, answer.npcResponse.Length)]);
            yield break; 
        }
        string[] prompt = promptGenerator.firstMessage(characterData);
        AIManager.TextRequest(prompt, false);
    }

    private void EndConversation()
    {
        ExpectedAnswer answer = characterData.dialougeParts["goodbye"].allOptions[0];
        InternalDialogueResponse?.Invoke(answer.npcResponse[Random.Range(0, answer.npcResponse.Length)]);
        SetState("");
        EndConversationEvent?.Invoke();
    }

}