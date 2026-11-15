#include "EditorBridge.h"
#include "Misc/CoreDelegates.h"
#include "Modules/ModuleManager.h"

// Starts the bridge once the editor is up and stops it before shutdown.
class FEditorControlsBridgeModule : public IModuleInterface
{
public:
	virtual void StartupModule() override
	{
		if (IsRunningCommandlet() || !GIsEditor)
		{
			return;
		}

		Bridge = MakeUnique<FEditorBridge>();
	}

	virtual void ShutdownModule() override
	{
		Bridge.Reset();
	}

private:
	TUniquePtr<FEditorBridge> Bridge;
};

IMPLEMENT_MODULE(FEditorControlsBridgeModule, EditorControlsBridge)
