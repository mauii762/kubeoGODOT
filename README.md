# sandbox-client
Makes use of Godot 4.5 Stable written entirely with C#.


## License
This project is licensed under the **Educational Use License**.  
You may view and learn from the source code, but **commercial use, redistribution, or modified re-releases are not permitted**.

### The working
The client's launch scene is at `res://Assets/Scenes/Launch.tscn`. Attached with that scenes root is `Launch.cs`. Which will check for the given arguments and if none match then quits the client. The must need argument could be from: `game-server`, `workshop` and `client`. Remember: The launcher converts say:
```
sandbox_client://authorizationToken
```
to 
```
sandbox_client.exe --client --auth=authorizationToken
```

#### Client
This section explains the working of the client if the `client` argument was passed. The scene is switched to `res://Assets/Scenes/GameClient.tscn` where it checks if it was also passed with `playtest` arugment and if it is passed then it switches to localhost for the IP Address of the game-server and finds the game-server at the port `3214`. If it recieved the `auth` argument: it will try to connect to the matchmaker. Remember: the matchmaker manager on the client-side makes use of raw ENet which is lower level as compared to godots high-level enet solution. Where the client when connected with the matchmaker, sends the authorization token and waits for the matchmaker to make or redirect to a game-server for that specific authorization game. When the client gets the game-server details by the matchmaker: it will disconnect from the matchmaker and connect with the game-server and ta-da!

#### Server
W.I.P

#### Workshop
W.I.P