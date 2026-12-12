using Cysharp.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

public static class AuthenticationHandler 
{
    public static ClientAuthenticationState State
    {
        get;
        private set;
    } = ClientAuthenticationState.NotAuthenticated;

    public static async UniTask<ClientAuthenticationState> DoAuth(int MaxTries = 5)
    {
        if (AuthenticationService.Instance.IsSignedIn && AuthenticationService.Instance.IsAuthorized)
        {
            State = ClientAuthenticationState.Authenticated;
            return State;
        }

        if (State == ClientAuthenticationState.Authenticating)
        {
            await Authenticating();
            return State;
        }

        State = ClientAuthenticationState.NotAuthenticated;
        await SignAnonymouslyAsync(MaxTries);

        return State;
    }

    private static async UniTask<ClientAuthenticationState> Authenticating()
    {
        while (State == ClientAuthenticationState.Authenticating
            || State == ClientAuthenticationState.NotAuthenticated)
        {
            await UniTask.Delay(200);
        }

        return State;
    }

    private static async UniTask SignAnonymouslyAsync(int maxTries)
    {
        State = ClientAuthenticationState.Authenticating;

        int attemptCount = Mathf.Max(1, maxTries);
        for (int attempt = 1; attempt <= attemptCount; attempt++)
        {
            try
            {
                if (AuthenticationService.Instance.IsSignedIn && !AuthenticationService.Instance.IsAuthorized)
                    AuthenticationService.Instance.SignOut();

                await AuthenticationService.Instance.SignInAnonymouslyAsync();

                if (AuthenticationService.Instance.IsSignedIn && AuthenticationService.Instance.IsAuthorized)
                {
                    State = ClientAuthenticationState.Authenticated;
                    return;
                }
            }
            catch (AuthenticationException authenticationException)
            {
                Debug.LogError(authenticationException);
            }
            catch (RequestFailedException requestFailedException)
            {
                Debug.LogError(requestFailedException);
            }

            if (attempt < attemptCount)
            {
                Debug.LogWarning($"Anonymous sign-in attempt {attempt} of {attemptCount} failed; retrying.");
                await UniTask.Delay(1000);
            }
        }

        State = ClientAuthenticationState.Timeout;
        Debug.LogError($"Anonymous sign-in failed after {attemptCount} attempt(s).");
    }
}
