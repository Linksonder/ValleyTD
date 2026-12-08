using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using ValleyTD.Match;

public sealed partial class MatchSession
{
    private const string OnlineCompatibility="valleyVersion", OnlinePlayers="valleyPlayers";
    private ISession onlineSession;
    private bool onlineBusy,onlineMode,listingDirty,listingSaving;
    private Task onlineLeave=Task.CompletedTask;
    private string onlineName="Valley Battles",onlineCode="",onlineNotice="";
    private string onlineContinuation;
    private float nextOnlineQuery,nextListingSave;
    private ISessionInfo[] onlineGames=Array.Empty<ISessionInfo>();
    private Vector2 menuScroll;

    private async Task InitializeOnlineAsync()
    {
        if(string.IsNullOrWhiteSpace(Application.cloudProjectId))
            throw new InvalidOperationException("Online play needs a Unity Cloud project. Link this project in Project Settings > Services, then enable Authentication, Lobby and Relay in Unity Dashboard.");
        if(UnityServices.State!=ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();
        if(!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    public async Task HostOnlineAsync()
    {
        if(!Configure(true))return;
        onlineBusy=true;onlineMode=true;status="Creating online game…";
        try
        {
            await onlineLeave;
            await InitializeOnlineAsync();
            if(closing)return;
            ChooseSeed();
            state=new LobbyState{phase=SessionPhase.Lobby,matchId=Guid.NewGuid().ToString("N")};
            var options=new SessionOptions
            {
                Name=string.IsNullOrWhiteSpace(onlineName)?"Valley Battles":onlineName.Trim(),
                MaxPlayers=Capacity,IsPrivate=false,
                SessionProperties=new Dictionary<string,SessionProperty>
                {
                    [OnlineCompatibility]=new SessionProperty(BalanceSimulation.Hash(compatibilityToken),VisibilityPropertyOptions.Public,PropertyIndex.String1),
                    [OnlinePlayers]=new SessionProperty("1")
                }
            }.WithRelayNetwork();
            onlineSession=await MultiplayerService.Instance.CreateSessionAsync(options);
            if(closing||state.phase==SessionPhase.Ended){await LeaveOnlineAsync();return;}
            onlineSession.RemovedFromSession+=OnlineRemoved;
            onlineSession.SessionHostChanged+=OnlineHostChanged;
            Register();Broadcast();
            status="Online game published. Waiting for players.";
        }
        catch(Exception e){if(!closing)Failure("Could not host online: "+e.Message);}
        finally
        {
            onlineBusy=false;
            if(closing||state.phase==SessionPhase.Ended)await LeaveOnlineAsync();
        }
    }

    public async Task JoinOnlineAsync(string id,bool byCode=false)
    {
        if(string.IsNullOrWhiteSpace(id)){status="Enter a join code.";return;}
        if(!Configure(true))return;
        onlineBusy=true;onlineMode=true;status="Joining online game…";
        try
        {
            await onlineLeave;
            await InitializeOnlineAsync();
            if(closing)return;
            onlineSession=byCode
                ?await MultiplayerService.Instance.JoinSessionByCodeAsync(id.Trim().ToUpperInvariant())
                :await MultiplayerService.Instance.JoinSessionByIdAsync(id);
            if(closing||state.phase==SessionPhase.Ended){await LeaveOnlineAsync();return;}
            onlineSession.RemovedFromSession+=OnlineRemoved;
            onlineSession.SessionHostChanged+=OnlineHostChanged;
            Register();deadline=Time.unscaledTime+15;
        }
        catch(Exception e)
        {
            // Connection approval can report a useful reason before the SDK wraps
            // the failed handshake in a generic network-metadata exception.
            if(!closing&&state.phase!=SessionPhase.Ended)
                Failure(string.IsNullOrEmpty(network.DisconnectReason)?"Could not join online: "+e.Message:network.DisconnectReason);
        }
        finally
        {
            onlineBusy=false;
            if(closing||state.phase==SessionPhase.Ended)await LeaveOnlineAsync();
        }
    }

    public async Task RefreshOnlineGamesAsync(bool more=false)
    {
        if(onlineBusy||returnPending||closing||state.phase!=SessionPhase.Menu||Time.unscaledTime<nextOnlineQuery)return;
        onlineBusy=true;nextOnlineQuery=Time.unscaledTime+3;status="Finding online games…";
        try
        {
            await onlineLeave;
            await InitializeOnlineAsync();
            // Same compatibility fingerprint as connection approval; incompatible builds never appear.
            compatibilityToken=BuildCompatibilityToken();
            var options=new QuerySessionsOptions
            {
                Count=100,ContinuationToken=more?onlineContinuation:null,
                FilterOptions=new List<FilterOption>
                {
                    new FilterOption(FilterField.StringIndex1,BalanceSimulation.Hash(compatibilityToken),FilterOperation.Equal),
                    new FilterOption(FilterField.IsLocked,"false",FilterOperation.Equal),
                    new FilterOption(FilterField.AvailableSlots,"0",FilterOperation.Greater)
                }
            };
            var result=await MultiplayerService.Instance.QuerySessionsAsync(options);
            onlineContinuation=result.ContinuationToken;
            onlineGames=(more?onlineGames.Concat(result.Sessions):result.Sessions).Where(s=>!s.IsLocked&&s.AvailableSlots>0).GroupBy(s=>s.Id).Select(g=>g.First()).OrderBy(s=>s.Name).ToArray();
            status=onlineGames.Length==0?"No compatible public games found. Try hosting one!":"Select a game to join. Refresh to update the list.";
        }
        catch(Exception e){onlineGames=Array.Empty<ISessionInfo>();onlineContinuation=null;status="Could not find online games: "+e.Message;}
        finally{onlineBusy=false;}
    }

    private void OnlineRemoved()
    {
        if(!closing&&state.phase!=SessionPhase.Ended)Failure("The online game closed. The host must stay connected throughout the match.");
    }

    private void OnlineHostChanged(string hostId)=>OnlineRemoved();

    private Task LeaveOnlineAsync()
    {
        if(onlineSession==null)return onlineLeave;
        var leaving=onlineSession;onlineSession=null;
        leaving.RemovedFromSession-=OnlineRemoved;
        leaving.SessionHostChanged-=OnlineHostChanged;
        onlineLeave=LeaveOnlineSessionAsync(leaving);
        return onlineLeave;
    }

    private async Task LeaveOnlineSessionAsync(ISession leaving)
    {
        try
        {
            // Delete on host exit: no host migration of the authoritative match simulation.
            if(leaving.IsHost)await leaving.AsHost().DeleteAsync();
            else await leaving.LeaveAsync();
        }
        catch(Exception e){Debug.LogWarning("Online session cleanup: "+e.Message);}
        finally{onlineMode=false;onlineGames=Array.Empty<ISessionInfo>();onlineContinuation=null;}
    }

    private void RequestOnlineListingUpdate()
    {
        if(onlineSession==null||!onlineSession.IsHost)return;
        listingDirty=true;
        if(!listingSaving)_=SaveOnlineListingAsync();
    }

    private async Task SaveOnlineListingAsync()
    {
        listingSaving=true;
        var session=onlineSession;
        try
        {
            while(listingDirty&&session!=null&&session==onlineSession&&!closing)
            {
                // Coalesce readiness and membership updates; avoid Lobby's update rate limit.
                float delay=nextListingSave-Time.unscaledTime;
                if(delay>0)await Task.Delay(TimeSpan.FromSeconds(delay));
                if(session!=onlineSession||closing)break;
                listingDirty=false;nextListingSave=Time.unscaledTime+1.2f;
                var host=session.AsHost();
                host.IsLocked=state.phase!=SessionPhase.Lobby||PlayerCount+pending.Count>=Capacity;
                host.SetProperty(OnlinePlayers,new SessionProperty(PlayerCount.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                await host.SavePropertiesAsync();
                onlineNotice="";
            }
        }
        catch(Exception e){onlineNotice="Game list update failed. Players can still try your join code.";Debug.LogWarning("Online listing: "+e.Message);}
        finally{listingSaving=false;}
    }

    private void DrawOnlineMenu()
    {
        GUI.enabled=!onlineBusy&&!returnPending;
        MenuSection("HOST A GAME","Create a public game or share its join code with a friend.");
        GUILayout.Label("Game name",hintStyle);GUI.SetNextControlName("Online game name");onlineName=GUILayout.TextField(onlineName,40,fieldStyle);
        if(GUILayout.Button("Host online game",buttonStyle))_=HostOnlineAsync();
        GUI.enabled=!onlineBusy&&!returnPending;
        MenuSection("JOIN A FRIEND","Enter the join code shared by the host.");
        GUILayout.BeginHorizontal();GUI.SetNextControlName("Join code");onlineCode=GUILayout.TextField(onlineCode,12,fieldStyle);
        GUI.enabled=!onlineBusy&&!returnPending&&!string.IsNullOrWhiteSpace(onlineCode);
        if(GUILayout.Button("Join game",buttonStyle,GUILayout.Width(130)))_=JoinOnlineAsync(onlineCode.Trim(),true);
        GUILayout.EndHorizontal();
        MenuSection("PUBLIC GAMES");
        GUI.enabled=!onlineBusy&&!returnPending&&Time.unscaledTime>=nextOnlineQuery;
        if(GUILayout.Button("Refresh game list",buttonStyle))_=RefreshOnlineGamesAsync();
        GUI.enabled=!onlineBusy&&!returnPending;
        foreach(var game in onlineGames)
        {
            string players=game.Properties!=null&&game.Properties.TryGetValue(OnlinePlayers,out var count)?count.Value:(game.MaxPlayers-game.AvailableSlots).ToString();
            GUILayout.BeginHorizontal();GUILayout.BeginVertical();GUILayout.Label(game.Name,bodyStyle);GUILayout.Label(players+" / "+game.MaxPlayers+" players",hintStyle);GUILayout.EndVertical();
            if(GUILayout.Button("Join",buttonStyle,GUILayout.Width(80)))_=JoinOnlineAsync(game.Id);
            GUILayout.EndHorizontal();GUILayout.Space(5);
            GUI.enabled=!onlineBusy&&!returnPending;
        }
        if(!string.IsNullOrEmpty(onlineContinuation))
        {
            GUI.enabled=!onlineBusy&&!returnPending&&Time.unscaledTime>=nextOnlineQuery;
            if(GUILayout.Button("More online games",buttonStyle))_=RefreshOnlineGamesAsync(true);
        }
        GUI.enabled=!onlineBusy&&!returnPending;
    }

    private void DrawOnlineLobby()
    {
        if(!onlineMode)return;
        if(onlineSession!=null)
        {
            SelectableMenuText("Online: "+onlineSession.Name+" · Join code: "+onlineSession.Code,bodyStyle);
            if(GUILayout.Button("Copy join code",buttonStyle))GUIUtility.systemCopyBuffer=onlineSession.Code;
        }
        SelectableMenuText("The host must stay connected. Leaving as host ends the match.",bodyStyle);
        if(!string.IsNullOrEmpty(onlineNotice))SelectableMenuText(onlineNotice,bodyStyle);
    }
}
