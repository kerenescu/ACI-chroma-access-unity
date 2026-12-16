# ChromaAccess Target

ChromaAccess Target is a Unity package for highlighting developer-selected objects. A developer assigns the object's role in the Inspector, and the player can choose an outline style for that role. The object's existing material continues to render the original surface.

## Install

The prototype targets Unity 6000.3 and Universal Render Pipeline 17.3. Use a project with an active URP asset.

- In this repository, open `chromaaccess-unity-calibration` in Unity. The package is embedded under `Packages/com.chromaaccess.target`.
- In another project, use **+ → Install package from tarball** in Unity's Package Manager and select `com.chromaaccess.target-0.1.0.tgz`. For the unpacked source, select **Install package from disk** and choose `package.json`.

## Try the prototype

Use **Tools → ChromaAccess → Create Prototype Scene**, then enter Play Mode. The scene has three labeled targets and an opaque obstacle that partly covers Hazard. Open **ChromaAccess**, select **Health**, and turn on **Show outline**. Select **Hazard** to try an independent style and see how the opaque obstacle occludes its outline.

## Set up a target

1. Select an object or prefab with a `MeshFilter`, a `MeshRenderer` and a mesh. Add the **ChromaAccess Target** component.
2. Choose a category such as **Health**, **Shield**, **Hazard**, **Objective**, **Ally** or **Enemy**. If the mesh is on a child, assign its renderer to the target component.
3. Add **ChromaAccess Settings Menu** to a separate GameObject in the scene. In Play Mode, click **ChromaAccess** in the top-left corner. Enable the outline for the chosen category and adjust its color, brightness and width. Every category starts disabled in a new profile.

The C# namespace is `ChromaAccess.Targets`. Games can use `TargetStyles.Get`, `TargetStyles.Set` and `TargetStyles.Reset` to bring the same settings into their own menu. Every registered target in the affected category receives the style change. Closing or disabling the provided menu saves the settings in local `PlayerPrefs`. Custom menus can call `TargetStyles.Save`.

## Code structure

| File | Responsibility |
| --- | --- |
| `ChromaAccessTarget.cs` | Registers the prefab's category and updates the companion renderer. |
| `TargetStyles.cs` | Stores independent category settings and broadcasts style changes. |
| `OutlineMaterials.cs` and `ChromaAccessOutline.shader` | Share one runtime material per category and draw the selected outlines in URP. |
| `ChromaAccessSettingsMenu.cs` | Exposes the player controls and saves the local settings. |
| `Editor/PrototypeScene.cs` | Creates or opens the demo scene from Unity's Tools menu. |

## Rendering and scope

Each supported target uses an additional renderer for the outline. Its URP shader draws the back faces of a slightly expanded copy of the mesh to reveal a border around the original silhouette. Depth testing keeps the border behind opaque objects that hide the target. Style changes are event-driven. Unity draws the outline with the scene each frame while it is active.

The prototype supports one static, opaque mesh renderer per target component. Outline width is specified in world units, so its apparent width depends on the mesh and viewing distance. Check hard edges, neighbouring surfaces and views close to the camera. The extra rendering work depends on the mesh and the number of enabled targets. Use the same camera path with outlines on and off when comparing the cost.

[PlantUML source](Documentation~/Architecture.puml) · [Rendered architecture](Documentation~/Architecture.svg)
