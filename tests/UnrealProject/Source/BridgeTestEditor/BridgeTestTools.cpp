#include "BridgeTestTools.h"

#include "Editor.h"
#include "Engine/StaticMesh.h"
#include "Engine/StaticMeshActor.h"
#include "Components/StaticMeshComponent.h"
#include "Modules/ModuleManager.h"

IMPLEMENT_MODULE(FDefaultModuleImpl, BridgeTestEditor)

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
