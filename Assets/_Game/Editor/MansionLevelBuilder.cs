using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class MansionLevelBuilder
{
    const string ScenePath = "Assets/_Game/Scenes/GameScene.unity";
    const string Generated = "Assets/_Game/Art/MansionGenerated";
    const string RootName = "Mansion_Generated";
    static readonly Vector2[] Octagon = {new(-4,54), new(4,54), new(8,58), new(8,66),
        new(4,70), new(-4,70), new(-8,66), new(-8,58)};
    static readonly Dictionary<string, string> Prefabs = new();
    static readonly Dictionary<GameObject, Bounds> BoundsCache = new();
    static readonly Dictionary<string, Material> Materials = new();
    static readonly HashSet<string> Used = new();
    static readonly HashSet<string> Missing = new();
    static int instances, alternatives;
    static Transform root;
    static Scene scene;
    static Material stone, trim, floor, wood, roof, brass, lightGold, violet, glass, blueGlass,
        burgundy, darkRug, blueRug, obsidian, paper;
    static Vector3 P(float x,float y,float z) => new(x,y,z);

    [MenuItem("Tools/Eclipse/Build Mansion")]
    public static void BuildMenu() => Build();

    public static string Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode to build the mansion.");
        scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || scene.isDirty)
            throw new InvalidOperationException("Open GameScene and save existing edits before building.");
        var previous = scene.GetRootGameObjects().SingleOrDefault(g => g.name == RootName);
        if (previous != null && previous.transform.Find("GlobalEnvironment") == null)
            throw new InvalidOperationException("Mansion root exists without builder structure.");
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Build Eclipse Mansion");
        try
        {
            EditorUtility.DisplayProgressBar("Eclipse Mansion", "Discovering Synty prefabs", 0.05f);
            DiscoverAssets();
            if (!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder("Assets/_Game/Art", "MansionGenerated");
            PrepareMaterials();
            if (previous != null) Undo.DestroyObjectImmediate(previous);
            root = Group(null, RootName);
            Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Eclipse Mansion");
            var exterior = Group(root,"00_Exterior");
            var entrance = Room("01_EntranceHall", -6,6,0,12,6.4f);
            var library = Room("02_Library", -6,6,12,24,5.6f);
            var mirror = Room("03_MirrorRoom", -6,6,24,36,6);
            var split = Room("04_Separation",-4.5f,4.5f,36,54,4);
            var eclipse = Groups(Group(root,"05_EclipseChamber"));
            var environment = Group(root,"GlobalEnvironment");
            EditorUtility.DisplayProgressBar("Eclipse Mansion", "Assembling rooms and sightlines", .24f);

            DoorWall(entrance, -6,6,0,6.4f, new[]{0f},3,3.4f);
            for (int side=-1;side<=1;side+=2)
            {
                Window(entrance,P(side*4.15f,1.1f,-.21f),180,1.52f,3.75f,Mat("LitWindow","#E7AC61",.89f));
                PlacePrefab(exterior,"Facade Buttress","SM_Bld_Base_Pillar_01",P(side*5.68f,0,-.22f),0,P(.6f,6.4f,.63f),false,true);
            }
            DoorWall(entrance, -6,6,12,6.4f, new[]{0f},2.8f,3.35f);
            DoorWall(library, -6,6,24,5.6f, new[]{0f},2.8f,3.35f);
            DoorWall(mirror, -6,6,36,6, new[]{-2.5f,2.5f},2.2f,3);
            BuildExterior(exterior);
            BuildEntranceHall(entrance);
            BuildLibrary(library);
            BuildMirrorRoom(mirror);
            BuildSeparationCorridors(split);
            BuildEclipseChamber(eclipse);
            ConfigureLighting(environment);
            MoveSpawns(scene);
            var oldPlane = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "Plane" && g.GetComponent<MeshCollider>() != null);
            if (oldPlane != null) { Undo.RecordObject(oldPlane,"Replace test floor"); oldPlane.SetActive(false); }

            EditorUtility.DisplayProgressBar("Eclipse Mansion", "Checking first-person clearance", .87f);
            string validation = ValidateGeometry();
            if (validation.Contains("FAIL")) throw new InvalidOperationException(validation);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("GameScene save failed.");
            Undo.CollapseUndoOperations(undoGroup);
            var result = $"Saved {scene.path}; 5 sections; Synty {instances} instances / {Used.Count} prefabs; " +
                $"alternatives {alternatives}; objects {root.GetComponentsInChildren<Transform>(true).Length}; " +
                $"lights {root.GetComponentsInChildren<Light>(true).Length}; missing: {string.Join(", ", Missing)}\n{validation}";
            Debug.Log(result, root);
            return result;
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    static void DiscoverAssets()
    {
        Prefabs.Clear(); BoundsCache.Clear(); Materials.Clear(); Used.Clear(); Missing.Clear();
        instances = alternatives = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[]{"Assets/Synty"}))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string key = Path.GetFileNameWithoutExtension(path);
            if (!Prefabs.TryGetValue(key, out var previous) || 
                (path.Contains("/PolygonHorrorMansion/") && !previous.Contains("/PolygonHorrorMansion/")))
                Prefabs[key] = path;
        }
    }

    static Bounds CalculatePrefabBounds(GameObject asset)
    {
        if (BoundsCache.TryGetValue(asset, out var cached)) return cached;
        Bounds combined = new(Vector3.zero,Vector3.zero);
        bool hasBounds = false;
        foreach (var filter in asset.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null) continue;
            Bounds local = filter.sharedMesh.bounds;
            Matrix4x4 toRoot = asset.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            for (int i=0;i<8;i++)
            {
                var point = toRoot.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents,
                    P((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
                if (hasBounds) combined.Encapsulate(point);
                else { combined = new Bounds(point,Vector3.zero); hasBounds = true; }
            }
        }
        BoundsCache[asset] = combined;
        return combined;
    }

    static Transform Group(Transform parent,string name)
    {
        var g = new GameObject(name);
        if (parent) g.transform.SetParent(parent,false);
        return g.transform;
    }

    static Transform Groups(Transform room)
    {
        foreach (string name in new[]{"Architecture","Floor","Ceiling","Doors","Windows","Furniture","Decorations","Lighting","Puzzle"})
            Group(room,name);
        var puzzle = room.Find("Puzzle");
        foreach (string name in new[]{"SharedVisuals","LightOnlyVisuals","DarkOnlyVisuals","InteractionAnchors","CompletionVisuals"})
            Group(puzzle,name);
        return room;
    }

    static GameObject PlacePrefab(Transform parent,string name,string assetName,Vector3 bottom,float yaw,Vector3 target,
        bool collide=false,bool fitted=false,Material alternative=null,bool isStatic=true)
    {
        var asset = Prefabs.TryGetValue(assetName,out var path) ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
        Bounds bounds = asset ? CalculatePrefabBounds(asset) : new Bounds();
        if (!asset || Mathf.Min(bounds.size.x, bounds.size.y,bounds.size.z)<.001f)
        {
            Missing.Add(assetName);
            return Box(parent,name,bottom + P(0,target.y/2,0),target,alternative ? alternative : stone,collide,yaw,isStatic);
        }
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
        instance.name = name;
        var rotation = Quaternion.Euler(0,yaw,0);
        var ratio = P(target.x/bounds.size.x,target.y/bounds.size.y,target.z/bounds.size.z);
        Vector3 scale = fitted ? ratio : Vector3.one * Mathf.Min(ratio.x,ratio.y,ratio.z);
        instance.transform.localScale = scale;
        instance.transform.SetPositionAndRotation(bottom - rotation * Vector3.Scale(P(bounds.center.x,bounds.min.y,bounds.center.z),scale),rotation);
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var lamp in instance.GetComponentsInChildren<Light>(true)) lamp.enabled = false;
        ApplyCompatibleMaterials(instance);
        if (collide)
        {
            var box = instance.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
        }
        if (isStatic) foreach (var node in instance.GetComponentsInChildren<Transform>(true)) node.gameObject.isStatic = true;
        instances++;
        Used.Add(assetName);
        return instance;
    }

    static void ApplyCompatibleMaterials(GameObject instance)
    {
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            var source = renderer.sharedMaterials;
            bool changed = false;
            for (int i=0;i<source.Length;i++)
            {
                var old = source[i];
                if (!old || old.shader.name != "Standard") continue;
                string materialName = "Atlas_" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(old));
                var replacement = Mat(materialName,"#FFFFFF");
                var tex = old.GetTexture("_MainTex");
                if (tex) replacement.SetTexture("_BaseMap",tex);
                replacement.SetColor("_BaseColor",old.color);
                if (old.IsKeywordEnabled("_EMISSION"))
                {
                    replacement.EnableKeyword("_EMISSION");
                    replacement.SetTexture("_EmissionMap",old.GetTexture("_EmissionMap"));
                    replacement.SetColor("_EmissionColor",old.GetColor("_EmissionColor"));
                }
                EditorUtility.SetDirty(replacement);
                source[i] = replacement;
                changed = true;
            }
            if (changed) renderer.sharedMaterials = source;
        }
    }

    static Color C(string hex) => ColorUtility.TryParseHtmlString(hex,out var color) ? color : Color.white;

    static Material Mat(string name,string hex,float emission=0,float metallic=0)
    {
        if (Materials.TryGetValue(name,out var material)) return material;
        string path = $"{Generated}/{name}.mat";
        material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material,path);
        }
        material.SetColor("_BaseColor",C(hex));
        material.SetFloat("_Metallic",metallic);
        material.SetFloat("_Smoothness",metallic>.1f?.36f:.17f);
        if (emission>0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",C(hex)*emission);
        }
        EditorUtility.SetDirty(material);
        Materials[name]=material;
        return material;
    }

    static void PrepareMaterials()
    {
        stone=Mat("Stone","#454052"); trim=Mat("StoneTrim","#777181"); floor=Mat("Floor","#393747");
        wood=Mat("Walnut","#51342B"); roof=Mat("Roof","#29243F"); brass=Mat("Brass","#C69A45",.12f,.4f);
        lightGold=Mat("Light","#FFD34E",2f); violet=Mat("Dark","#A34FFF",2f);
        glass=Mat("VioletGlass","#7741B8",.72f); blueGlass=Mat("MoonGlass","#426CB1",.65f);
        burgundy=Mat("Burgundy","#632B3D"); darkRug=Mat("DarkRunner","#35204F"); blueRug=Mat("BlueRunner","#313D66");
        obsidian=Mat("MoonCore","#1B1728"); paper=Mat("Paper","#E1C391",.15f);
    }

    static GameObject Box(Transform parent,string name,Vector3 center,Vector3 size,Material mat,bool collider=false,float yaw=0,bool isStatic=true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name=name; g.transform.SetParent(parent,false); g.transform.SetPositionAndRotation(center,Quaternion.Euler(0,yaw,0));
        g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=mat;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.isStatic=isStatic;
        alternatives++;
        return g;
    }

    static GameObject MeshObject(Transform parent,string name,string assetName,Vector3 position,Quaternion rotation,Vector3 scale,
        Material mat,Func<Mesh> create,bool collider=false,bool isStatic=true)
    {
        string path=$"{Generated}/{assetName}.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) { mesh=create(); mesh.name=assetName; AssetDatabase.CreateAsset(mesh,path); }
        var g=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        g.transform.SetParent(parent,false); g.transform.SetPositionAndRotation(position,rotation); g.transform.localScale=scale;
        g.GetComponent<MeshFilter>().sharedMesh=mesh;
        g.GetComponent<MeshRenderer>().sharedMaterial=mat;
        if (collider) g.AddComponent<MeshCollider>().sharedMesh=mesh;
        g.isStatic=isStatic;
        alternatives++;
        return g;
    }


    static Transform Room(string name,float x0,float x1,float z0,float z1,float height)
    {
        Transform room=Groups(Group(root,name));
        BuildFloorGrid(room.Find("Floor"),x0,x1,z0,z1);
        Ceiling(room.Find("Ceiling"), x0,x1,z0,z1,height);
        Wall(room, P(x0,0,z0), P(x0,0,z1),height,.32f);
        Wall(room, P(x1,0,z1), P(x1,0,z0),height,.32f);
        return room;
    }

    static void BuildFloorGrid(Transform parent,float x0,float x1,float z0,float z1)
    {
        for(float x=x0;x<x1-.01f;x+=2)
        for(float z=z0;z<z1-.01f;z+=2)
        {
            float w=Mathf.Min(2,x1-x), d=Mathf.Min(2,z1-z);
            PlacePrefab(parent,"Stone Floor","SM_Env_Tiles_05",P(x+w/2,-.20f,z+d/2),0,P(w,.20f,d),true,true,floor);
        }
    }

    static void Ceiling(Transform parent,float x0,float x1,float z0,float z1,float height)
    {
        Box(parent,"Closed Ceiling",P((x0+x1)/2,height+.12f,(z0+z1)/2),P(x1-x0,.24f,z1-z0),roof,true);
        for(float z=z0+1;z<z1;z+=2.5f)
            Box(parent,"Walnut Ceiling Rib",P((x0+x1)/2,height-.1f,z),P(x1-x0,.23f,.23f),wood);
    }

    static void Wall(Transform room,Vector3 a,Vector3 b,float height,float thickness, float bottom=0)
    {
        var parent=room.Find("Architecture");
        var delta=b-a;
        float metres=delta.magnitude;
        if(metres<.02f) return;
        float yaw=Mathf.Atan2(-delta.z,delta.x)*Mathf.Rad2Deg;
        int n=Mathf.CeilToInt(metres/2f);
        for(int i=0;i<n;i++)
        {
            Vector3 p=Vector3.Lerp(a,b,(i+.5f)/n)+Vector3.up*bottom;
            string wall = room.name.StartsWith("01") || room.name.StartsWith("02") ? "SM_Bld_Base_Wall_01" : "SM_Bld_Wall_Basement_01";
            PlacePrefab(parent,"Wall Module",wall,p,yaw,P(metres/n+.012f,height,thickness),true,true,stone);
        }
        if(bottom<.01f)
            Box(parent,"Continuous Plinth",(a+b)*.5f+P(0,.15f,0),P(metres,.3f,thickness+.08f),trim,false,yaw);
    }

    static void DoorWall(Transform room,float x0,float x1,float z,float height,float[] gaps,float gapWidth,float gapHeight)
    {
        float edge=x0;
        var doors=room.Find("Doors");
        foreach(float x in gaps)
        {
            Wall(room,P(edge,0,z),P(x-gapWidth/2,0,z),height,.36f);
            Wall(room,P(x-gapWidth/2,0,z),P(x+gapWidth/2,0,z),height-gapHeight,.36f,gapHeight);
            Portal(doors,"Pointed Portal",P(x,0,z),0,gapWidth+.4f,gapHeight+.25f,.40f,trim);
            AddOpenDoors(doors,P(x,0,z),gapWidth,gapHeight);
            Anchor(room, room.name.Split('_')[1]+"_Portal_"+x,P(x,1.15f,z-.55f));
            var locked=Group(doors,$"Locked alternate {x:0.0}");
            PlacePrefab(locked,"Door Leaf","SM_Bld_Base_Door_Large_01",P(x,0,z),0,P(gapWidth-.12f,gapHeight-.25f,.32f),true,true,wood,false);
            locked.gameObject.SetActive(false);
            edge=x+gapWidth/2;
        }
        Wall(room,P(edge,0,z),P(x1,0,z),height,.36f);
    }

    // Install doors on an existing build without rebuilding the rooms or moving edited props.
    [MenuItem("Tools/Eclipse/Install Open Doors")]
    public static void InstallDoorsMenu() => Debug.Log(InstallDoors());

    public static string InstallDoors()
    {
        scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open GameScene in Edit Mode.");
        var mansion = scene.GetRootGameObjects().Single(g => g.name == RootName).transform;
        DiscoverAssets();
        PrepareMaterials();
        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Install Mansion Doors");
        int sets = 0;
        try
        {
            foreach (Transform room in mansion)
            {
                var doors = room.Find("Doors");
                if (!doors) continue;
                var portals = doors.Cast<Transform>().Where(p => p.name == "Pointed Portal").ToArray();
                foreach (var portal in portals)
                {
                    if (AddOpenDoors(doors, portal.position, portal.localScale.x - .4f, portal.localScale.y - .25f))
                        sets++;
                }
            }

            var separation = mansion.Find("04_Separation");
            foreach (int side in new[] {-1, 1})
            {
                var portals = separation.Find((side < 0 ? "LightPath" : "DarkPath") + "/Portals");
                if (AddOpenDoors(portals, P(side * 2.35f, 0, 43), 3.72f, 3.2f)) sets++;
            }

            string validation = ValidateGeometry();
            if (validation.Contains("FAIL")) throw new InvalidOperationException(validation);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("GameScene save failed.");
            Undo.CollapseUndoOperations(undoGroup);
            var activeDoors = mansion.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("Open Double Door "));
            return $"Installed {sets} sets, {activeDoors} visible door sets in GameScene.\n{validation}";
        }
        catch
        {
            Undo.RevertAllDownToGroup(undoGroup);
            throw;
        }
    }

    static bool AddOpenDoors(Transform parent, Vector3 opening, float width, float height)
    {
        string name = FormattableString.Invariant($"Open Double Door X{opening.x:0.##} Z{opening.z:0.##}");
        if (parent.Find(name)) return false;

        var pair = Group(parent, name);
        pair.position = opening;
        Undo.RegisterCreatedObjectUndo(pair.gameObject, "Install Open Double Door");

        float leafWidth = width / 2 - .09f;
        float leafHeight = height * .78f;
        foreach (int side in new[] {-1, 1})
        {
            var hinge = Group(pair, side < 0 ? "Left Hinge" : "Right Hinge");
            hinge.localPosition = P(side * (width / 2 - .035f), 0, 0);
            float openAngle = side * 79f;
            hinge.localRotation = Quaternion.Euler(0, openAngle, 0);
            Vector3 bottom = hinge.TransformPoint(P(-side * leafWidth / 2, .025f, 0));
            PlacePrefab(hinge, "Oak Door Leaf", "SM_Bld_Base_Door_Large_01", bottom,
                openAngle, P(leafWidth, leafHeight, .16f), true, true, wood, false);
            foreach (int face in new[] {-1, 1})
            {
                Vector3 handle = hinge.TransformPoint(P(-side * leafWidth * .81f, 1.03f, face * .096f));
                Box(hinge, "Brass Handle", handle, P(.14f, .053f, .07f), brass, false, openAngle, false);
            }
        }
        return true;
    }

    // Normalized pointed arch, with a matching filled panel for decorative glazing.
    static Vector3 ArchPoint(int i,bool inner)
    {
        float f=i/16f;
        float angle=f*Mathf.PI;
        float y=.55f+.27f*Mathf.Sin(angle)+.18f*(1-Mathf.Abs(2*f-1));
        return P(.5f*Mathf.Cos(angle)*(inner?.77f:1), inner ? y-.075f : y,0);
    }

    static Mesh ArchMesh(bool filled)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int k=v.Count; v.AddRange(new[]{a,b,c,d}); t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        for(int i=0;i<16;i++)
        {
            var a=ArchPoint(i,false); var b=ArchPoint(i+1,false);
            var ai=filled?P(a.x,0,0):ArchPoint(i,true);
            var bi=filled?P(b.x,0,0):ArchPoint(i+1,true);
            var z=P(0,0,.5f);
            Quad(a+z,b+z,bi+z,ai+z);
            Quad(b-z,a-z,ai-z,bi-z);
            Quad(b+z,a+z,a-z,b-z);
            if(!filled) Quad(ai+z,bi+z,bi-z,ai-z);
        }
        return FinishMesh(v,t);
    }

    static Mesh FinishMesh(List<Vector3> v,List<int> t)
    {
        var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(t,0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }

    static void Portal(Transform parent,string name,Vector3 bottom,float yaw,float w,float h,float depth,Material material)
    {
        var r=Quaternion.Euler(0,yaw,0);
        MeshObject(parent,name,"PointedArch",bottom,r,P(w,h,depth),material,ArchCurve);
        for(int sign=-1;sign<=1;sign+=2)
            Box(parent,name+" Jamb",bottom+r*P(sign*w*.4425f,.253f*h,0),P(w*.115f,h*.506f,depth),material,false,yaw);
    }

    static Mesh ArchCurve()=>ArchMesh(false);
    static Mesh GlassShape()=>ArchMesh(true);

    static void Window(Transform room,Vector3 bottom,float yaw,float w,float h,Material tint)
    {
        var parent=room.Find("Windows");
        var r=Quaternion.Euler(0,yaw,0);
        MeshObject(parent,"Stained Glass","PointedPane",bottom,r,P(w*.98f,h*.98f,.055f),tint,GlassShape);
        Portal(parent,"Gothic Window", bottom+r*P(0,0,.04f),yaw,w,h,.14f,brass);
        for(int i=-1;i<=1;i++)
            Box(parent,"Window Mullion",bottom+r*P(i*w*.22f,h*.405f,.09f),P(w*.032f,h*.81f,.068f),roof,false,yaw);
        Box(parent,"Window Transom",bottom+r*P(0,h*.53f,.09f),P(w*.87f,.055f,.08f),roof,false,yaw);
    }

    static Mesh DiscMesh(int segments,float hole)
    {
        var v=new List<Vector3>(); var t=new List<int>();
        for(int i=0;i<=segments;i++)
        {
            float a = i * Mathf.PI * 2 / segments;
            Vector3 p = P(Mathf.Cos(a),0,Mathf.Sin(a))*.5f;
            v.Add(p); v.Add(p*hole);
            if(i==segments) continue;
            int k=i*2;
            t.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});
        }
        return FinishMesh(v,t);
    }

    static Mesh ConvexFloorMesh()
    {
        var v=new List<Vector3>{P(0,0,62)}; var t=new List<int>();
        foreach(var corner in Octagon) v.Add(P(corner.x,0,corner.y));
        for(int i=0;i<8;i++) t.AddRange(new[]{0,(i+1)%8+1,i+1});
        return FinishMesh(v,t);
    }

    static Mesh SpireMesh()
    {
        var v=new List<Vector3>(); var t=new List<int>();
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4,b=(i+1)*Mathf.PI/4;
            int k=v.Count;
            v.AddRange(new[]{P(Mathf.Cos(a)*.5f,0,Mathf.Sin(a)*.5f),
                P(Mathf.Cos(b)*.5f,0,Mathf.Sin(b)*.5f),P(0,1,0)});
            t.AddRange(new[]{k,k+2,k+1});
        }
        return FinishMesh(v,t);
    }

    static Mesh GemMesh()
    {
        var vertices=new List<Vector3>(); var tris=new List<int>();
        for(int i=0;i<6;i++)
        {
            float a=i*Mathf.PI/3, b=(i+1)*Mathf.PI/3;
            var p=P(.5f*Mathf.Cos(a),0,.5f*Mathf.Sin(a));
            var q=P(.5f*Mathf.Cos(b),0,.5f*Mathf.Sin(b));
            int k=vertices.Count;
            vertices.AddRange(new[]{P(0,.65f,0),q,p,P(0,-.55f,0),p,q});
            tris.AddRange(new[]{k,k+1,k+2,k+3,k+4,k+5});
        }
        return FinishMesh(vertices,tris);
    }

    static void Ring(Transform parent,string name,Vector3 position,float diameter,Material material,bool upright=false)
    {
        MeshObject(parent,name,"InlayRing",position,upright ? Quaternion.Euler(90,0,0):Quaternion.identity,
            P(diameter,1,diameter),material,()=>DiscMesh(48,.92f));
        if(upright) MeshObject(parent,name+" Back","InlayRing",position+P(0,0,.015f),
            Quaternion.Euler(-90,0,0),P(diameter,1,diameter),material,()=>DiscMesh(48,.92f));
    }

    static void Sigil(Transform parent,string name,Vector3 position,float size,int kind,float yaw,Material material,bool floorMark=false)
    {
        var rotation = Quaternion.Euler(floorMark?90:0,yaw,0);
        MeshObject(parent,name,"Sigil_"+kind,position,rotation,Vector3.one*size,material,()=>CreateSigil(kind));
    }

    static Mesh CreateSigil(int kind)
    {
        const float size=1;
        var vertices=new List<Vector3>(); var triangles=new List<int>();
        void Stroke(Vector2 a,Vector2 b,float width)
        {
            Vector2 d=b-a,m=(a+b)*.5f;
            var perpendicular = new Vector2(-d.y,d.x).normalized*width*.5f;
            var p=a+perpendicular; var q=a-perpendicular;
            var r=b-perpendicular; var s=b+perpendicular;
            int k=vertices.Count;
            vertices.AddRange(new[]{P(p.x,p.y,0),P(q.x,q.y,0),P(r.x,r.y,0),P(s.x,s.y,0)});
            triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3,k+2,k+1,k,k+3,k+2,k});
        }
        if(kind==3)
        {
            Vector2 lastOuter=Vector2.zero,lastInner=Vector2.zero;
            for(int i=0;i<=16;i++)
            {
                float f=i/16f,a=Mathf.Lerp(60,300,f)*Mathf.Deg2Rad;
                Vector2 outer=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*size*.5f;
                Vector2 inner=outer+Vector2.right*(Mathf.Sin(Mathf.PI*f)*size*.38f);
                if(i>0){Stroke(lastOuter,outer,size*.035f);Stroke(lastInner,inner,size*.035f);}
                lastOuter=outer;lastInner=inner;
            }
            return FinishMesh(vertices,triangles);
        }
        int sides=kind==1?3:kind==2?4:12;
        float start=kind==2?45:90;
        Vector2 At(int i,float radius)
        {
            float a=(start+i*360f/sides)*Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius*size;
        }
        for(int i=0;i<sides;i++)
        {
            Stroke(At(i,kind==0?.28f:.48f),At(i+1,kind==0?.28f:.48f),size*.045f);
            if(kind==0 && i%2==0) Stroke(At(i,.35f),At(i,.51f),size*.055f);
        }
        return FinishMesh(vertices,triangles);
    }

    static void Pillars(Transform room,float x,float height,params float[] zs)
    {
        foreach(float z in zs) foreach(int side in new[]{-1,1})
            PlacePrefab(room.Find("Architecture"),"Stone Pillar","SM_Bld_Base_Pillar_01",P(side*x,0,z),0,P(.57f,height,.57f),true,true);
    }

    static void Anchor(Transform room,string name,Vector3 p)
    {
        var a=Group(room.Find("Puzzle/InteractionAnchors"),name);
        a.position=p;
    }

    static void Rug(Transform room,string name,float x,float z,float w,float depth,Material material)
    {
        var p=P(x,.013f,z);
        var par=room.Find("Decorations");
        Box(par,name,p,P(w,.022f,depth),material);
        foreach(int sign in new[]{-1,1})
            Box(par,"Gold Rug Border",p+P(sign*(w/2-.09f),.015f,0),P(.037f,.008f,depth-.08f),brass);
    }

    static void LightAt(Transform parent,string name,Vector3 p,string color,float power,float range)
    {
        var obj=Group(parent,name); obj.position=p;
        var lamp=obj.gameObject.AddComponent<Light>();
        lamp.type=LightType.Point; lamp.color=C(color); lamp.intensity=power; lamp.range=range;
        lamp.shadows=LightShadows.None;
    }

    static void Sconce(Transform room,float x,float z,float y=2.1f)
    {
        PlacePrefab(room.Find("Decorations"),"Wall Candle","SM_Prop_Light_Wall_01",P(x,y,z),x<0?90:270,P(.34f,.65f,.34f));
        Box(room.Find("Decorations"),"Candle Glow",P(x+(x<0?.12f:-.12f),y+.49f,z),P(.067f,.16f,.067f),lightGold);
    }

    static void Chandelier(Transform room,float z,float ceiling,float diameter)
    {
        PlacePrefab(room.Find("Lighting"),"Chandelier","SM_Prop_Light_Chandelier_01",P(0,ceiling-1.42f,z),0,P(diameter,1.3f,diameter),false,true);
        Box(room.Find("Lighting"),"Chandelier Suspension",P(0,ceiling-.16f,z),P(.055f,.40f,.055f),brass);
    }

    static void Pedestal(Transform room,string name,float x,float z,bool isDark,bool crystal=true)
    {
        var p=room.Find(isDark?"Puzzle/DarkOnlyVisuals":"Puzzle/LightOnlyVisuals");
        var tint=isDark?violet:lightGold;
        Box(p,name,P(x,.49f,z),P(.83f,.98f,.76f),stone,true,0,false);
        Box(p,"Gold Cap",P(x,1,z),P(.96f,.12f,.88f),brass,false,0,false);
        Sigil(p,isDark?"Crescent":"Sun",P(x,.72f,z-.392f),.32f,isDark?3:0,0,tint);
        if(crystal) MeshObject(p,"Crystal","Gem",P(x,1.46f,z),Quaternion.Euler(0,18,0),P(.58f,.64f,.58f),tint,GemMesh,false,false);
        else Box(p,"Lever Handle",P(x,1.23f,z),P(.16f,.36f,.15f),tint,false,28,false);
        Anchor(room,name,P(x,1.15f,z-.56f));
    }


    static void BuildExterior(Transform exterior)
    {
        Box(exterior,"Garden Terrain",P(0,-1.23f,-8),P(30,.45f,18),Mat("Garden","#263A36"),true);
        for(int i=0;i<5;i++)
            Box(exterior,"Approach Paving",P(0,-1.007f,-11+i*2),P(3.2f,.04f,1.98f),floor);
        for(int i=0;i<7;i++)
        {
            float top=-1+(i+1)/7f;
            Box(exterior,"Entry Stair",P(0,(top-1)/2,-3.3f+i*.43f),
                P(4.9f,top+1,.49f),i%2==0?stone:trim,true);
        }
        Box(exterior,"Entry Landing",P(0,-.10f,-.34f),P(4.9f,.20f,.68f),trim,true);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*7.35f;
            PlacePrefab(exterior,"Facade Tower","SM_Bld_Wall_Basement_01",P(x,-.95f,1.3f),0,P(2.45f,10.2f,3.8f),true,true);
            Box(exterior,"Tower Cornice",P(x,8.85f,1.3f),P(2.74f,.35f,4.0f),trim);
            PlacePrefab(exterior,"Tower Spire","SM_Bld_Roof_Tower_Cap_01",P(x,9,1.3f),0,P(3,2.1f,4.35f),false,true,roof);
            MeshObject(exterior,"Pointed Spire","Spire",P(x,10.6f,1.3f),Quaternion.Euler(0,22.5f,0),P(2.65f,3.38f,2.65f),roof,SpireMesh);
            MeshObject(exterior,"Tower Finial","Gem",P(x,13.97f,1.3f),Quaternion.identity,P(.34f,.65f,.34f),brass,GemMesh);
            var vr=Quaternion.Euler(0,180,0);
            MeshObject(exterior,"Illuminated Tower Window","PointedPane",P(x,4.15f,-.65f),vr,P(.95f,2.4f,.12f),lightGold,GlassShape);
            Portal(exterior,"Tower Window Arch",P(x,4.15f,-.72f),180,1.18f,2.6f,.2f,trim);
            PlacePrefab(exterior,"Entry Column","SM_Bld_Base_Pillar_01",P(side*2.15f,0,-.52f),0,P(.66f,4.35f,.7f),true,true);
            for (int i=0;i<3;i++)
                PlacePrefab(exterior,"Garden Tree","SM_Env_Tree_03",P(side*(8.4f+i*2.65f),-1,-5-i*2.9f),
                    side*(25+i*41),P(6,5.25f,5.5f));
            for (int i=0;i<4;i++)
                PlacePrefab(exterior,"Garden Hedge","SM_Env_Hedge_01",P(side*(3.25f+i*1.52f),-1,-3.5f),
                    0,P(1.48f,.8f,.9f),false,true);
            PlacePrefab(exterior,"Entry Lantern","SM_Prop_Light_Wall_01",P(side*2.9f,1.95f,-.36f),180,P(.42f,.75f,.45f));
            LightAt(exterior,"Porch Lantern",P(side*2.9f,2.5f,-1),"#FFB663",3.1f,5.5f);
        }
        for(int side=-1;side<=1;side+=2)
        {
            Box(exterior,"Central Gable Roof",P(side*3.1f,8.15f,2.15f),P(7.7f,.28f,6.6f),roof)
                .transform.rotation=Quaternion.Euler(0,0,-side*29);
            Box(exterior,"Copper Gable Edge",P(side*3.07f,8.13f,-1.24f),P(7.63f,.12f,.18f),brass)
                .transform.rotation=Quaternion.Euler(0,0,-side*29);
        }
        for(int i=0;i<9;i++)
        {
            float w=12*(1-i/9f);
            Box(exterior,"Stepped Gable Stone",P(0,6.56f+i*.38f,.06f),P(w,.39f,.32f),stone);
        }
        MeshObject(exterior,"Front Vitrail","PointedPane",P(0,4.0f,-.30f),Quaternion.Euler(0,180,0),P(3.1f,4,.09f),glass,GlassShape);
        Portal(exterior,"Front Vitrail Surround",P(0,4.0f,-.4f),180,3.35f,4.25f,.2f,brass);
        Sigil(exterior,"Gable Crescent",P(0,6.17f,-.5f),1.35f,3,180,lightGold);
        PlacePrefab(exterior,"Garden Fountain","SM_Env_Fountain_01",P(-5.3f,-1,-6.8f),0,P(2.5f,1.65f,2.5f));
        Ring(exterior,"Full Moon",P(-11,14,12),5.5f,lightGold,true);
        MeshObject(exterior,"Moon Disc","MoonDisc",P(-11,14,12.03f),Quaternion.Euler(-90,0,0),P(5.35f,1,5.35f),
            Mat("Moon","#AABEFF",1.35f),()=>DiscMesh(18,0));
    }

    static void BuildEntranceHall(Transform room)
    {
        Pillars(room,5.49f,6.35f,1,5,9,11.35f);
        for(int side=-1;side<=1;side+=2)
        {
            float yaw=side<0?90:270;
            foreach(float z in new[]{3.1f,7.55f}) Window(room,P(side*5.79f,2,z),yaw,1.7f,3.25f,blueGlass);
            foreach(float z in new[]{1.85f,10.6f})
                PlacePrefab(room.Find("Decorations"),"Family Portrait","SM_Prop_Picture_Frame_01",P(side*5.77f,2.5f,z),
                    yaw,P(.92f,1.18f,.12f),false,true);
            foreach(float z in new[]{2f,8.7f}) Sconce(room,side*5.7f,z);
            for(int i=0;i<5;i++)
                PlacePrefab(room.Find("Decorations"),"Gallery Balustrade","SM_Bld_Base_Stairs_Ornate_Rail_01",
                    P(side*4.99f,3.83f,1.42f+i*2.24f),yaw,P(2.23f,.69f,.18f),false,true);
            Box(room.Find("Architecture"),"Gallery Deck",P(side*5.43f,3.73f,6f),P(.96f,.23f,11.5f),wood);
            PlacePrefab(room.Find("Furniture"),"Side Table","SM_Prop_Table_Side_01",P(side*4.48f,0,3.7f),yaw,P(1.3f,.85f,.7f),true);
            PlacePrefab(room.Find("Furniture"),"Armchair","SM_Prop_ArmChair_02",P(side*4.75f,0,5.65f),yaw,P(.97f,1.21f,.92f),true);
            PlacePrefab(room.Find("Furniture"),"Entrance Bookcase","SM_Bld_Bookshelf_01",P(side*4.93f,0,10.05f),yaw,P(1.8f,3,.54f),true,true);
            Banner(room,side*4.1f,4.38f,11.72f,side>0);
        }
        Rug(room,"Entrance Runner",0,2.35f,2.36f,3.6f,burgundy);
        Rug(room,"Far Runner",0,10.05f,2.5f,2.75f,burgundy);
        var shared=room.Find("Puzzle/SharedVisuals");
        Box(shared,"Letter Lectern",P(0,.49f,3.8f),P(.72f,.98f,.7f),stone,true);
        Box(shared,"Sealed Letter",P(0,1.007f,3.8f),P(.36f,.04f,.25f),paper,false,18);
        Box(shared,"Wax Seal",P(0,1.032f,3.8f),P(.081f,.012f,.081f),burgundy);
        Anchor(room,"Entrance_Letter_Interaction",P(0,1.04f,3.5f));
        Anchor(room,"Entrance_Exit_Door",P(0,1.2f,11.45f));
        Ring(shared,"Entrance Floor Medallion",P(0,.035f,6.45f),3.6f,brass);
        Sigil(shared,"Floor Crescent",P(0,.035f,6.45f),1.95f,3,0,brass,true);
        Pedestal(room,"Entrance_Light_Activation",-3.4f,8.5f,false);
        Pedestal(room,"Entrance_Dark_Activation",3.4f,8.5f,true);
        Chandelier(room,6,6.4f,2.4f);
        LightAt(room.Find("Lighting"),"Hall Chandelier",P(0,4.45f,5.8f),"#FFBF82",5.2f,10);
        LightAt(room.Find("Lighting"),"Window Moonlight",P(-4.2f,3.2f,3.4f),"#819DFF",3.6f,8);
        LightAt(room.Find("Lighting"),"Light Shrine",P(-3.4f,1.8f,8.5f),"#FFD34E",3.0f,5.8f);
        LightAt(room.Find("Lighting"),"Dark Shrine",P(3.4f,1.8f,8.5f),"#AF5FFF",3.4f,5.8f);
    }

    static void Banner(Transform room,float x,float y,float z,bool dark)
    {
        var parent=room.Find("Decorations");
        Box(parent,"Velvet Standard",P(x,y,z),P(.81f,1.7f,.06f),dark?darkRug:burgundy);
        Box(parent,"Banner Hanger",P(x,y+.86f,z),P(1.02f,.06f,.1f),brass);
        foreach(int sign in new[]{-1,1})
            Box(parent,"Banner Piping",P(x+sign*.37f,y,z-.039f),P(.034f,1.7f,.012f),brass);
        Sigil(parent,dark?"Moon Standard":"Sun Standard",P(x,y,z-.047f),.49f,dark?3:0,180,dark?violet:lightGold);
    }

    static void BuildLibrary(Transform room)
    {
        Pillars(room,5.59f,5.54f,12.7f,19.1f,23.4f);
        foreach(int side in new[]{-1,1})
        {
            float yaw=side<0?90:270;
            foreach(float z in new[]{14.6f,17.65f,21.4f})
            {
                PlacePrefab(room.Find("Furniture"),"Library Bookcase","SM_Bld_Bookshelf_03",P(side*5.15f,0,z),yaw,P(1.8f,3.15f,.60f),true,true);
                for(int tier=0;tier<3;tier++)
                    PlacePrefab(room.Find("Decorations"),"Shelf Books","SM_Prop_Book_Line_Optimized_01",P(side*4.84f,.55f+tier*.72f,z),yaw,P(1.46f,.43f,.24f));
            }
            foreach(float z in new[]{15.2f,20.8f})
            {
                PlacePrefab(room.Find("Furniture"),"Reading Table","SM_Prop_Table_01",P(side*3.65f,0,z),yaw,P(1.57f,.90f,.77f),true,true);
                PlacePrefab(room.Find("Decorations"),"Open Folio","SM_Prop_Book_Open_01",P(side*3.65f,.90f,z+.12f),20*side,P(.48f,.16f,.48f));
                PlacePrefab(room.Find("Decorations"),"Reading Candle","SM_Prop_Candle_02",P(side*3.65f,.90f,z-.42f),0,P(.19f,.32f,.19f));
            }
            foreach(float z in new[]{16.2f,21.4f}) Window(room,P(side*5.8f,3.2f,z),yaw,1.58f,2.15f,glass);
            Banner(room,side*2.35f,4.11f,23.77f,side>0);
        }
        Rug(room,"Library Runner",0,15.25f,2.15f,4.35f,burgundy);
        Ring(room.Find("Decorations"),"Symbol Circle",P(0,.034f,18.3f),3.65f,brass);
        var shared=room.Find("Puzzle/SharedVisuals");
        Box(shared,"Symbol Console",P(0,.48f,18.3f),P(1.75f,.96f,.75f),wood,true,0,false);
        Box(shared,"Console Trim",P(0,.96f,18.3f),P(1.83f,.1f,.81f),brass);
        MeshObject(shared,"Library Crystal","Gem",P(0,1.58f,18.45f),Quaternion.identity,P(.55f,.61f,.55f),violet,GemMesh);
        var clues=Group(room.Find("Puzzle/LightOnlyVisuals"),"LightClues");
        var sequence=Group(room.Find("Puzzle/DarkOnlyVisuals"),"DarkClues");
        Box(sequence,"Sequence Frieze",P(0,4.42f,23.73f),P(3.52f,.67f,.1f),darkRug);
        for(int i=0;i<4;i++)
        {
            float x=(i-1.5f)*.38f, xSide=i<2?-1:1;
            Sigil(shared,"Symbol Button",P(x,1.035f,18.06f),.255f,i,0,lightGold,true);
            Anchor(room,$"Library_Symbol_Input_{i+1:00}",P(x,1.13f,17.97f));
            Sigil(clues,"Hidden Golden Symbol",P(xSide*5.72f,3.88f,14.55f+(i%2)*5.13f),.54f,i,xSide<0?90:270,lightGold);
            Sigil(sequence,"Sequence Glyph",P((1.5f-i)*.80f,4.42f,23.66f),.44f,i,180,violet);
        }
        Anchor(room,"Library_Light_Clues",P(-4.8f,1.35f,17.4f));
        Anchor(room,"Library_Dark_Clues",P(3.9f,1.35f,21.8f));
        Anchor(room,"Library_Exit_Door",P(0,1.15f,23.5f));
        Chandelier(room,15.4f,5.6f,1.87f); Chandelier(room,21,5.6f,1.87f);
        LightAt(room.Find("Lighting"),"Library Front",P(0,3.78f,15.4f),"#FFC27A",5.5f,8.7f);
        LightAt(room.Find("Lighting"),"Library Rear",P(0,3.8f,21),"#FFB46B",4.4f,8f);
        LightAt(room.Find("Lighting"),"Clue Violet",P(3.9f,2.78f,20.1f),"#AF55FF",2.5f,5.4f);
        LightAt(room.Find("Lighting"),"Console Crystal",P(0,1.78f,18.3f),"#B569FF",2.5f,4.2f);
    }


    static void BuildMirrorRoom(Transform room)
    {
        Pillars(room,5.51f,5.98f,24.8f,30,35.2f);
        foreach(int side in new[]{-1,1})
        {
            Window(room,P(side*5.79f,2.4f,27.75f),side<0?90:270,1.8f,3.35f,blueGlass);
            Window(room,P(side*5.79f,2.4f,33.15f),side<0?90:270,1.8f,3.35f,glass);
            Sconce(room,side*5.7f,25.9f);
            Sconce(room,side*5.7f,34.4f);
            Banner(room,side*4.65f,4.35f,35.78f,true);
        }
        var shared=room.Find("Puzzle/SharedVisuals");
        var altar=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        altar.name="Mirror Receptor Plinth"; altar.transform.SetParent(shared,false);
        altar.transform.position=P(0,.52f,30); altar.transform.localScale=P(2.4f,.52f,2.4f);
        altar.GetComponent<Renderer>().sharedMaterial=stone; alternatives++;
        Ring(shared,"Receiver Ring",P(0,2.01f,30),1.85f,lightGold,true);
        MeshObject(shared,"Receiver Crystal","Gem",P(0,2,30),Quaternion.Euler(0,24,0),P(.81f,.94f,.81f),violet,GemMesh,false,false);
        Anchor(room,"Mirror_Central_Receptor",P(0,1.23f,28.75f));
        Ring(shared,"Mirror Floor Ring",P(0,.034f,30),5.4f,brass);
        Ring(shared,"Inner Floor Ring",P(0,.036f,30),4.75f,brass);
        Rug(room,"Mirror Entry Runner",0,25.4f,2.05f,2.7f,burgundy);
        float[] xs={-4.1f,4.1f,-4.1f,4.1f}; float[] zs={27,27,33,33}; float[] ys={55,305,125,235};
        var beams=Group(room.Find("Puzzle/CompletionVisuals"),"Optional Beam Visuals");
        for(int i=0;i<4;i++)
        {
            string label=((char)('A'+i)).ToString();
            Vector3 p=P(xs[i],0,zs[i]);
            Transform mirror=Group(shared,"MagicMirror_"+label);
            mirror.SetPositionAndRotation(p,Quaternion.Euler(0,ys[i],0));
            Box(mirror,"Mirror Base",p+P(0,.22f,0),P(1.0f,.44f,.87f),stone,true,ys[i],false);
            var pivot=Group(mirror,"RotationPivot");
            var bottom=p+P(0,.46f,0);
            Portal(pivot,"Bronze Mirror Frame",bottom,ys[i],1.53f,2.58f,.19f,brass);
            MeshObject(pivot,"Magic Surface","PointedPane",bottom,Quaternion.Euler(0,ys[i],0),P(1.38f,2.44f,.10f),glass,GlassShape,false,false);
            var beamAnchor=Group(pivot,"BeamAnchor");
            beamAnchor.position=p+P(0,1.86f,0);
            Anchor(room,$"Mirror_{label}_Rotation",p+P(xs[i]<0?.63f:-.63f,1.21f,0));
            Beam(beams,beamAnchor.position,P(0,2,30));
        }
        beams.gameObject.SetActive(false);
        Pedestal(room,"Mirror_Light_Source",-2.85f,25.8f,false);
        Pedestal(room,"Mirror_Dark_Control",2.85f,25.8f,true);
        Anchor(room,"Mirror_Light_Exit",P(-2.5f,1.2f,35.5f));
        Anchor(room,"Mirror_Dark_Exit",P(2.5f,1.2f,35.5f));
        Chandelier(room,30,6,2.0f);
        var lighting=room.Find("Lighting");
        LightAt(lighting,"Mirror Chandelier",P(0,4.25f,29.9f),"#FFBB78",5.2f,9f);
        LightAt(lighting,"Mirror Moonlight",P(-3.2f,3.8f,29),"#789AFF",3.9f,8f);
        LightAt(lighting,"Receiver Glow",P(0,2.2f,30),"#AC57FF",3.4f,6f);
        LightAt(lighting,"Mirror Exit Light",P(0,3.2f,34.6f),"#D28663",2.8f,6.2f);
    }

    static void Beam(Transform parent,Vector3 start,Vector3 end)
    {
        var g=Box(parent,"Gold Beam",(start+end)*.5f,P(.035f,.035f,(end-start).magnitude),lightGold,false,0,false);
        g.transform.rotation=Quaternion.LookRotation(end-start);
    }

    static void BuildSeparationCorridors(Transform room)
    {
        var architecture=room.Find("Architecture");
        float from=36;
        foreach(float z in new[]{40f,45f,51f})
        {
            Wall(room,P(0,0,from),P(0,0,z-.78f),4,.31f);
            Wall(room,P(0,0,z-.78f),P(0,0,z+.78f),.88f,.31f);
            Wall(room,P(0,0,z-.78f),P(0,0,z+.78f),1.43f,.31f,2.57f);
            foreach(int side in new[]{-1,1})
                Portal(room.Find("Windows"),"Observation Arch",P(side*.17f,.86f,z),side<0?270:90,1.7f,1.78f,.15f,trim);
            for(int i=-2;i<=2;i++)
                Box(architecture,"Observation Iron Bar",P(0,1.73f,z+.26f*i),P(.1f,1.7f,.045f),brass,true);
            from=z+.78f;
        }
        Wall(room,P(0,0,from),P(0,0,54),4,.31f);
        foreach(int side in new[]{-1,1})
        {
            bool dark=side>0;
            string role=dark?"Dark":"Light";
            var lane=Group(room,role+"Path");
            var laneDoors=Group(lane,"Portals");
            foreach(float z in new[]{37f,42.15f,48.15f,53f})
                Portal(laneDoors,"Lane Arch",P(side*2.35f,0,z),0,3.72f,4f,.27f,trim);
            Rug(room,role+" Runner",side*2.5f,45,1.68f,16.9f,dark?darkRug:burgundy);
            PlacePrefab(lane,"Narrow Cabinet","SM_Prop_Cabinet_01",P(side*3.92f,0,41),dark?270:90,P(1.05f,1.65f,.43f),true,true);
            PlacePrefab(lane,"Corridor Bookshelf","SM_Bld_Bookshelf_01",P(side*3.92f,0,47),dark?270:90,P(1.27f,2.8f,.46f),true,true);
            Pedestal(room,$"Separation_{role}_Lever_01",side*3.53f,39.2f,dark,false);
            Pedestal(room,$"Separation_{role}_Lever_02",side*3.53f,46,dark,false);
            Pedestal(room,$"Separation_{role}_FinalSwitch",side*3.53f,51.9f,dark,false);
            foreach(float z in new[]{39f,45f,51f})
                LightAt(room.Find("Lighting"),role+" Corridor",P(side*2.8f,2.93f,z),dark?"#AD67FF":"#FFC46B",4f,6.4f);
            AddOpenDoors(laneDoors,P(side*2.35f,0,43),3.72f,3.2f);
            var barriers=Group(lane,"Barriers");
            foreach(float z in new[]{43f,49f})
            {
                string name=$"Separation_{role}"+(z<45?"_Gate_01":"_Barrier");
                var optional=Group(barriers,name);
                Box(optional,"Optional Magic Blocker",P(side*2.27f,1.26f,z),P(4.32f,2.52f,.09f),dark?violet:lightGold,true,0,false);
                optional.gameObject.SetActive(false);
                Anchor(room,name,P(side*2.5f,1.24f,z-.55f));
            }
        }
    }

    static void BuildEclipseChamber(Transform room)
    {
        MeshObject(room.Find("Floor"),"Octagonal Floor","EclipseFloor",Vector3.zero,Quaternion.identity,Vector3.one,floor,ConvexFloorMesh,true);
        MeshObject(room.Find("Ceiling"),"Octagonal Ceiling","EclipseFloor",P(0,8,124),Quaternion.Euler(180,0,0),Vector3.one,roof,ConvexFloorMesh);
        DoorWall(room,-4,4,54,8,new[]{-2.5f,2.5f},2.2f,3.05f);
        for(int i=1;i<8;i++)
        {
            Vector2 a=Octagon[i], b=Octagon[(i+1)%8];
            Wall(room,P(a.x,0,a.y),P(b.x,0,b.y),8,.38f);
            Vector2 inner=Vector2.Lerp(a,new Vector2(0,62),.095f);
            PlacePrefab(room.Find("Architecture"),"Eclipse Stone Pier","SM_Bld_Base_Pillar_01",P(inner.x,0,inner.y),0,P(.66f,7.99f,.66f),true,true);
        }
        Window(room,P(0,2.7f,69.75f),180,3.55f,4.6f,glass);
        Window(room,P(-7.74f,3.18f,62),90,2.45f,4.2f,glass);
        Window(room,P(7.74f,3.18f,62),270,2.45f,4.2f,blueGlass);
        Banner(room,-2.86f,4.44f,69.75f,false); Banner(room,2.86f,4.44f,69.75f,true);
        var monument=Group(room.Find("Puzzle/SharedVisuals"),"EclipseMonument");
        var plinth=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        plinth.name="Monument Stone Base"; plinth.transform.SetParent(monument,false);
        plinth.transform.position=P(0,.48f,62); plinth.transform.localScale=P(2.9f,.48f,2.9f);
        plinth.GetComponent<Renderer>().sharedMaterial=stone; alternatives++;
        var moon=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        moon.name="Obsidian Moon"; moon.transform.SetParent(monument,false);
        moon.transform.position=P(0,2.45f,62); moon.transform.localScale=P(2.12f,2.12f,2.12f);
        moon.GetComponent<Renderer>().sharedMaterial=obsidian;
        Object.DestroyImmediate(moon.GetComponent<Collider>());
        alternatives++;
        Ring(monument,"Outer Gold Eclipse",P(0,2.45f,62),3.35f,lightGold,true);
        Ring(monument,"Inner Bronze Eclipse",P(0,2.45f,62.03f),2.74f,brass,true);
        Ring(monument,"Eclipse Great Circle",P(0,.035f,62),10f,brass);
        Ring(monument,"Eclipse Inset Circle",P(0,.041f,62),8.65f,brass);
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4;
            Sigil(monument,"Floor Glyph",P(4.64f*Mathf.Cos(a),.04f,62+4.64f*Mathf.Sin(a)),.52f,i%4,0,brass,true);
        }
        Pedestal(room,"Eclipse_Light_Activation",-4,62,false);
        Pedestal(room,"Eclipse_Dark_Activation",4,62,true);
        Anchor(room,"Eclipse_Central_Monument",P(0,1.25f,60.43f));
        Anchor(room,"Eclipse_Completion_Effects",P(0,1.35f,62));
        var effects=room.Find("Puzzle/CompletionVisuals");
        Beam(effects,P(-4,1.46f,62),P(0,2.45f,62));
        Beam(effects,P(4,1.46f,62),P(0,2.45f,62));
        effects.gameObject.SetActive(false);
        foreach(int side in new[]{-1,1})
        {
            PlacePrefab(room.Find("Decorations"),"Final Candle Stand","SM_Prop_Candle_Stand_02",P(side*5.55f,0,58.7f),0,P(.65f,1.5f,.65f));
            PlacePrefab(room.Find("Decorations"),"Final Candle Stand","SM_Prop_Candle_Stand_03",P(side*5.0f,0,66.4f),0,P(.65f,1.5f,.65f));
        }
        foreach(int side in new[]{-1,1})
            PlacePrefab(room.Find("Decorations"),"Stone Guardian","SM_Env_Statue_04",P(side*5.55f,0,65.1f),
                side<0?135:225,P(1.25f,2.45f,1.2f),true,true);
        var light=room.Find("Lighting");
        LightAt(light,"Eclipse Moonlight",P(0,4.45f,61.35f),"#9AB2FF",6.4f,12);
        LightAt(light,"Final Gold",P(-4,2.25f,62),"#FFD34E",3.5f,6.2f);
        LightAt(light,"Final Violet",P(4,2.25f,62),"#AE57FF",4f,6.2f);
        LightAt(light,"Final Vitrail",P(0,4.2f,67.1f),"#9981FF",4.4f,9.3f);
    }


    static void ConfigureLighting(Transform environment)
    {
        var directional = scene.GetRootGameObjects().Select(g=>g.GetComponent<Light>())
            .FirstOrDefault(l=>l && l.type==LightType.Directional);
        if (directional)
        {
            Undo.RecordObject(directional,"Moonlight");
            Undo.RecordObject(directional.transform,"Moonlight");
            directional.color=C("#A2B5FF");
            directional.intensity=.59f;
            directional.transform.rotation=Quaternion.Euler(35,-35,0);
        }
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=C("#635D83");
        RenderSettings.fog=false;
        var volume=environment.gameObject.AddComponent<Volume>();
        volume.isGlobal=true;
        volume.priority=20;
        string path=Generated+"/MansionAtmosphere.asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if(!profile)
        {
            profile=ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile,path);
            var bloom=profile.Add<Bloom>(false);
            bloom.intensity.Override(.34f); bloom.threshold.Override(1.05f);
            var vignette=profile.Add<Vignette>(false);
            vignette.intensity.Override(.12f);
            var tonemap=profile.Add<Tonemapping>(false);
            tonemap.mode.Override(TonemappingMode.Neutral);
            foreach(var component in profile.components) AssetDatabase.AddObjectToAsset(component,profile);
            EditorUtility.SetDirty(profile);
        }
        volume.sharedProfile=profile;
    }

    static void MoveSpawns(Scene gameScene)
    {
        var manager=gameScene.GetRootGameObjects().Select(g=>g.GetComponent<PlayerSpawnManager>()).FirstOrDefault(g=>g);
        if (!manager) throw new InvalidOperationException("The existing GameScene PlayerSpawnManager was not found.");
        var so=new SerializedObject(manager);
        foreach (var item in new[]{("lightSpawnPoint",-1.2f),("darkSpawnPoint",1.2f)})
        {
            var spawn=so.FindProperty(item.Item1).objectReferenceValue as Transform;
            if(!spawn) throw new InvalidOperationException($"Assign {item.Item1} before building.");
            Undo.RecordObject(spawn,"Move existing spawn into entrance");
            spawn.SetPositionAndRotation(P(item.Item2,.04f,2),Quaternion.identity);
        }
    }

    [MenuItem("Tools/Eclipse/Validate Mansion")]
    public static void ValidateMenu() => Debug.Log(ValidateGeometry());

    public static string ValidateGeometry()
    {
        var s=SceneManager.GetActiveScene();
        var mansion=s.GetRootGameObjects().FirstOrDefault(g=>g.name==RootName);
        if (!mansion) return "FAIL: no generated mansion.";
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Gameplay/Player.prefab");
        var cc=prefab ? prefab.GetComponent<CharacterController>() : null;
        if(!cc) return "FAIL: cannot read the Player CharacterController.";
        Physics.SyncTransforms();
        float radius=cc.radius;
        int samples=0;
        var paths=new Dictionary<string,Vector3[]>
        {
            ["Light spawn to Library"]=new[]{P(-1.2f,0,2),P(-1.55f,0,5),P(0,0,10.6f),P(0,0,13)},
            ["Dark spawn to Library"]=new[]{P(1.2f,0,2),P(1.55f,0,5),P(0,0,10.6f),P(0,0,13)},
            ["Library to Mirror Room"]=new[]{P(0,0,13),P(1.7f,0,16.9f),P(1.7f,0,20.45f),P(0,0,22.9f),P(0,0,25)},
            ["Mirror to Light Path"]=new[]{P(0,0,25),P(0,0,26.8f),P(-1.92f,0,28.4f),P(-2.1f,0,32.4f),P(-2.5f,0,36.8f)},
            ["Mirror to Dark Path"]=new[]{P(0,0,25),P(0,0,26.8f),P(1.92f,0,28.4f),P(2.1f,0,32.4f),P(2.5f,0,36.8f)},
            ["Light Path to Eclipse"]=new[]{P(-2.5f,0,36.8f),P(-2.5f,0,54.8f),P(-2.55f,0,60),P(-2.55f,0,64.9f),P(0,0,65.2f)},
            ["Dark Path to Eclipse"]=new[]{P(2.5f,0,36.8f),P(2.5f,0,54.8f),P(2.55f,0,60),P(2.55f,0,64.9f),P(0,0,65.2f)}
        };
        var errors=new List<string>();
        foreach(var path in paths)
        {
            for(int i=1;i<path.Value.Length;i++)
            {
                var a=path.Value[i-1]; var b=path.Value[i];
                int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.20f);
                for(int j=0;j<=n;j++)
                {
                    Vector3 feet=Vector3.Lerp(a,b,(float)j/n);
                    samples++;
                    if(!Physics.Raycast(feet+P(0,.35f,0),Vector3.down,out var hit,.45f,~0,QueryTriggerInteraction.Ignore) ||
                        !hit.transform.IsChildOf(mansion.transform) || Mathf.Abs(hit.point.y)>.025f)
                    {
                        errors.Add($"{path.Key}: floor at {feet}");
                        break;
                    }
                    var bottom=feet+cc.center+P(0,.04f-cc.height/2+radius,0);
                    var top=feet+cc.center+P(0,.04f+cc.height/2-radius,0);
                    if(Physics.CheckCapsule(bottom,top,radius,~0,QueryTriggerInteraction.Ignore))
                    {
                        var obstacle=Physics.OverlapCapsule(bottom,top,radius,~0,QueryTriggerInteraction.Ignore).First();
                        errors.Add($"{path.Key}: {obstacle.name} at {feet}");
                        break;
                    }
                }
            }
        }
        foreach(float z in new[]{5f,16f,30f,46f,62f})
        {
            if(!Physics.Raycast(P(1.8f,1.3f,z),Vector3.right,7f,~0,QueryTriggerInteraction.Ignore))
                errors.Add($"Missing lateral collision at Z={z}.");
        }
        foreach(float z in new[]{40f,45f,51f})
        {
            if(Physics.Raycast(P(-1.7f,1.65f,z+.12f),Vector3.right,3.4f,~0,QueryTriggerInteraction.Ignore))
                errors.Add($"Blocked observation sightline at Z={z}.");
            if(!Physics.CheckCapsule(P(0,.54f,z),P(0,1.54f,z),radius,~0,QueryTriggerInteraction.Ignore))
                errors.Add($"Passable divider at Z={z}.");
        }
        return errors.Count==0
            ? $"PASS: {paths.Count} routes, {samples} capsule and floor samples, wall and observation checks. Player radius {radius:F2}, height {cc.height:F2}."
            : "FAIL: " + string.Join("\n",errors.Distinct());
    }

    public static string Capture(string folder)
    {
        Directory.CreateDirectory(folder);
        var s=SceneManager.GetActiveScene();
        var mansion=s.GetRootGameObjects().Single(g=>g.name==RootName);
        var gameObject=new GameObject("Mansion Validation Camera",typeof(Camera));
        gameObject.hideFlags=HideFlags.HideAndDontSave;
        var cam=gameObject.GetComponent<Camera>();
        cam.enabled=false;
        cam.fieldOfView=68;
        cam.farClipPlane=170;
        cam.allowHDR=true;
        cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=C("#20264C");
        cam.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        var rt=new RenderTexture(1120,630,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(1120,630,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        var hidden=new List<GameObject>();
        void Shot(string name,Vector3 from,Vector3 toward,bool plan=false)
        {
            gameObject.transform.SetPositionAndRotation(from,
                Quaternion.LookRotation(toward-from,plan?Vector3.left:Vector3.up));
            cam.orthographic=plan;
            cam.orthographicSize=25.5f;
            var request=new UniversalRenderPipeline.SingleCameraRequest {destination=rt};
            RenderPipeline.SubmitRenderRequest(cam,request);
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,1120,630),0,0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
        }
        try
        {
            Shot("01-Exterior",P(11,4.0f,-14),P(0,5.1f,.5f));
            Shot("02-Entrance",P(0,1.7f,1.05f),P(0,2.1f,10));
            Shot("03-Library",P(0,1.7f,12.77f),P(0,2.2f,22));
            Shot("04-Mirror",P(0,1.7f,24.65f),P(0,2.12f,31));
            Shot("05-Light",P(-2.48f,1.7f,36.85f),P(-2.49f,1.78f,49));
            Shot("06-Dark",P(2.48f,1.7f,36.85f),P(2.49f,1.78f,49));
            Shot("07-Eclipse",P(.1f,1.7f,55.55f),P(0,2.48f,62));
            foreach(Transform room in mansion.transform)
            {
                var ceiling=room.Find("Ceiling");
                if(!ceiling || !ceiling.gameObject.activeSelf) continue;
                hidden.Add(ceiling.gameObject); ceiling.gameObject.SetActive(false);
            }
            Shot("08-FloorPlan",P(0,83,29),P(0,0,29),true);
            return "Saved 8 verification images.";
        }
        finally
        {
            foreach(var g in hidden) g.SetActive(true);
            RenderTexture.active=old;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(gameObject);
        }
    }
}

