using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Title : MonoBehaviour
{
    [SerializeField] private TMP_InputField inputText;
    public ConnectionState connectionState = ConnectionState.NotConnected;

    public void Start()
    {
        AIManager.ConnectionTestResult += ResponseReaction;
    }

    void OnDestroy()
    {
        AIManager.ConnectionTestResult -= ResponseReaction;
    }

    public void ResponseReaction(bool success)
    {
        if (success)
        {
            connectionState = ConnectionState.Connected;
            SceneManager.LoadScene("Game");
        }
        else
        {
            connectionState = ConnectionState.WrongCode;
        }
    }

    public void RequestStart()
    {
        if (connectionState == ConnectionState.Connected) 
        {
            SceneManager.LoadScene("Game");
            return;
        }
        if (inputText.text.Length == 0) return;
        if (connectionState == ConnectionState.AwaitingResponse) return;
        ChatGPTConnector.SetApiKey(inputText.text);
        AIManager.TestConnection();
        connectionState = ConnectionState.AwaitingResponse;
    }

    public enum ConnectionState
    {
        NotConnected,
        AwaitingResponse,
        WrongCode,
        Connected
    }
}