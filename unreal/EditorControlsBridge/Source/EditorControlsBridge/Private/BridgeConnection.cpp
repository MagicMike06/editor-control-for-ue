#include "BridgeConnection.h"

#include "EditorControlsBridgeLog.h"
#include "HAL/PlatformProcess.h"
#include "Interfaces/IPluginManager.h"
#include "Misc/App.h"
#include "Misc/EngineVersion.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Policies/CondensedJsonPrintPolicy.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "Serialization/JsonWriter.h"
#include "Sockets.h"
#include "SocketSubsystem.h"

namespace
{
	constexpr int32 Protocol = 1;
	constexpr double RetrySeconds = 2.0;
	constexpr int32 MaxLineBytes = 1 << 20;

	struct FEndpoint
	{
		int32 Port = 0;
		FString Token;
	};

	// <LocalAppData>/UnrealEditorControls/bridge.json, written by the Logi plugin at every start.
	bool ReadEndpoint(FEndpoint& Out)
	{
		const FString Path = FPaths::Combine(FPlatformProcess::UserSettingsDir(), TEXT("UnrealEditorControls"), TEXT("bridge.json"));
		FString Text;
		if (!FFileHelper::LoadFileToString(Text, *Path))
		{
			return false;
		}

		TSharedPtr<FJsonObject> Json;
		if (!FJsonSerializer::Deserialize(TJsonReaderFactory<>::Create(Text), Json) || !Json.IsValid())
		{
			return false;
		}

		int32 FileProtocol = 0;
		Json->TryGetNumberField(TEXT("protocol"), FileProtocol);
		Json->TryGetNumberField(TEXT("port"), Out.Port);
		Json->TryGetStringField(TEXT("token"), Out.Token);
		return FileProtocol == Protocol && Out.Port > 0 && !Out.Token.IsEmpty();
	}

	FString PluginVersion()
	{
		const TSharedPtr<IPlugin> Plugin = IPluginManager::Get().FindPlugin(TEXT("EditorControlsBridge"));
		return Plugin.IsValid() ? Plugin->GetDescriptor().VersionName : TEXT("");
	}
}

FBridgeConnection::~FBridgeConnection()
{
	Close();
}

void FBridgeConnection::Close()
{
	if (Socket)
	{
		Socket->Close();
		ISocketSubsystem::Get(PLATFORM_SOCKETSUBSYSTEM)->DestroySocket(Socket);
		Socket = nullptr;
		UE_LOG(LogEditorControlsBridge, Log, TEXT("Disconnected from Logi Options+"));
	}

	Incoming.Reset();
	Outgoing.Reset();
}

bool FBridgeConnection::TryConnect()
{
	FEndpoint Endpoint;
	if (!ReadEndpoint(Endpoint))
	{
		return false;
	}

	ISocketSubsystem* Sockets = ISocketSubsystem::Get(PLATFORM_SOCKETSUBSYSTEM);
	FSocket* NewSocket = Sockets->CreateSocket(NAME_Stream, TEXT("EditorControlsBridge"), false);
	if (!NewSocket)
	{
		return false;
	}

	const TSharedRef<FInternetAddr> Address = Sockets->CreateInternetAddr();
	Address->SetIp(0x7F000001); // 127.0.0.1 only
	Address->SetPort(Endpoint.Port);

	// Loopback connects (or is refused) at once, so the blocking connect does not stall the editor.
	if (!NewSocket->Connect(*Address))
	{
		Sockets->DestroySocket(NewSocket);
		return false;
	}

	NewSocket->SetNonBlocking(true);
	NewSocket->SetNoDelay(true);
	Socket = NewSocket;

	const TSharedRef<FJsonObject> Hello = MakeShared<FJsonObject>();
	Hello->SetStringField(TEXT("type"), TEXT("hello"));
	Hello->SetNumberField(TEXT("protocol"), Protocol);
	Hello->SetStringField(TEXT("token"), Endpoint.Token);
	Hello->SetNumberField(TEXT("pid"), FPlatformProcess::GetCurrentProcessId());
	Hello->SetStringField(TEXT("project"), FApp::GetProjectName());
	Hello->SetStringField(TEXT("projectDir"), FPaths::ConvertRelativePathToFull(FPaths::ProjectDir()));
	Hello->SetStringField(TEXT("engine"), FEngineVersion::Current().ToString(EVersionComponent::Patch));
	Hello->SetStringField(TEXT("plugin"), PluginVersion());
	Send(Hello);

	UE_LOG(LogEditorControlsBridge, Log, TEXT("Connected to Logi Options+ on port %d"), Endpoint.Port);
	return true;
}

