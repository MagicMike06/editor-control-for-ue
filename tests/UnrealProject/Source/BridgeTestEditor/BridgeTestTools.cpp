#include "BridgeTestTools.h"

#include "CineCameraActor.h"
#include "Editor.h"
#include "EditorModeManager.h"
#include "EditorModes.h"
#include "Engine/PointLight.h"
#include "LevelSequence.h"
#include "MovieScene.h"
#include "Subsystems/AssetEditorSubsystem.h"
#include "Engine/StaticMesh.h"
#include "Engine/StaticMeshActor.h"
#include "Components/StaticMeshComponent.h"
#include "Modules/ModuleManager.h"

IMPLEMENT_MODULE(FDefaultModuleImpl, BridgeTestEditor)

namespace
{
	template <typename T>
	T* SpawnSelected(const FVector& Location)
	{
		UWorld* World = GEditor ? GEditor->GetEditorWorldContext().World() : nullptr;
		T* Actor = World ? World->SpawnActor<T>(Location, FRotator::ZeroRotator) : nullptr;
		if (Actor)
		{
			GEditor->SelectNone(false, true);
			GEditor->SelectActor(Actor, true, true);
		}

		return Actor;
	}
}

void UBridgeTestTools::SpawnLight()
{
	SpawnSelected<APointLight>(FVector(0, 0, 200));
}

void UBridgeTestTools::SpawnCineCamera()
{
	SpawnSelected<ACineCameraActor>(FVector(-500, 0, 200));
}

void UBridgeTestTools::OpenTestSequence()
{
	ULevelSequence* Sequence = NewObject<ULevelSequence>(GetTransientPackage(), NAME_None, RF_Transactional);
	Sequence->Initialize();
	UMovieScene* MovieScene = Sequence->GetMovieScene();
	const FFrameRate Rate = MovieScene->GetTickResolution();
	MovieScene->SetPlaybackRange(FFrameNumber(0), (Rate.AsFrameTime(5.0)).FrameNumber.Value);
	GEditor->GetEditorSubsystem<UAssetEditorSubsystem>()->OpenEditorForAsset(Sequence);
}

void UBridgeTestTools::LandscapeMode()
{
	GLevelEditorModeTools().ActivateMode(FBuiltinEditorModes::EM_Landscape);
}

void UBridgeTestTools::SayHello()
{
	UE_LOG(LogTemp, Display, TEXT("BridgeTestTools: hello from a project tool"));
}

// Spawns a cube at the origin and selects it (undoable: the bridge wraps every tool in a transaction).
void UBridgeTestTools::SpawnCube()
{
	UWorld* World = GEditor ? GEditor->GetEditorWorldContext().World() : nullptr;
	UStaticMesh* Cube = LoadObject<UStaticMesh>(nullptr, TEXT("/Engine/BasicShapes/Cube.Cube"));
	if (!World || !Cube)
	{
		return;
	}

	AStaticMeshActor* Actor = World->SpawnActor<AStaticMeshActor>(FVector::ZeroVector, FRotator::ZeroRotator);
	Actor->Modify();
	Actor->GetStaticMeshComponent()->SetStaticMesh(Cube);
	GEditor->SelectNone(false, true);
	GEditor->SelectActor(Actor, true, true);
	UE_LOG(LogTemp, Display, TEXT("BridgeTestTools: spawned %s"), *Actor->GetName());
}
