# ChromaAccess Target

ChromaAccess Target is a Unity package for adapting developer-selected objects. A role declares which effects the game supports and which settings the player can change.

## Install

The prototype targets Unity 6000.3 and Universal Render Pipeline 17.3. Use a project with an active URP asset.

- In this repository, open the Unity project containing `Assets` and `Packages`. The package is embedded under `Packages/com.chromaaccess.target`.
- In another project, use **Install package from disk** in Unity's Package Manager and select the package's `package.json`.

## Stage 4 role preview

Open `Assets/Scenes/ChromaAccessStage4Preview.unity` or use **Tools → ChromaAccess → Create Stage 4 Role Preview**, then enter Play Mode.

- **A Original** uses the authored surface colors.
- **B Reference preset** uses the default surface color from each role asset.
- **C Personalized** applies the player's OKLCH surface colors.
- **D Personalized + symbol** uses the same colors as C and shows the role symbols.

The moving target has a fixed outline and a billboard symbol. The puzzle clue has a surface-aligned symbol. Switching between C and D keeps the surface color and fixed outline constant. The same target component works for both objects.

Create a **Role Definition** from **Assets → Create → ChromaAccess**. Give each role a stable ID and set its surface, outline and symbol channels to **Disabled**, **Fixed** or **Player Editable**. Add **ChromaAccess Target** to a prefab and assign the role, the renderers to tint and the optional symbol renderer and anchor. Point targets that share a player profile at the same **ChromaAccess Style Controller**. Menus can call `SetProfile` to apply a configuration and `SavePlayerProfile` to persist it.

The role profile is stored as versioned JSON in a dedicated local preference. The category-based settings used in DungeonTrial continue to use their existing keys. The data in a role profile represents player choices. The resolver applies the role's authored constraints before the target receives a style.

Surface tint uses a named color property such as `_BaseColor` on URP Lit or Unlit materials. Renderers with the same source material and resolved tint share a runtime copy. The package converts OKLCH on style changes and leaves the surface texture and shader in place. Billboards update their orientation while shown. Measure CPU and GPU frame times in a build, since outline geometry and symbols still add rendering work.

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
