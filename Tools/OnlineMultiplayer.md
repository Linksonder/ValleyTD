# Online multiplayer

The Multiplayer scene now offers **Host online game**, **Find / refresh online games**, and **Join code**, alongside LAN and practice. The player hosting the game runs the simulation; Unity Lobby advertises the game and Unity Relay carries internet traffic. No custom server or port forwarding is required.

## One-time Unity setup

1. In Unity, open **Edit > Project Settings > Services** and link this project to your Unity Cloud project. This checkout has no cloud project ID configured yet.
2. In that project's Unity Dashboard, enable **Authentication** (anonymous sign-in), **Lobby**, and **Relay**, completing any required service setup. Use the same project and environment for everyone's builds. Service usage is subject to Unity's quotas and billing.
3. Let Unity resolve `com.unity.services.multiplayer` **1.2.1** and compile. This SDK version supports the project's Unity 6000.0 editor and existing Netcode for GameObjects 2.7.0. No credentials or API secrets belong in the game.
4. Create a Windows player using the existing **Tools > Tower Defense > Multiplayer > Build Test Player** menu. Distribute the entire output folder, not just the exe. GitHub distribution is managed separately.

## Manual internet check

Use the same build on two PCs on different internet connections. On the first, choose **Host online game**. On the second, choose **Find / refresh online games** and join the named game. Both players choose Ready, then the host starts the match. Check that both players can play and that leaving as host ends the client's match. You can also join using the displayed session code.

The browser lists compatible public games with open slots, with a More button for additional pages. It refreshes on request. Compatibility uses the same map/catalog/wave/tower fingerprint as LAN connection approval. Once a match starts or fills up (including bots), the host locks its listing. A game that fills or closes after a browser refresh can reject a join; refresh and choose another game.

Leaving as host deletes the session; clients leave their membership. A crashed host's listing may take time to expire. Host migration and reconnecting to a running match are not implemented. Client disconnects during a match retain the existing bot replacement behavior. LAN and practice work without Unity cloud sign-in.
