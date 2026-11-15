#pragma once

#include "CoreMinimal.h"
#include "Dom/JsonObject.h"

class FSocket;

// Client side of the Editor Controls bridge (docs/bridge-protocol.md): connects to the Logi plugin on 127.0.0.1 using
// the port and token from its endpoint file, then exchanges one JSON object per line. Everything runs on the game
// thread: the socket is non-blocking and polled from the module's ticker.
class FBridgeConnection
{
public:
	~FBridgeConnection();

	// Connects when needed (at most every 2 s), reads pending lines and hands each parsed message to OnMessage.
	// Returns true when a new connection was made (the caller then sends its full state).
	bool Poll(TFunctionRef<void(const TSharedRef<FJsonObject>&)> OnMessage);

	bool IsConnected() const { return Socket != nullptr; }

	void Send(const TSharedRef<FJsonObject>& Message);

	void Close();

private:
	bool TryConnect();
	void FlushOutgoing();

	FSocket* Socket = nullptr;
	double NextAttemptTime = 0;
	TArray<uint8> Incoming;
	TArray<uint8> Outgoing;
};
