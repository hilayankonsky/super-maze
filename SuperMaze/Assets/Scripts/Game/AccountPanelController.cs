using System;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Username and password account for the signed-in player (L06, slide 18).
// Passwords are only read from the input field and passed to Authentication; never saved or logged.
public class AccountPanelController : MonoBehaviour
{
    const string RulesMessage =
        "Username: 3-20 letters, digits or . - @ _\nPassword: 8-30, with upper, lower, digit and symbol";
    private bool wasWaitingForProgress = false;

    [SerializeField] Button openButton;
    [SerializeField] GameObject panelRoot;
    [SerializeField] Button closeButton;
    [SerializeField] TMP_InputField usernameField;
    [SerializeField] TMP_InputField passwordField;
    [SerializeField] Button saveProgressButton;
    [SerializeField] Button haveAccountButton;
    [SerializeField] TMP_Text statusText;


    void Awake()
    {
        openButton.onClick.AddListener(Open);
        closeButton.onClick.AddListener(Close);
        saveProgressButton.onClick.AddListener(SaveMyProgress);
        haveAccountButton.onClick.AddListener(SignInToAccount);
        panelRoot.SetActive(false);
    }

    void Update()
    {
        if (Services.CloudSave == null ||
            Services.CloudSave.IsAccountSwitching)
            return;

        bool waitingForProgress =
            Services.CloudSave.HasAccountMismatch;

        if (waitingForProgress == wasWaitingForProgress)
            return;

        wasWaitingForProgress = waitingForProgress;

        SetBusy(false);

        if (waitingForProgress)
        {
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();

            statusText.text =
                "Waiting for your progress to load. Please check your connection.";
        }
        else
        {
            statusText.text = "Progress loaded successfully!";
            SceneManager.LoadScene("Home");
        }
    }

    void OnDestroy()
    {
        if (openButton != null)
        {
            openButton.onClick.RemoveListener(Open);
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(Close);
        }

        if (saveProgressButton != null)
        {
            saveProgressButton.onClick.RemoveListener(SaveMyProgress);
        }

        if (haveAccountButton != null)
        {
            haveAccountButton.onClick.RemoveListener(SignInToAccount);
        }
    }

    void Open()
    {
        passwordField.text = string.Empty;
        statusText.text = RulesMessage;
        SetBusy(false);
        panelRoot.SetActive(true);
        panelRoot.transform.SetAsLastSibling();
    }

    void Close()
    {
        if (Services.CloudSave != null &&
            Services.CloudSave.HasAccountMismatch)
        {
            statusText.text =
                "Waiting for your progress to load. Please check your connection.";

            return;
        }

        passwordField.text = string.Empty;
        panelRoot.SetActive(false);
    }

    // Slide 18, phone 1: "Save my progress" adds a username + password to the same anonymous player.
    async void SaveMyProgress()
    {
        if (!ServicesReady() || !AuthenticationService.Instance.IsSignedIn)
        {
            statusText.text = "You are not signed in. Restart the game online, or use \"Login\".";
            return;
        }

        SetBusy(true);

        try
        {
            await AuthenticationService.Instance.AddUsernamePasswordAsync(usernameField.text, passwordField.text);

            if (this == null)
            {
                return;
            }

            statusText.text = $"Progress saved. Sign in as {usernameField.text} on any phone.";
            passwordField.text = string.Empty;
        }
        catch (RequestFailedException e)
        {
            ShowError(e, "Could not save your progress. Please try again.");
        }
        catch (Exception e)
        {
            ShowError(e, "Could not save your progress. Please try again.");
        }
        finally
        {
            if (this != null)
            {
                SetBusy(false);
            }
        }
    }

    // Slide 18, phone 2: "Login". The game already signed in anonymously,
    // so sign out of that new player first, then sign in.
    async void SignInToAccount()
    {
        if (!ServicesReady())
        {
            statusText.text = "No connection. Restart the game online and try again.";
            return;
        }

        var cloudSave = Services.CloudSave;

        if (cloudSave == null)
        {
            statusText.text = "Save service is unavailable.";
            return;
        }

        if (!cloudSave.TryBeginAccountSwitch())
        {
            statusText.text = "Sync in progress. Please try again.";
            return;
        }

        SetBusy(true);

        try
        {
            bool readyToSwitch = await cloudSave.PrepareAccountSwitchAsync();

            if (!readyToSwitch)
            {
                if (this != null)
                {
                    statusText.text =
                        "Could not sync your progress. Please try again.";
                }

                return;
            }

            if (this == null)
                return;

            if (AuthenticationService.Instance.IsSignedIn)
            {
                AuthenticationService.Instance.SignOut();
            }

            await AuthenticationService.Instance.SignInWithUsernamePasswordAsync(usernameField.text, passwordField.text);

            // Slide 18: Load the signed-in player's progress from Cloud Save.
            bool progressLoaded = await cloudSave.LoadAccountProgressAsync();

            if (this == null)
                return;

            if (!progressLoaded)
            {
                statusText.text =
                    "Signed in, but progress could not be loaded.";

                passwordField.text = string.Empty;
                return;
            }

            statusText.text = "Signed in. Welcome back!";
            passwordField.text = string.Empty;
            SceneManager.LoadScene("Home");
        }
        catch (RequestFailedException e)
        {
            ShowError(e, "Sign-in failed. Check your username and password.");
        }
        catch (Exception e)
        {
            ShowError(e, "Sign-in failed. Check your username and password.");
        }
        finally
        {
            cloudSave.EndAccountSwitch();

            if (this != null)
            {
                SetBusy(false);
            }
        }
    }

    void ShowError(RequestFailedException e, string fallback)
    {
        Debug.LogWarning($"Account: request failed with code {e.ErrorCode}");

        if (this == null)
        {
            return;
        }

        if (e.ErrorCode == CommonErrorCodes.TransportError
            || e.ErrorCode == CommonErrorCodes.Timeout
            || e.ErrorCode == CommonErrorCodes.ServiceUnavailable)
        {
            statusText.text = "No connection. Check the network and try again.";
        }
        else if (e.ErrorCode == AuthenticationErrorCodes.InvalidParameters)
        {
            statusText.text = "Check your username and password.\n" + RulesMessage;
        }
        else if (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
        {
            statusText.text = "This username is already taken. Try another one.";
        }
        else if (e.ErrorCode == AuthenticationErrorCodes.AccountLinkLimitExceeded)
        {
            statusText.text = "This player already has a username. Use \"Login\" to sign in.";
        }
        else
        {
            statusText.text = fallback;
        }
    }

    void ShowError(Exception e, string fallback)
    {
        Debug.LogWarning($"Account: {e.GetType().Name}");

        if (this != null)
        {
            statusText.text = fallback;
        }
    }

    void SetBusy(bool busy)
    {
        bool waitingForProgress =
            Services.CloudSave != null &&
            Services.CloudSave.HasAccountMismatch;

        bool canInteract = !busy && !waitingForProgress;

        usernameField.interactable = canInteract;
        passwordField.interactable = canInteract;
        saveProgressButton.interactable = canInteract;
        haveAccountButton.interactable = canInteract;
        closeButton.interactable = canInteract;
        openButton.interactable = canInteract;
    }

    static bool ServicesReady()
    {
        return UnityServices.State == ServicesInitializationState.Initialized;
    }
}