bool FBridgeConnection::Poll(TFunctionRef<void(const TSharedRef<FJsonObject>&)> OnMessage)
{
	if (!Socket)
	{
		const double Now = FPlatformTime::Seconds();
		if (Now < NextAttemptTime)
		{
			return false;
		}

		NextAttemptTime = Now + RetrySeconds;
		return TryConnect();
	}

	if (Socket->GetConnectionState() != SCS_Connected)
	{
		Close();
		return false;
	}

	// Non-blocking Recv: true with 0 bytes when nothing is waiting; false when the server closed the connection (a
	// graceful close shows up only here, not in HasPendingData or GetConnectionState).
	while (Socket)
	{
		uint8 Buffer[4096];
		int32 Read = 0;
		if (!Socket->Recv(Buffer, sizeof(Buffer), Read))
		{
			Close();
			return false;
		}

		if (Read <= 0)
		{
			break;
		}

		Incoming.Append(Buffer, Read);
	}

	int32 Start = 0;
	for (int32 i = 0; i < Incoming.Num(); ++i)
	{
		if (Incoming[i] != '\n')
		{
			continue;
		}

		const FUTF8ToTCHAR Line(reinterpret_cast<const ANSICHAR*>(Incoming.GetData() + Start), i - Start);
		Start = i + 1;

		TSharedPtr<FJsonObject> Message;
		if (FJsonSerializer::Deserialize(TJsonReaderFactory<>::Create(FString(Line.Length(), Line.Get())), Message) && Message.IsValid())
		{
			OnMessage(Message.ToSharedRef());
		}
	}

	if (Start > 0)
	{
		Incoming.RemoveAt(0, Start);
	}

	if (Incoming.Num() > MaxLineBytes)
	{
		UE_LOG(LogEditorControlsBridge, Warning, TEXT("Dropping an oversized message from Logi Options+"));
		Incoming.Reset();
	}

	FlushOutgoing();
	return false;
}

void FBridgeConnection::Send(const TSharedRef<FJsonObject>& Message)
{
	if (!Socket)
	{
		return;
	}

	FString Text;
	const TSharedRef<TJsonWriter<TCHAR, TCondensedJsonPrintPolicy<TCHAR>>> Writer = TJsonWriterFactory<TCHAR, TCondensedJsonPrintPolicy<TCHAR>>::Create(&Text);
	FJsonSerializer::Serialize(Message, Writer);
	Text.AppendChar(TEXT('\n'));

	const FTCHARToUTF8 Utf8(*Text);
	Outgoing.Append(reinterpret_cast<const uint8*>(Utf8.Get()), Utf8.Length());
	FlushOutgoing();
}

void FBridgeConnection::FlushOutgoing()
{
	while (Socket && Outgoing.Num() > 0)
	{
		int32 Sent = 0;
		if (!Socket->Send(Outgoing.GetData(), Outgoing.Num(), Sent))
		{
			if (ISocketSubsystem::Get(PLATFORM_SOCKETSUBSYSTEM)->GetLastErrorCode() == SE_EWOULDBLOCK)
			{
				return; // try again next tick
			}

			Close();
			return;
		}

		if (Sent <= 0)
		{
			return;
		}

		Outgoing.RemoveAt(0, Sent);
	}
}
