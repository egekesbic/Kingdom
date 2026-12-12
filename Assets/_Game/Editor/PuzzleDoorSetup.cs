using System;
using System.Linq;
using System.Reflection;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public static class PuzzleDoorSetup
{
    const string Hall = "01_EntranceHall/Doors/Open Double Door X0 Z12";
    const string Mirror = "03_MirrorRoom/Doors/Open Double Door X";

    [MenuItem("Tools/Mansion/Bind Puzzle Doors")]
    public static void Install()
    {
        var scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.name != "GameScene" || scene.isDirty)
            throw new InvalidOperationException("Open a saved GameScene in Edit Mode.");
        var roots = scene.GetRootGameObjects();
        var paradox = roots.SelectMany(r=>r.GetComponentsInChildren<ParadoxController>(true)).Single();
        var reflection = roots.SelectMany(r=>r.GetComponentsInChildren<ReflectionPuzzleController>(true)).Single();
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        try
        {
            var evt=(UnityEvent)typeof(ParadoxController).GetField("onPuzzleCompleted",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(paradox);
            Bind(Hall,InteractionAccess.Everyone,paradox,evt);
            BindReflection(reflection);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("GameScene save failed");
            Undo.CollapseUndoOperations(group);
        }
        catch
        {
            Undo.RevertAllDownToGroup(group);
            throw;
        }
    }

    public static void BindReflection(ReflectionPuzzleController puzzle)
    {
        Bind(Mirror+"-2.5 Z36",InteractionAccess.LightOnly,puzzle,puzzle.onPuzzleCompleted);
        Bind(Mirror+"2.5 Z36",InteractionAccess.DarkOnly,puzzle,puzzle.onPuzzleCompleted);
    }

    static void Bind(string path,InteractionAccess access,NetworkBehaviour puzzle,UnityEvent evt)
    {
        var root=puzzle.gameObject.scene.GetRootGameObjects().Single(r=>r.name=="Mansion_Generated").transform.Find(path);
        if(!root || root.GetComponentInChildren<DoorInteractable>(true)) throw new InvalidOperationException(path);
        var left=root.Find("Left Hinge");
        var right=root.Find("Right Hinge");
        if(!left || !right) throw new InvalidOperationException("Missing hinge on "+path);
        var door=root.GetComponent<RoleRestrictedDoor>();
        if(!door) door=Undo.AddComponent<RoleRestrictedDoor>(root.gameObject);
        Undo.RecordObjects(new UnityEngine.Object[]{door,left,right,puzzle},"Bind puzzle exit");
        door.doorTransform=left;
        door.secondLeaf=right;
        door.requiredRole=access;
        door.requiredPuzzleCompletion=puzzle;
        door.startLocked=true;
        door.doorAnimator=root.GetComponent<Animator>();
        left.localRotation=right.localRotation=Quaternion.Euler(door.closedRotation);
        if(!door.blockingCollider) door.blockingCollider=Undo.AddComponent<BoxCollider>(root.gameObject);
        var box=door.blockingCollider;
        Undo.RecordObject(box,"Block passage");
        box.center=new Vector3(0,1.5f,0);
        box.size=new Vector3(Mathf.Abs(right.localPosition.x-left.localPosition.x)+.12f,3,.32f);
        box.isTrigger=false;
        box.enabled=true;
        if(!Enumerable.Range(0,evt.GetPersistentEventCount()).Any(i=>evt.GetPersistentTarget(i)==door &&
            evt.GetPersistentMethodName(i)==nameof(RoleRestrictedDoor.Refresh)))
            UnityEventTools.AddPersistentListener(evt,door.Refresh);
        EditorUtility.SetDirty(puzzle);
        EditorUtility.SetDirty(door);
    }
}
